using System.ComponentModel.DataAnnotations;
using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Somtumzing.Backend.Api.Data;
using Somtumzing.Backend.Api.Models;
using System.Data.Common;
using System.Text.Json;
using Npgsql;


namespace Somtumzing.Backend.Api.Controllers;

[ApiController]
[Authorize(Roles = "Player")]
[Route("api/v1")]
public sealed class GameController(
    GameDbContext database,
    ILogger<GameController> logger) : ControllerBase
{
    private static readonly EventId GameEvent = new(5001, "GameCoreEvent");
    // เพิ่ม EventId สำหรับ Inventory ตามหลัก Clean Code และ Logging มาตรฐาน
    private static readonly EventId InventoryFetchedEvent = new(6001, "InventoryFetched");
    
    // เพิ่ม EventId สำหรับ Mission ตามมาตรฐาน Logging
    private static readonly EventId MissionEvent = new(7001, "MissionCoreEvent");

    // Energy Recovery Constants
    private const int BaseMaxEnergy = 10;

    private int GetMaxEnergy(ApplicationUser user) => BaseMaxEnergy + (user.Level - 1);
    private const int EnergyRecoveryPerHour = 1;
    private static readonly TimeSpan EnergyRecoveryInterval = TimeSpan.FromHours(1);

    // Helper: Sync wallet balance with user coins
    private async Task SyncWalletBalanceAsync(Guid userId, decimal oldCoins, decimal newCoins, CancellationToken cancellationToken)
    {
        var wallet = await database.Wallets
            .SingleOrDefaultAsync(w => w.UserPK == userId && w.CurrencyCode == "COINS", cancellationToken);
        
        if (wallet is null)
        {
            wallet = new Wallet
            {
                PK = Guid.NewGuid(),
                Code = $"WAL_{Guid.NewGuid():N}".Substring(0, 16),
                Status = "ACTIVE",
                UserPK = userId,
                CurrencyCode = "COINS",
                Balance = newCoins,
                CreatedDate = DateTimeOffset.UtcNow,
                UpdatedDate = DateTimeOffset.UtcNow
            };
            database.Wallets.Add(wallet);
            // ไม่ flush ตรงนี้: wallet.PK สร้างฝั่ง client แล้ว ให้ caller เป็นผู้ SaveChanges ครั้งเดียวพร้อมธุรกรรมอื่น
            
            // Record initial wallet creation transaction
            var initTx = new WalletTransaction
            {
                PK = Guid.NewGuid(),
                Code = $"WTX_{Guid.NewGuid():N}".Substring(0, 16),
                Status = "ACTIVE",
                WalletPK = wallet.PK,
                TransactionType = "CREDIT",
                Amount = newCoins,
                BalanceAfter = newCoins,
                Description = "Initial wallet creation",
                CreatedDate = DateTimeOffset.UtcNow,
                UpdatedDate = DateTimeOffset.UtcNow
            };
            database.WalletTransactions.Add(initTx);
        }
        else
        {
            decimal amount = newCoins - wallet.Balance;
            if (amount != 0)
            {
                wallet.Balance = newCoins;
                wallet.UpdatedDate = DateTimeOffset.UtcNow;

                // Record wallet transaction
                var tx = new WalletTransaction
                {
                    PK = Guid.NewGuid(),
                    Code = $"WTX_{Guid.NewGuid():N}".Substring(0, 16),
                    Status = "ACTIVE",
                    WalletPK = wallet.PK,
                    TransactionType = amount > 0 ? "CREDIT" : "DEBIT",
                    Amount = Math.Abs(amount),
                    BalanceAfter = newCoins,
                    Description = amount > 0 ? "Coin reward" : "Coin spent",
                    CreatedDate = DateTimeOffset.UtcNow,
                    UpdatedDate = DateTimeOffset.UtcNow
                };
                database.WalletTransactions.Add(tx);
            }
        }
    }

    // ==========================================
    // GET /api/v1/collection (ดึงของสะสม สถานะ และชิ้นที่สวมใส่อยู่)
    // ==========================================
    [HttpGet("collection")]
    [ProducesResponseType(typeof(CollectionResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(StatusCodes.Status500InternalServerError)]
    public async Task<ActionResult<CollectionResponse>> GetCollection(CancellationToken cancellationToken)
    {
        try
        {
            var userId = GetCurrentUserId();
            if (userId == null) return UnauthorizedProblem();

            var user = await database.Users.AsNoTracking().SingleOrDefaultAsync(u => u.Id == userId.Value, cancellationToken);
            if (user is null) return UnauthorizedProblem();
            if (user.IsSuspended) return ForbiddenProblem();

            var cosmetics = await database.PlayerCosmetics
                .AsNoTracking()
                .Where(c => c.PlayerPK == userId.Value)
                .ToListAsync(cancellationToken);

            var items = cosmetics.Select(c => new CollectionItem(
                Id: c.CosmeticKey,
                Name: c.DisplayName,
                Unlocked: c.Unlocked,
                IsEquipped: c.IsEquipped,
                ImageUrl: c.ImageUrl ?? "/assets/images/cosmetics/default.png"
            )).ToList();

            return Ok(new CollectionResponse(items));
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "An error occurred while fetching player collection.");
            return StatusCode(StatusCodes.Status500InternalServerError, new ProblemDetails
            {
                Type = "https://tools.ietf.org/html/rfc7807",
                Title = "Backend Error",
                Status = StatusCodes.Status500InternalServerError,
                Detail = "An unexpected error occurred while loading collection."
            });
        }
    }

     // ==========================================
    // GET /api/v1/events (รายการอีเวนต์ที่กำลังเปิดและเวลาสิ้นสุด)
    // ==========================================
    [HttpGet("events")]
    [ProducesResponseType(typeof(EventsResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(StatusCodes.Status500InternalServerError)]
    public async Task<ActionResult<EventsResponse>> GetEvents(CancellationToken cancellationToken)
    {
        try
        {
            var userId = GetCurrentUserId();
            if (userId == null) return UnauthorizedProblem();

            var user = await database.Users.AsNoTracking().SingleOrDefaultAsync(u => u.Id == userId.Value, cancellationToken);
            if (user is null) return UnauthorizedProblem();
            if (user.IsSuspended) return ForbiddenProblem();

            var now = DateTimeOffset.UtcNow;

            // ดึงอีเวนต์ที่ Active และอยู่ในช่วงเวลาปัจจุบัน
            var activeEvents = await database.GameEvents
                .AsNoTracking()
                .Where(e => e.Status == "ACTIVE" && e.StartsAtUtc <= now && e.EndsAtUtc >= now)
                .ToListAsync(cancellationToken);

            var items = activeEvents.Select(e => new EventItem(
                Id: e.EventKey,
                Title: e.Title,
                Description: e.Description ?? string.Empty,
                StartsAt: e.StartsAtUtc.ToString("yyyy-MM-ddTHH:mm:ss.fffZ"),
                EndsAt: e.EndsAtUtc.ToString("yyyy-MM-ddTHH:mm:ss.fffZ"),
                ImageUrl: e.ImageUrl ?? "/assets/images/events/default.png"
            )).ToList();

            return Ok(new EventsResponse(items));
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "An error occurred while fetching active events.");
            return StatusCode(StatusCodes.Status500InternalServerError, new ProblemDetails
            {
                Type = "https://tools.ietf.org/html/rfc7807",
                Title = "Backend Error",
                Status = StatusCodes.Status500InternalServerError,
                Detail = "An unexpected error occurred while loading events."
            });
        }
    }

    // ==========================================
    // GET /api/v1/events/{eventId} (รายละเอียด, progress และ reward)
    // ==========================================
    [HttpGet("events/{eventId}")]
    [ProducesResponseType(typeof(EventDetailResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status500InternalServerError)]
    public async Task<ActionResult<EventDetailResponse>> GetEventDetail(
        string eventId,
        CancellationToken cancellationToken)
    {
        try
        {
            var userId = GetCurrentUserId();
            if (userId == null) return UnauthorizedProblem();

            var user = await database.Users.AsNoTracking().SingleOrDefaultAsync(u => u.Id == userId.Value, cancellationToken);
            if (user is null) return UnauthorizedProblem();
            if (user.IsSuspended) return ForbiddenProblem();

            Guid playerPk = userId.Value;

            var gameEvent = await database.GameEvents
                .AsNoTracking()
                .SingleOrDefaultAsync(e => e.EventKey == eventId && e.Status == "ACTIVE", cancellationToken);

            if (gameEvent is null)
            {
                return NotFound(new ProblemDetails
                {
                    Type = "https://tools.ietf.org/html/rfc7807",
                    Title = "Not Found",
                    Status = StatusCodes.Status404NotFound,
                    Detail = "Event not found or expired."
                });
            }

            var playerEvent = await database.PlayerGameEvents
                .AsNoTracking()
                .SingleOrDefaultAsync(pe => pe.PlayerPK == playerPk && pe.EventKey == eventId, cancellationToken);

            int progress = playerEvent?.Progress ?? 0;
            int target = playerEvent?.TargetValue ?? 100;
            bool isCompleted = progress >= target || (playerEvent?.IsCompleted ?? false);
            bool isClaimed = playerEvent?.IsClaimed ?? false;

            return Ok(new EventDetailResponse(
                Id: gameEvent.EventKey,
                Title: gameEvent.Title,
                Description: gameEvent.Description ?? string.Empty,
                StartsAt: gameEvent.StartsAtUtc.ToString("yyyy-MM-ddTHH:mm:ss.fffZ"),
                EndsAt: gameEvent.EndsAtUtc.ToString("yyyy-MM-ddTHH:mm:ss.fffZ"),
                Progress: progress,
                Target: target,
                IsCompleted: isCompleted,
                IsClaimed: isClaimed,
                RewardConfig: gameEvent.RewardConfig,
                ImageUrl: gameEvent.ImageUrl ?? "/assets/images/events/default.png"
            ));
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "An error occurred while fetching event detail for {EventId}.", eventId);
            return StatusCode(StatusCodes.Status500InternalServerError, new ProblemDetails
            {
                Type = "https://tools.ietf.org/html/rfc7807",
                Title = "Backend Error",
                Status = StatusCodes.Status500InternalServerError,
                Detail = "An unexpected error occurred while loading event detail."
            });
        }
    }

    // ==========================================
    // POST /api/v1/collection/{itemId}/equip (เลือกใช้อุปกรณ์/ของตกแต่ง)
    // ==========================================
    [HttpPost("collection/{itemId}/equip")]
    [ProducesResponseType(typeof(EquipCollectionResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    [ProducesResponseType(StatusCodes.Status500InternalServerError)]
    public async Task<ActionResult<EquipCollectionResponse>> EquipCollectionItem(
        string itemId,
        CancellationToken cancellationToken)
    {
        try
        {
            var userId = GetCurrentUserId();
            if (userId == null) return UnauthorizedProblem();

            var user = await database.Users.SingleOrDefaultAsync(u => u.Id == userId.Value, cancellationToken);
            if (user is null) return UnauthorizedProblem();
            if (user.IsSuspended) return ForbiddenProblem();

            // ค้นหาของสะสมที่ผู้เล่นต้องการสวมใส่
            var targetItem = await database.PlayerCosmetics
                .SingleOrDefaultAsync(c => c.PlayerPK == userId.Value && c.CosmeticKey == itemId, cancellationToken);

            if (targetItem is null)
            {
                return NotFound(new ProblemDetails
                {
                    Type = "https://tools.ietf.org/html/rfc7807",
                    Title = "Not Found",
                    Status = StatusCodes.Status404NotFound,
                    Detail = "Collection item not found."
                });
            }

            if (!targetItem.Unlocked)
            {
                return Conflict(new ProblemDetails
                {
                    Type = "https://tools.ietf.org/html/rfc7807",
                    Title = "Conflict",
                    Status = StatusCodes.Status409Conflict,
                    Detail = "Collection item is not unlocked yet."
                });
            }

            // ยกเลิกการสวมใส่ชิ้นอื่นในประเภทเดียวกัน (หรือสลับสถานะ) แล้วสวมใส่ชิ้นใหม่
            var playerCosmetics = await database.PlayerCosmetics
                .Where(c => c.PlayerPK == userId.Value)
                .ToListAsync(cancellationToken);

            foreach (var cosmetic in playerCosmetics)
            {
                cosmetic.IsEquipped = (cosmetic.CosmeticKey == itemId);
                cosmetic.UpdatedDate = DateTimeOffset.UtcNow;
            }

            await database.SaveChangesAsync(cancellationToken);

            logger.LogInformation(GameEvent, "Player {PlayerId} equipped collection item {ItemId}", userId.Value, itemId);

            return Ok(new EquipCollectionResponse(
                ItemId: itemId,
                IsEquipped: true,
                Message: "Item equipped successfully."));
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "An error occurred while equipping collection item.");
            return StatusCode(StatusCodes.Status500InternalServerError, new ProblemDetails
            {
                Type = "https://tools.ietf.org/html/rfc7807",
                Title = "Backend Error",
                Status = StatusCodes.Status500InternalServerError,
                Detail = "An unexpected error occurred while equipping item."
            });
        }
    }

   // ==========================================
    // GET /api/v1/wallet (ยอดเงินและยอดคงเหลือ)
    // ==========================================
    [HttpGet("wallet")]
    [ProducesResponseType(typeof(WalletResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(StatusCodes.Status500InternalServerError)]
    public async Task<ActionResult<WalletResponse>> GetWallet(CancellationToken cancellationToken)
    {
        try
        {
            var userId = GetCurrentUserId();
            if (userId == null) return UnauthorizedProblem();

            var user = await database.Users.AsNoTracking().SingleOrDefaultAsync(u => u.Id == userId.Value, cancellationToken);
            if (user is null) return UnauthorizedProblem();
            if (user.IsSuspended) return ForbiddenProblem();

            var wallet = await database.Wallets
                .AsNoTracking()
                .SingleOrDefaultAsync(w => w.UserPK == userId.Value && w.CurrencyCode == "COINS", cancellationToken);

            if (wallet is null)
            {
                wallet = new Wallet
                {
                    PK = Guid.NewGuid(),
                    Code = $"WAL_{Guid.NewGuid():N}".Substring(0, 16),
                    Status = "ACTIVE",
                    UserPK = userId.Value,
                    CurrencyCode = "COINS",
                    Balance = user.Coins
                };
                database.Wallets.Add(wallet);
                await database.SaveChangesAsync(cancellationToken);
            }

            return Ok(new WalletResponse(
                CurrencyCode: wallet.CurrencyCode,
                Balance: wallet.Balance,
                AvailableBalance: wallet.Balance));
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "An error occurred while fetching wallet.");
            return StatusCode(StatusCodes.Status500InternalServerError, new ProblemDetails
            {
                Type = "https://tools.ietf.org/html/rfc7807",
                Title = "Backend Error",
                Status = StatusCodes.Status500InternalServerError,
                Detail = "An unexpected error occurred while loading wallet."
            });
        }
    }

    // ==========================================
    // GET /api/v1/wallet/transactions (ประวัติธุรกรรมพร้อม Cursor Pagination)
    // ==========================================
    [HttpGet("wallet/transactions")]
    [ProducesResponseType(typeof(WalletTransactionsResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(StatusCodes.Status500InternalServerError)]
    public async Task<ActionResult<WalletTransactionsResponse>> GetWalletTransactions(
        [FromQuery] int limit = 20,
        [FromQuery] string? cursor = null,
        CancellationToken cancellationToken = default)
    {
        try
        {
            var userId = GetCurrentUserId();
            if (userId == null) return UnauthorizedProblem();

            var user = await database.Users.AsNoTracking().SingleOrDefaultAsync(u => u.Id == userId.Value, cancellationToken);
            if (user is null) return UnauthorizedProblem();
            if (user.IsSuspended) return ForbiddenProblem();

            var wallet = await database.Wallets
                .AsNoTracking()
                .SingleOrDefaultAsync(w => w.UserPK == userId.Value && w.CurrencyCode == "COINS", cancellationToken);

            if (wallet is null)
            {
                return Ok(new WalletTransactionsResponse(new List<WalletTransactionItem>(), null));
            }

            int queryLimit = Math.Clamp(limit, 1, 100);
            var query = database.WalletTransactions
                .AsNoTracking()
                .Where(t => t.WalletPK == wallet.PK);

            if (!string.IsNullOrEmpty(cursor) && DateTimeOffset.TryParse(cursor, out var cursorDate))
            {
                query = query.Where(t => t.CreatedDate < cursorDate);
            }

            var transactions = await query
                .OrderByDescending(t => t.CreatedDate)
                .Take(queryLimit + 1)
                .ToListAsync(cancellationToken);

            bool hasMore = transactions.Count > queryLimit;
            if (hasMore)
            {
                transactions.RemoveAt(transactions.Count - 1);
            }

            var items = transactions.Select(t => new WalletTransactionItem(
                Id: t.PK,
                TransactionType: t.TransactionType,
                Amount: t.Amount,
                BalanceAfter: t.BalanceAfter,
                Description: t.Description ?? string.Empty,
                CreatedAt: t.CreatedDate.ToString("yyyy-MM-ddTHH:mm:ss.fffZ")
            )).ToList();

            string? nextCursor = hasMore && transactions.Count > 0 
                ? transactions[^1].CreatedDate.ToString("O") 
                : null;

            return Ok(new WalletTransactionsResponse(items, nextCursor));
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "An error occurred while fetching wallet transactions.");
            return StatusCode(StatusCodes.Status500InternalServerError, new ProblemDetails
            {
                Type = "https://tools.ietf.org/html/rfc7807",
                Title = "Backend Error",
                Status = StatusCodes.Status500InternalServerError,
                Detail = "An unexpected error occurred while loading transactions."
            });
        }
    }

    // ==========================================
    // GET /api/v1/achievements (ดึงรายการความสำเร็จทั้งหมดของผู้เล่น)
    // ==========================================
    [HttpGet("achievements")]
    [ProducesResponseType(typeof(AchievementsResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(StatusCodes.Status500InternalServerError)]
    public async Task<ActionResult<AchievementsResponse>> GetAchievements(CancellationToken cancellationToken)
    {
        try
        {
            var subject = User.FindFirstValue(ClaimTypes.NameIdentifier) ?? User.FindFirstValue("sub");
            if (!Guid.TryParse(subject, out var playerPk)) return UnauthorizedProblem();

            var user = await database.Users.AsNoTracking().SingleOrDefaultAsync(u => u.Id == playerPk, cancellationToken);
            if (user is null) return UnauthorizedProblem();
            if (user.IsSuspended) return ForbiddenProblem();

            // ดึง Master Achievements ทั้งหมด
            var masterAchievements = await database.Set<GameAchievement>()
                .AsNoTracking()
                .Where(a => a.Status == "ACTIVE")
                .ToListAsync(cancellationToken);

            var playerAchievements = await database.Set<PlayerGameAchievement>()
                .AsNoTracking()
                .Where(pa => pa.PlayerPK == playerPk)
                .ToListAsync(cancellationToken);

            var items = masterAchievements.Select(master =>
            {
                var playerAch = playerAchievements.FirstOrDefault(pa => pa.AchievementKey == master.AchievementKey);
                int progress = playerAch?.Progress ?? 0;
                bool isCompleted = progress >= master.TargetValue || (playerAch?.IsCompleted ?? false);
                bool isClaimed = playerAch?.IsClaimed ?? false;

                return new AchievementItem(
                    Id: master.AchievementKey,
                    Title: master.Title,
                    Description: master.Description ?? string.Empty,
                    Progress: progress,
                    Target: master.TargetValue,
                    RewardCoins: master.RewardCoins,
                    RewardDiamonds: master.RewardDiamonds,
                    IsCompleted: isCompleted,
                    IsClaimed: isClaimed,
                    ImageUrl: master.ImageUrl ?? "/assets/images/achievements/default.png");
            }).ToList();

            return Ok(new AchievementsResponse(items));
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "An error occurred while fetching achievements.");
            return StatusCode(StatusCodes.Status500InternalServerError, new ProblemDetails
            {
                Type = "https://tools.ietf.org/html/rfc7807",
                Title = "Backend Error",
                Status = StatusCodes.Status500InternalServerError,
                Detail = "An unexpected error occurred while loading achievements."
            });
        }
    }

    // ==========================================
    // POST /api/v1/achievements/{achievementId}/claim (รับรางวัล Achievement)
    // ==========================================
    [HttpPost("achievements/{achievementId}/claim")]
    [ProducesResponseType(typeof(ClaimAchievementResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    [ProducesResponseType(StatusCodes.Status500InternalServerError)]
    public async Task<ActionResult<ClaimAchievementResponse>> ClaimAchievementReward(
        string achievementId,
        CancellationToken cancellationToken)
    {
        try
        {
            var subject = User.FindFirstValue(ClaimTypes.NameIdentifier) ?? User.FindFirstValue("sub");
            if (!Guid.TryParse(subject, out var playerPk)) return UnauthorizedProblem();

            var user = await database.Users.SingleOrDefaultAsync(u => u.Id == playerPk, cancellationToken);
            if (user is null) return UnauthorizedProblem();
            if (user.IsSuspended) return ForbiddenProblem();

            var masterAch = await database.Achievements
                .SingleOrDefaultAsync(a => a.AchievementKey == achievementId && a.Status == "ACTIVE", cancellationToken);

            if (masterAch is null)
            {
                return NotFound(new ProblemDetails
                {
                    Type = "https://tools.ietf.org/html/rfc7807",
                    Title = "Not Found",
                    Status = StatusCodes.Status404NotFound,
                    Detail = "Achievement not found."
                });
            }

            var playerAch = await database.PlayerAchievements
                .SingleOrDefaultAsync(pa => pa.PlayerPK == playerPk && pa.AchievementKey == achievementId, cancellationToken);

            int progress = playerAch?.Progress ?? 0;
            bool isCompleted = progress >= masterAch.TargetValue || (playerAch?.IsCompleted ?? false);

            if (!isCompleted)
            {
                return Conflict(new ProblemDetails
                {
                    Type = "https://tools.ietf.org/html/rfc7807",
                    Title = "Conflict",
                    Status = StatusCodes.Status409Conflict,
                    Detail = "Achievement is not yet completed."
                });
            }

            if (playerAch is not null && playerAch.IsClaimed)
            {
                return Conflict(new ProblemDetails
                {
                    Type = "https://tools.ietf.org/html/rfc7807",
                    Title = "Conflict",
                    Status = StatusCodes.Status409Conflict,
                    Detail = "Achievement reward has already been claimed."
                });
            }

            // ให้รางวัลเหรียญ (และเพชรตาม Master Data)
            var oldCoins = user.Coins;
            user.Coins += masterAch.RewardCoins;
            await SyncWalletBalanceAsync(playerPk, oldCoins, user.Coins, cancellationToken);

            if (playerAch is null)
            {
                playerAch = new PlayerGameAchievement
                {
                    PK = Guid.NewGuid(),
                    Code = $"PACH_{Guid.NewGuid():N}".Substring(0, 16),
                    Status = "ACTIVE",
                    PlayerPK = playerPk,
                    AchievementKey = achievementId,
                    Progress = masterAch.TargetValue,
                    IsCompleted = true,
                    IsClaimed = true,
                    CreatedDate = DateTimeOffset.UtcNow,
                    UpdatedDate = DateTimeOffset.UtcNow
                };
                database.PlayerAchievements.Add(playerAch);
            }
            else
            {
                playerAch.IsClaimed = true;
                playerAch.UpdatedDate = DateTimeOffset.UtcNow;
            }

            await database.SaveChangesAsync(cancellationToken);

            logger.LogInformation(GameEvent, "Player {PlayerId} claimed reward for achievement {AchievementId}", playerPk, achievementId);

            var updatedPlayer = new FullPlayerResponse(
                Id: $"p_{user.Id:N}".Substring(0, 12),
                Username: user.UserName,
                DisplayName: user.DisplayName ?? user.UserName ?? "ผู้เล่นใหม่",
                Level: user.Level,
                Coins: user.Coins,
                Diamonds: user.Diamonds,
                Energy: user.Energy,
                MaxEnergy: user.MaxEnergy,
                BestScore: user.BestScore,
                TotalServed: user.TotalServed,
                Upgrades: await database.GetPlayerUpgradeLevelsAsync(playerPk, cancellationToken),
                CreatedAt: user.CreatedAtUtc.ToString("yyyy-MM-ddTHH:mm:ss") + "Z",
                AvatarUrl: user.AvatarUrl ?? "/assets/images/avatars/default.png",
                RunsPlayed: user.RunsPlayed);

            return Ok(new ClaimAchievementResponse(
                Player: updatedPlayer,
                RewardCoins: masterAch.RewardCoins,
                RewardDiamonds: masterAch.RewardDiamonds));
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "An error occurred while claiming achievement reward.");
            return StatusCode(StatusCodes.Status500InternalServerError, new ProblemDetails
            {
                Type = "https://tools.ietf.org/html/rfc7807",
                Title = "Backend Error",
                Status = StatusCodes.Status500InternalServerError,
                Detail = "An unexpected error occurred while claiming achievement reward."
            });
        }
    }


    // ==========================================
    // 1. POST /api/v1/runs (Start Run)
    // ==========================================
    [HttpPost("runs")]
    [ProducesResponseType(typeof(RunResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public async Task<ActionResult<RunResponse>> StartRun(
        [FromQuery] string? stageId = null,
        [FromQuery] int? configVersion = null,
        CancellationToken cancellationToken = default)
    {
        var userId = GetCurrentUserId();
        if (userId == null) return UnauthorizedProblem();

        // ใช้ Track เพื่อให้อัปเดต Energy ได้
        var user = await database.Users.SingleOrDefaultAsync(u => u.Id == userId, cancellationToken);
        if (user is null) return UnauthorizedProblem();
        if (user.IsSuspended) return ForbiddenProblem();

        // ตรวจสอบ Energy
        if (user.Energy <= 0)
        {
            return Conflict(new ProblemDetails
            {
                Type = "https://tools.ietf.org/html/rfc7807",
                Title = "Insufficient Energy",
                Status = StatusCodes.Status409Conflict,
                Detail = "พลังงานไม่พอ ต้องเติม Energy ก่อนเล่น"
            });
        }

        // หัก Energy 1 หน่วย
        user.Energy -= 1;
        user.UpdatedDate = DateTimeOffset.UtcNow;

        // ปิด session เก่า (ถ้ามี) ที่ยัง ACTIVE ค้างอยู่
        var staleSessions = await database.GameSessions
            .Where(s => s.UserPK == userId.Value && s.Status == "ACTIVE")
            .ToListAsync(cancellationToken);
        foreach (var stale in staleSessions)
        {
            stale.Status = "ABANDONED";
            stale.EndedDate = DateTimeOffset.UtcNow;
            stale.UpdatedDate = DateTimeOffset.UtcNow;
        }
        if (staleSessions.Count > 0)
            await database.SaveChangesAsync(cancellationToken);

        // หา Stage และ StageConfig ที่ต้องการ
        Stage? stage = null;
        StageConfig? stageConfig = null;

        if (!string.IsNullOrWhiteSpace(stageId))
        {
            // ผู้เล่นระบุ stage มา - ต้องตรวจสอบว่าปลดล็อกแล้ว
            stage = await database.Stages
                .AsNoTracking()
                .SingleOrDefaultAsync(s => s.StageKey == stageId && s.Status == "PUBLISHED", cancellationToken);

            if (stage is null)
            {
                return NotFound(new ProblemDetails
                {
                    Type = "https://tools.ietf.org/html/rfc7807",
                    Title = "Stage Not Found",
                    Status = StatusCodes.Status404NotFound,
                    Detail = $"ไม่พบด่าน '{stageId}' หรือด่านยังไม่เปิดให้บริการ."
                });
            }

            // ตรวจสอบว่าปลดล็อกด่านแล้วหรือยัง
            var progress = await database.PlayerStageProgress
                .AsNoTracking()
                .SingleOrDefaultAsync(p => p.UserPK == userId.Value && p.StagePK == stage.PK, cancellationToken);

            var totalPlayerStars = await database.PlayerStageProgress
                .AsNoTracking()
                .Where(p => p.UserPK == userId.Value)
                .SumAsync(p => (int?)p.TotalStars, cancellationToken) ?? 0;

            var isUnlocked = progress != null ? progress.Status != "LOCKED" : totalPlayerStars >= stage.RequiredUnlockStars;

            if (!isUnlocked)
            {
                return Conflict(new ProblemDetails
                {
                    Type = "https://tools.ietf.org/html/rfc7807",
                    Title = "Stage Locked",
                    Status = StatusCodes.Status409Conflict,
                    Detail = $"ด่าน '{stage.DisplayName}' ยังไม่ปลดล็อก (ต้องการ {stage.RequiredUnlockStars} ดาว มี {totalPlayerStars} ดาว)."
                });
            }

            // หา config ตาม version ที่ระบุ หรือใช้ default
            if (configVersion.HasValue)
            {
                stageConfig = await database.StageConfigs
                    .AsNoTracking()
                    .SingleOrDefaultAsync(sc => sc.StagePK == stage.PK 
                        && sc.ConfigVersion == configVersion.Value 
                        && sc.Status == "PUBLISHED", cancellationToken);
            }
            else
            {
                stageConfig = await database.StageConfigs
                    .AsNoTracking()
                    .SingleOrDefaultAsync(sc => sc.StagePK == stage.PK 
                        && sc.ConfigVersion == stage.DefaultConfigVersion 
                        && sc.Status == "PUBLISHED", cancellationToken);
                
                stageConfig ??= await database.StageConfigs
                    .AsNoTracking()
                    .Where(sc => sc.StagePK == stage.PK && sc.Status == "PUBLISHED")
                    .OrderByDescending(sc => sc.ConfigVersion)
                    .FirstOrDefaultAsync(cancellationToken);
            }

            if (stageConfig is null)
            {
                return NotFound(new ProblemDetails
                {
                    Type = "https://tools.ietf.org/html/rfc7807",
                    Title = "Stage Config Not Found",
                    Status = StatusCodes.Status404NotFound,
                    Detail = $"ด่าน '{stageId}' ไม่มีคอนฟิกที่เผยแพร่."
                });
            }
        }
        else
        {
            // ไม่ได้ระบุ stageId - ใช้ด่านแรกที่ปลดล็อกแล้ว (backward compatible)
            var allStages = await database.Stages
                .AsNoTracking()
                .Where(s => s.Status == "PUBLISHED")
                .OrderBy(s => s.SortOrder)
                .ToListAsync(cancellationToken);

            var progresses = await database.PlayerStageProgress
                .AsNoTracking()
                .Where(p => p.UserPK == userId.Value)
                .ToListAsync(cancellationToken);

            var progressDict = progresses.ToDictionary(p => p.StagePK, p => p);
            var totalStars = progresses.Sum(p => p.TotalStars);

            stage = allStages.FirstOrDefault(s => 
                (progressDict.TryGetValue(s.PK, out var prog) && prog.Status != "LOCKED") ||
                (!progressDict.ContainsKey(s.PK) && totalStars >= s.RequiredUnlockStars));

            stage ??= allStages.FirstOrDefault();

            if (stage is not null)
            {
                stageConfig = await database.StageConfigs
                    .AsNoTracking()
                    .Where(sc => sc.StagePK == stage.PK && sc.Status == "PUBLISHED")
                    .OrderBy(sc => sc.ConfigVersion)
                    .FirstOrDefaultAsync(cancellationToken);
            }
        }

        if (stageConfig is null)
        {
            // สร้าง Stage + StageConfig เริ่มต้น (กรณีไม่มีข้อมูลใน DB)
            stage = new Stage
            {
                PK = Guid.NewGuid(),
                Code = $"STG_{Guid.NewGuid():N}".Substring(0, 16),
                Status = "PUBLISHED",
                StageKey = "DEFAULT_STAGE",
                DisplayName = "ร้านส้มตำเริ่มต้น",
                SortOrder = 1,
                RequiredUnlockStars = 0,
                DefaultConfigVersion = 1,
                CreatedDate = DateTimeOffset.UtcNow,
                UpdatedDate = DateTimeOffset.UtcNow
            };
            database.Stages.Add(stage);

            stageConfig = new StageConfig
            {
                PK = Guid.NewGuid(),
                Code = $"SC_{Guid.NewGuid():N}".Substring(0, 16),
                Status = "PUBLISHED",
                StagePK = stage.PK,
                ConfigVersion = 1,
                RulesetKey = "DEFAULT",
                DurationSeconds = 300,
                MaxTableCapacity = 10,
                DeliveryQueueLimit = 5,
                ChaosConfig = "{}",
                PublishedDate = DateTimeOffset.UtcNow,
                CreatedDate = DateTimeOffset.UtcNow,
                UpdatedDate = DateTimeOffset.UtcNow
            };
            database.StageConfigs.Add(stageConfig);
            await database.SaveChangesAsync(cancellationToken);
        }

        // สร้าง GameSession ACTIVE
        var now = DateTimeOffset.UtcNow;
        var session = new GameSession
        {
            PK = Guid.NewGuid(),
            Code = $"SES_{Guid.NewGuid():N}".Substring(0, 16),
            Status = "ACTIVE",
            UserPK = userId.Value,
            StagePK = stageConfig.StagePK,
            ConfigVersion = stageConfig.ConfigVersion,
            RulesetKey = stageConfig.RulesetKey,
            SessionType = "NORMAL",
            StartedDate = now,
            ExpectedEndDate = now.AddSeconds(stageConfig.DurationSeconds),
            SessionVersion = 1,
            CreatedDate = now,
            UpdatedDate = now
        };
        database.GameSessions.Add(session);
        await database.SaveChangesAsync(cancellationToken);

        var runId = session.PK.ToString();
        
        // ดึงข้อมูล Stage สำหรับ response
        var stageInfo = stage ?? await database.Stages
            .AsNoTracking()
            .SingleOrDefaultAsync(s => s.PK == stageConfig.StagePK, cancellationToken);

        logger.LogInformation(GameEvent, "Player {PlayerId} started a new run {RunId} (SessionPK: {SessionPK}, Stage: {StageKey}), Energy: {Energy}", 
            userId, runId, session.PK, stageInfo?.StageKey ?? "unknown", user.Energy);

        // คำนวณ effective attributes + เวลาตำ canonical ให้ frontend ตั้งค่าเริ่มต้นของรัน
        var startAttributes = await ComputeEffectiveAttributesAsync(userId.Value, session.PK, cancellationToken);
        var startTiming = await ComputePoundTimingAsync(userId.Value, startAttributes, cancellationToken);

        return Ok(new RunResponse(
            RunId: runId,
            Status: "IN_PROGRESS",
            StartedAt: now.ToString("yyyy-MM-ddTHH:mm:ss") + "Z",
            StageId: stageInfo?.StageKey ?? stageConfig.StagePK.ToString(),
            StageName: stageInfo?.DisplayName ?? "Unknown Stage",
            ConfigVersion: stageConfig.ConfigVersion,
            DurationSeconds: stageConfig.DurationSeconds,
            TargetSalesAmount: stageConfig.TargetSalesAmount ?? 0,
            MaxTableCapacity: stageConfig.MaxTableCapacity,
            DeliveryQueueLimit: stageConfig.DeliveryQueueLimit,
            Attributes: startAttributes,
            Timing: startTiming,
            BackgroundUrl: stageInfo?.BackgroundUrl));
    }

    // ==========================================
    // 1.1 GET /api/v1/runs/{runId}/attributes (รีเฟรช effective attributes + เวลาตำกลางรัน)
    // ใช้เมื่อการ์ดหมดอายุ (frontend ไม่ต้องคำนวณ mods เอง) หรือกลับเข้าเกมหลังรีเฟรชหน้า โดย attributes ที่หายไปจะถูกตัดตาม ExpiresAt ให้เอง
    // ==========================================
    [HttpGet("runs/{runId}/attributes")]
    [ProducesResponseType(typeof(RunAttributesResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public async Task<ActionResult<RunAttributesResponse>> GetRunAttributes(
        string runId,
        CancellationToken cancellationToken)
    {
        var userId = GetCurrentUserId();
        if (userId == null) return UnauthorizedProblem();

        var user = await database.Users.SingleOrDefaultAsync(u => u.Id == userId, cancellationToken);
        if (user is null) return UnauthorizedProblem();
        if (user.IsSuspended) return ForbiddenProblem();

        var session = await database.GameSessions
            .SingleOrDefaultAsync(s => (s.PK.ToString() == runId || s.Code == runId) && s.UserPK == userId, cancellationToken);
        if (session is null)
        {
            return NotFound(new ProblemDetails
            {
                Type = "https://tools.ietf.org/html/rfc7807",
                Title = "Run Not Found",
                Status = StatusCodes.Status404NotFound,
                Detail = "ไม่พบรอบเกมนี้"
            });
        }

        if (session.Status != "ACTIVE")
        {
            return Conflict(new ProblemDetails
            {
                Type = "https://tools.ietf.org/html/rfc7807",
                Title = "Run Not Active",
                Status = StatusCodes.Status409Conflict,
                Detail = "รอบเกมนี้จบไปแล้ว"
            });
        }

        // พลังงานอาจฟื้นฟูรายชั่วโมงระหว่างรัน — ปรับให้ตรงก่อนคืนค่า (pattern เดียวกับ inventory/profile)
        await RecoverEnergyAsync(user, cancellationToken);
        await database.SaveChangesAsync(cancellationToken);

        var attributes = await ComputeEffectiveAttributesAsync(userId.Value, session.PK, cancellationToken);
        var timing = await ComputePoundTimingAsync(userId.Value, attributes, cancellationToken);

        return Ok(new RunAttributesResponse(
            RunId: session.PK.ToString(),
            Attributes: attributes,
            Timing: timing,
            RemainingEnergy: user.Energy,
            MaxEnergy: user.MaxEnergy));
    }

    // ==========================================
    // 2. POST /api/v1/runs/{runId}/finish (Finish Run)
    // ==========================================
    [HttpPost("runs/{runId}/finish")]
    [ProducesResponseType(typeof(FinishRunResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<FinishRunResponse>> FinishRun(
        string runId,
        [FromBody] FinishRunRequest request,
        CancellationToken cancellationToken)
    {
        var userId = GetCurrentUserId();
        if (userId == null) return UnauthorizedProblem();

        if (!ModelState.IsValid)
        {
            return ValidationProblem(new ValidationProblemDetails(ModelState)
            {
                Type = "https://tools.ietf.org/html/rfc7807",
                Title = "Bad Request",
                Status = StatusCodes.Status400BadRequest,
                Detail = "Invalid score or metrics provided."
            });
        }

        // ดึงข้อมูลผู้เล่นจากฐานข้อมูลแบบ Track เพื่อให้อัปเดตและบันทึกค่าจริงได้
        var user = await database.Users.SingleOrDefaultAsync(u => u.Id == userId, cancellationToken);
        if (user is null) return UnauthorizedProblem();
        if (user.IsSuspended) return ForbiddenProblem();

        // หา GameSession จาก runId (PK หรือ Code)
        var session = await database.GameSessions
            .SingleOrDefaultAsync(s => (s.PK.ToString() == runId || s.Code == runId) && s.UserPK == userId, cancellationToken);

        // 🛡️ Anti-cheat พื้นฐาน (fail fast ก่อนแตะข้อมูลใด ๆ — รันยัง ACTIVE อยู่ เรียกซ้ำได้):
        // - ค่าติดลบไม่ผ่านอยู่แล้วสำหรับ Score (Range) แต่ TotalServed ไม่มี Range attribute จึงเช็คเอง
        // - ทุกจานต้องตำอย่างน้อย 1 วินาที (frontend clamp PoundSecondsEffective >= 1 และนับเป็นวินาทีจริง)
        //   ดังนั้นเวลาตั้งแต่เริ่มรันต้องไม่ต่ำกว่า TotalServed วินาที — การหยุดพักเครื่องยิ่งทำให้เวลาผ่านมากขึ้นเท่านั้น จึงไม่ตัดผู้เล่นสุจริต
        if (request.TotalServed < 0)
        {
            return BadRequest(new ProblemDetails
            {
                Type = "https://tools.ietf.org/html/rfc7807",
                Title = "Invalid Metrics",
                Status = StatusCodes.Status400BadRequest,
                Detail = "จำนวนจานที่เสิร์ฟต้องไม่ติดลบ"
            });
        }

        // ค่าหักปรับปิดรอบ (ลูกค้าหนี/ใบเตือน) ต้องไม่ติดลบ — client เก่าที่ไม่ส่งมาได้ 0 = ไม่หักเหมือนเดิม
        if (request.TotalFled < 0 || request.TotalWarnings < 0)
        {
            return BadRequest(new ProblemDetails
            {
                Type = "https://tools.ietf.org/html/rfc7807",
                Title = "Invalid Metrics",
                Status = StatusCodes.Status400BadRequest,
                Detail = "จำนวนลูกค้าหนีและใบเตือนต้องไม่ติดลบ"
            });
        }

        if (session is not null && session.Status == "ACTIVE" && request.TotalServed > 0)
        {
            var elapsedSeconds = (DateTimeOffset.UtcNow - session.StartedDate).TotalSeconds;
            if (elapsedSeconds < request.TotalServed)
            {
                var tooFast = new ProblemDetails
                {
                    Type = "https://tools.ietf.org/html/rfc7807",
                    Title = "Run Too Fast",
                    Status = StatusCodes.Status409Conflict,
                    Detail = $"เวลาของรอบ ({elapsedSeconds:0} วินาที) น้อยกว่าจำนวนจานที่อ้างว่าเสิร์ฟ ({request.TotalServed} จาน) จึงไม่สามารถจบรอบนี้ได้"
                };
                tooFast.Extensions["code"] = "RUN_TOO_FAST";
                logger.LogWarning(GameEvent, "FinishRun rejected RUN_TOO_FAST for player {PlayerId} run {RunId}: elapsed {Elapsed}s served {Served}",
                    userId, runId, Math.Round(elapsedSeconds), request.TotalServed);
                return Conflict(tooFast);
            }
        }

        // เตรียมตัวแปรสำหรับ Stage Progress
        decimal grossRevenue = request.Score;
        decimal netProfit = 0;
        int earnedStars = 0;
        bool targetReached = false;
        decimal stageTargetSales = 0;

        // 🍽️ จำนวนวัตถุดิบที่ใช้จริงในรอบ (frontend รายงานเป็นจำนวนช้อนต่อ ItemKey)
        // ถ้าไม่ส่ง IngredientsUsed (client เก่า) จะ fallback เป็นโหมดเดิม: หัก TotalServed จากทุกวัตถุดิบที่มี
        var useReportedUsage = request.IngredientsUsed is { Count: > 0 };
        Dictionary<string, int>? reportedUsage = null;
        if (useReportedUsage)
        {
            var masterIngredients = await database.Ingredients
                .AsNoTracking()
                .Where(i => i.Status == "ACTIVE")
                .ToListAsync(cancellationToken);
            var masterByKey = masterIngredients.ToDictionary(i => i.ItemKey, StringComparer.OrdinalIgnoreCase);

            reportedUsage = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);
            foreach (var entry in request.IngredientsUsed!)
            {
                if (entry.Value < 0 || !masterByKey.TryGetValue(entry.Key, out var master))
                {
                    return BadRequest(new ProblemDetails
                    {
                        Type = "https://tools.ietf.org/html/rfc7807",
                        Title = "Invalid IngredientsUsed",
                        Status = StatusCodes.Status400BadRequest,
                        Detail = $"วัตถุดิบ '{entry.Key}' ไม่ถูกต้องหรือไม่พบในระบบ"
                    });
                }

                reportedUsage[master.ItemKey] = reportedUsage.GetValueOrDefault(master.ItemKey) + entry.Value;
            }
        }

        // 🍽️ ตรวจสอบวัตถุดิบก่อนแตะข้อมูลใด ๆ (fail fast)
        var ownedIngredients = new List<PlayerIngredient>();
        if (request.TotalServed > 0 || useReportedUsage)
        {
            ownedIngredients = await database.PlayerIngredients
                .Include(pi => pi.Ingredient)
                .Where(i => i.PlayerPK == userId)
                .ToListAsync(cancellationToken);

            if (ownedIngredients.Count == 0)
            {
                return Conflict(new ProblemDetails
                {
                    Type = "https://tools.ietf.org/html/rfc7807",
                    Title = "Insufficient Ingredients",
                    Status = StatusCodes.Status409Conflict,
                    Detail = "ไม่มีวัตถุดิบในคลัง"
                });
            }

            if (!useReportedUsage)
            {
                // โหมดเดิม: หักเฉพาะวัตถุดิบพื้นฐาน (basic) ต่อจำนวนที่เสิร์ฟ — premium/special ไม่ถูกหักโดยอัตโนมัติ
                var basicOwned = ownedIngredients
                    .Where(pi => string.Equals(pi.Ingredient?.Category, "basic", StringComparison.OrdinalIgnoreCase))
                    .ToList();
                if (request.TotalServed > 0 && basicOwned.Count == 0)
                {
                    return Conflict(new ProblemDetails
                    {
                        Type = "https://tools.ietf.org/html/rfc7807",
                        Title = "Insufficient Ingredients",
                        Status = StatusCodes.Status409Conflict,
                        Detail = "ไม่มีวัตถุดิบพื้นฐานในคลัง"
                    });
                }
                foreach (var playerIng in basicOwned)
                {
                    if (playerIng.Quantity < request.TotalServed)
                    {
                        var displayName = playerIng.Ingredient?.DisplayName ?? playerIng.ItemKey;
                        return Conflict(new ProblemDetails
                        {
                            Type = "https://tools.ietf.org/html/rfc7807",
                            Title = "Insufficient Ingredients",
                            Status = StatusCodes.Status409Conflict,
                            Detail = $"วัตถุดิบ {displayName} ไม่พอ (ต้องการ {request.TotalServed} มี {playerIng.Quantity})"
                        });
                    }
                }
            }
            else
            {
                // โหมดใช้จริง: ตรวจเฉพาะวัตถุดิบที่รายงานว่าใช้เท่านั้น
                foreach (var entry in reportedUsage!.Where(e => e.Value > 0))
                {
                    var playerIng = ownedIngredients.FirstOrDefault(pi =>
                        string.Equals(pi.Ingredient?.ItemKey ?? pi.ItemKey, entry.Key, StringComparison.OrdinalIgnoreCase));
                    var available = playerIng?.Quantity ?? 0;
                    if (available < entry.Value)
                    {
                        var displayName = playerIng?.Ingredient?.DisplayName ?? entry.Key;
                        return Conflict(new ProblemDetails
                        {
                            Type = "https://tools.ietf.org/html/rfc7807",
                            Title = "Insufficient Ingredients",
                            Status = StatusCodes.Status409Conflict,
                            Detail = $"วัตถุดิบ {displayName} ไม่พอ (ต้องการ {entry.Value} มี {available})"
                        });
                    }
                }
            }
        }

        if (session is not null && session.Status == "ACTIVE")
        {
            session.Status = "COMPLETED";
            session.EndedDate = DateTimeOffset.UtcNow;
            session.SettledDate = DateTimeOffset.UtcNow;
            session.UpdatedDate = DateTimeOffset.UtcNow;

            // ดึง StageConfig เพื่อคำนวณ NetProfit และ EarnedStars
            var stageConfig = await database.StageConfigs
                .AsNoTracking()
                .SingleOrDefaultAsync(sc => sc.StagePK == session.StagePK && sc.ConfigVersion == session.ConfigVersion, cancellationToken);

            if (stageConfig is not null)
            {
                stageTargetSales = stageConfig.TargetSalesAmount ?? 0;
                var costRate = stageConfig.RawMaterialCostRate ?? 0.30m;
                netProfit = grossRevenue * (1 - costRate);

                // คำนวณดาวจาก % ของ TargetSalesAmount ที่ทำได้
                var target = stageConfig.TargetSalesAmount ?? 0;
                if (target > 0)
                {
                    var ratio = grossRevenue / target;
                    earnedStars = ratio >= 1.0m ? 3 : ratio >= 0.7m ? 2 : ratio >= 0.4m ? 1 : 0;
                    targetReached = ratio >= 1.0m;
                }
                else
                {
                    // ไม่มี target - ให้ 1 ดาวถ้ามีรายได้
                    earnedStars = grossRevenue > 0 ? 1 : 0;
                }

                session.GrossRevenue = grossRevenue;
                session.NetProfit = netProfit;
                session.EarnedStars = earnedStars;

                // อัปเดต PlayerStageProgress
                var progress = await database.PlayerStageProgress
                    .SingleOrDefaultAsync(p => p.UserPK == userId.Value && p.StagePK == session.StagePK, cancellationToken);

                if (progress is null)
                {
                    // สร้าง progress ใหม่
                    progress = new PlayerStageProgress
                    {
                        PK = Guid.NewGuid(),
                        Code = $"PSP_{Guid.NewGuid():N}".Substring(0, 16),
                        Status = earnedStars > 0 ? "COMPLETED" : "UNLOCKED",
                        UserPK = userId.Value,
                        StagePK = session.StagePK,
                        BestStars = earnedStars,
                        TotalStars = earnedStars,
                        BestNetProfit = netProfit,
                        FirstCompletedDate = targetReached ? DateTimeOffset.UtcNow : null,
                        LastPlayedDate = DateTimeOffset.UtcNow,
                        CreatedDate = DateTimeOffset.UtcNow,
                        UpdatedDate = DateTimeOffset.UtcNow
                    };
                    database.PlayerStageProgress.Add(progress);
                }
                else
                {
                    // อัปเดตสถิติเดิม
                    progress.BestStars = Math.Max(progress.BestStars, earnedStars);
                    progress.TotalStars += earnedStars;
                    if (netProfit > progress.BestNetProfit)
                    {
                        progress.BestNetProfit = netProfit;
                    }
                    if (targetReached && progress.FirstCompletedDate == null)
                    {
                        progress.FirstCompletedDate = DateTimeOffset.UtcNow;
                    }
                    progress.LastPlayedDate = DateTimeOffset.UtcNow;
                    progress.UpdatedDate = DateTimeOffset.UtcNow;

                    // อัปเดต Status: COMPLETED ถ้าเคยได้ดาว, ไม่งั้น UNLOCKED
                    if (progress.BestStars > 0)
                    {
                        progress.Status = "COMPLETED";
                    }
                    else if (progress.Status == "LOCKED")
                    {
                        progress.Status = "UNLOCKED";
                    }
                }

                logger.LogInformation(GameEvent, 
                    "Player {PlayerId} stage {StagePK} progress updated: EarnedStars={EarnedStars}, BestStars={BestStars}, TotalStars={TotalStars}, GrossRevenue={Gross}, NetProfit={Net}",
                    userId, session.StagePK, earnedStars, progress.BestStars, progress.TotalStars, grossRevenue, netProfit);
            }
        }

        // หักปรับตอนปิดรอบ: ลูกค้าหนี 1 คน หัก 1%, ใบเตือน 1 ใบ หัก 1% — คิดจากฐานยอดเป้าหมายด่าน (TargetSalesAmount)
        // ใช้ฐาน target แทนคะแนนที่ทำได้ เพื่อให้ผู้เล่นกวน ๆ ที่ทำยอดได้น้อยแต่ปล่อยลูกค้าหนีเยอะโดนหักเกินยอดจริงและติดลบได้
        // (ด่านที่ไม่มี target หรือปิดรอบนอก session ACTIVE ใช้คะแนนที่ส่งตรวจเป็นฐานแทน) คิดแยกตามรายการแล้วปัดเศษลง
        // ยอดขายรวม/ดาว/กำไรสุทธิยังคิดจาก Score เต็มเหมือนเดิม ส่วนเหรียญรางวัลคิดจากคะแนนสุทธิหลังหัก
        // ถ้าหักเกินยอด คะแนนสุทธิติดลบ และเหรียญติดลบจะถูกหักต่อจากกระเป๋าผ่าน SyncWalletBalanceAsync (ลง DEBIT ให้เอง)
        var penaltyBase = stageTargetSales > 0 ? (long)stageTargetSales : request.Score;
        var fledPenaltyScore = (int)Math.Clamp(penaltyBase * request.TotalFled / 100, 0, int.MaxValue);
        var warningPenaltyScore = (int)Math.Clamp(penaltyBase * request.TotalWarnings / 100, 0, int.MaxValue);
        var effectiveScoreLong = (long)request.Score - fledPenaltyScore - warningPenaltyScore;
        var effectiveScore = (int)Math.Clamp(effectiveScoreLong, int.MinValue, int.MaxValue);
        var penaltyScore = request.Score - effectiveScore;

        // คำนวณเหรียญรางวัลและอัปเดตสถิติจริงลงในฐานข้อมูล
        int earnedCoins = effectiveScore / 10;
        var oldCoins = user.Coins;
        user.Coins += earnedCoins;
        await SyncWalletBalanceAsync(user.Id, oldCoins, user.Coins, cancellationToken);
        user.TotalServed += request.TotalServed;

        // อัปเดตความคืบหน้าภารกิจประเภทเสิร์ฟอาหาร (serve missions) ตามจำนวนจานที่เสิร์ฟในรอบนี้
        var playerMissionsForProgress = await database.PlayerMissions
            .Where(pm => pm.PlayerPK == userId.Value && !pm.IsClaimed)
            .ToListAsync(cancellationToken);

        foreach (var pm in playerMissionsForProgress)
        {
            pm.Progress += request.TotalServed;
            if (pm.Progress >= pm.TargetValue && !pm.IsCompleted)
            {
                pm.IsCompleted = true;
            }
            pm.UpdatedDate = DateTimeOffset.UtcNow;
        }

        bool isNewBest = effectiveScore > user.BestScore;
        if (isNewBest)
        {
            user.BestScore = effectiveScore;
        }

        // 🍽️ หักวัตถุดิบ — โหมดใช้จริง: หักตามจำนวนที่รายงานต่อ ItemKey, โหมดเดิม: หัก TotalServed จากวัตถุดิบพื้นฐาน (basic) เท่านั้น
        var consumedIngredients = new Dictionary<string, int>();
        if (useReportedUsage && reportedUsage is not null)
        {
            foreach (var entry in reportedUsage.Where(e => e.Value > 0))
            {
                // ตรวจความพอแล้วด้านบนแบบ fail fast — รายการที่ผ่านต้องมี record ในคลัง
                var playerIng = ownedIngredients.FirstOrDefault(pi =>
                    string.Equals(pi.Ingredient?.ItemKey ?? pi.ItemKey, entry.Key, StringComparison.OrdinalIgnoreCase));
                if (playerIng is null) continue;

                playerIng.Quantity -= entry.Value;
                playerIng.UpdatedDate = DateTimeOffset.UtcNow;
                consumedIngredients[entry.Key] = entry.Value;
            }
        }
        else
        {
            // โหมดเดิม: หักเฉพาะวัตถุดิบพื้นฐาน (basic) — ต้องตรงกับที่ตรวจด้านบน
            foreach (var playerIng in ownedIngredients
                .Where(pi => string.Equals(pi.Ingredient?.Category, "basic", StringComparison.OrdinalIgnoreCase)))
            {
                playerIng.Quantity -= request.TotalServed;
                playerIng.UpdatedDate = DateTimeOffset.UtcNow;
                consumedIngredients[playerIng.Ingredient?.ItemKey ?? playerIng.ItemKey] = request.TotalServed;
            }
        }

        // นับรอบการเล่นเมื่อจบรอบ (เก็บในโปรไฟล์ผู้เล่น แสดงในหน้า profile ของเกม)
        user.RunsPlayed++;

        await database.SaveChangesAsync(cancellationToken);

        logger.LogInformation(GameEvent, "Player {PlayerId} finished run {RunId} with score {Score}, penalty {PenaltyScore} (fled {TotalFled}, warnings {TotalWarnings}), effective {EffectiveScore}, earned {Coins} coins, served {TotalServed}, stars {Stars}, consumed: {Consumed}", 
            userId, runId, request.Score, penaltyScore, request.TotalFled, request.TotalWarnings, effectiveScore, earnedCoins, request.TotalServed, earnedStars, string.Join(", ", consumedIngredients.Select(kvp => $"{kvp.Key}:{kvp.Value}")));

        return Ok(new FinishRunResponse(
            RunId: runId,
            Score: request.Score,
            CoinsEarned: earnedCoins,
            TotalCoins: user.Coins,
            NewBestScore: isNewBest,
            ConsumedIngredients: consumedIngredients,
            GrossRevenue: grossRevenue,
            NetProfit: netProfit,
            EarnedStars: earnedStars,
            TargetReached: targetReached,
            PenaltyScore: penaltyScore,
            EffectiveScore: effectiveScore));
    }

    // ==========================================
    // 3. GET /api/v1/leaderboard (Leaderboard)
    // ==========================================
    [HttpGet("leaderboard")]
    [ProducesResponseType(typeof(LeaderboardResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    public async Task<ActionResult<LeaderboardResponse>> GetLeaderboard(CancellationToken cancellationToken)
    {
        var userId = GetCurrentUserId();
        if (userId == null) return UnauthorizedProblem();

        // ดึงข้อมูลผู้เล่นปัจจุบัน
        var currentPlayer = await database.Users.AsNoTracking()
            .SingleOrDefaultAsync(u => u.Id == userId, cancellationToken);
        if (currentPlayer is null) return UnauthorizedProblem();

        // ดึงอันดับผู้เล่นจริงจากฐานข้อมูล เรียงคะแนนดีที่สุดจากมากไปน้อย
        var allPlayers = await database.Users.AsNoTracking()
            .Where(u => !u.IsSuspended)
            .OrderByDescending(u => u.BestScore)
            .ThenBy(u => u.CreatedAtUtc)
            .Select(u => new LeaderboardItem(
                Rank: 0, // จะกำหนดอันดับในลูปถัดไป
                PlayerId: $"p_{u.Id:N}".Substring(0, 12),
                DisplayName: u.DisplayName ?? u.UserName ?? "ร้านใหม่",
                BestScore: u.BestScore,
                AvatarUrl: u.AvatarUrl ?? "/assets/images/avatars/default.png"))
            .ToListAsync(cancellationToken);

        for (int i = 0; i < allPlayers.Count; i++)
        {
            var p = allPlayers[i];
            allPlayers[i] = new LeaderboardItem(i + 1, p.PlayerId, p.DisplayName, p.BestScore, p.AvatarUrl);
        }

        var leaders = allPlayers.Take(50).ToList();

        // คำนวณอันดับของผู้เล่นปัจจุบันจากผู้เล่นทั้งหมดที่มีคะแนนมากกว่า
        var myRank = allPlayers.Count(l => l.BestScore > currentPlayer.BestScore) + 1;
        var me = new LeaderboardItem(
            Rank: myRank,
            PlayerId: $"p_{currentPlayer.Id:N}".Substring(0, 12),
            DisplayName: currentPlayer.DisplayName ?? currentPlayer.UserName ?? "ร้านใหม่",
            BestScore: currentPlayer.BestScore,
            AvatarUrl: currentPlayer.AvatarUrl ?? "/assets/images/avatars/default.png");

        return Ok(new LeaderboardResponse(leaders, me));
    }

    // ==========================================
    // 3b. GET /api/v1/leaderboard/daily (Leaderboard ประจำวัน)
    // ==========================================
    [HttpGet("leaderboard/daily")]
    [ProducesResponseType(typeof(DailyLeaderboardResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    public async Task<ActionResult<DailyLeaderboardResponse>> GetDailyLeaderboard(CancellationToken cancellationToken)
    {
        var userId = GetCurrentUserId();
        if (userId == null) return UnauthorizedProblem();

        // ใช้ DateTimeOffset offset=0 (UTC) เท่านั้น — Npgsql ไม่อนุญาต offset อื่นกับ timestamptz
        var todayStart = new DateTimeOffset(DateTime.UtcNow.Date, TimeSpan.Zero);
        var todayEnd = todayStart.AddDays(1);

        // ดึงเซสชันที่จบภายในวันนี้ (UTC) และสถานะ COMPLETED เท่านั้น
        var todaySessions = await database.GameSessions
            .AsNoTracking()
            .Where(gs => gs.EndedDate.HasValue
                && gs.EndedDate.Value >= todayStart
                && gs.EndedDate.Value < todayEnd
                && gs.Status == "COMPLETED")
            .ToListAsync(cancellationToken);

        // กรองเฉพาะผู้เล่นที่ไม่ถูกระงับ
        var activeUsers = await database.Users.AsNoTracking()
            .Where(u => !u.IsSuspended)
            .ToDictionaryAsync(u => u.Id, cancellationToken);

        // จัดกลุ่มโดยผู้ใช้ เอาคะแนนสูงสุดของวันนั้น (DailyRating ก่อน ถ้าไม่มีใช้ GrossRevenue)
        var userBest = todaySessions
            .GroupBy(gs => gs.UserPK)
            .Select(g => new
            {
                UserPK = g.Key,
                Score = g.Max(gs => gs.DailyRating ?? gs.GrossRevenue ?? 0m),
                PlayedAt = g.Max(gs => gs.EndedDate)
            })
            .Where(x => activeUsers.ContainsKey(x.UserPK))
            .OrderByDescending(x => x.Score)
            .ThenBy(x => x.PlayedAt)
            .ToList();

        var leaders = userBest
            .Select((x, i) =>
            {
                var u = activeUsers[x.UserPK];
                return new DailyLeaderboardItem(
                    Rank: i + 1,
                    PlayerId: $"p_{x.UserPK:N}".Substring(0, 12),
                    DisplayName: u.DisplayName ?? u.UserName ?? "ร้านใหม่",
                    Score: x.Score,
                    AvatarUrl: u.AvatarUrl ?? "/assets/images/avatars/default.png",
                    PlayedAt: x.PlayedAt);
            })
            .Take(50)
            .ToList();

        // อันดับของตัวเองวันนี้
        var myEntry = userBest.FirstOrDefault(x => x.UserPK == userId.Value);
        DailyLeaderboardItem? me = null;
        if (myEntry is not null)
        {
            var myRank = userBest.Count(x => x.Score > myEntry.Score) + 1;
            var u = activeUsers[userId.Value];
            me = new DailyLeaderboardItem(
                Rank: myRank,
                PlayerId: $"p_{userId.Value:N}".Substring(0, 12),
                DisplayName: u.DisplayName ?? u.UserName ?? "ร้านใหม่",
                Score: myEntry.Score,
                AvatarUrl: u.AvatarUrl ?? "/assets/images/avatars/default.png",
                PlayedAt: myEntry.PlayedAt);
        }

        return Ok(new DailyLeaderboardResponse(leaders, me));
    }

    // ==========================================
    // 4. POST /api/v1/shop/upgrades/{upgradeId}/purchase (Purchase Upgrade)
    // ==========================================
    [HttpPost("shop/upgrades/{upgradeId}/purchase")]
    [ProducesResponseType(typeof(PurchaseResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public async Task<ActionResult<PurchaseResponse>> PurchaseUpgrade(
        string upgradeId,
        CancellationToken cancellationToken)
    {
        var userId = GetCurrentUserId();
        if (userId == null) return UnauthorizedProblem();

        var user = await database.Users.SingleOrDefaultAsync(u => u.Id == userId, cancellationToken);
        if (user is null) return UnauthorizedProblem();
        if (user.IsSuspended) return ForbiddenProblem();

        // หาไอเทมอัปเกรดที่ยังเผยแพร่อยู่
        var upgrade = await database.Upgrades
            .SingleOrDefaultAsync(u => u.UpgradeKey == upgradeId && u.Status == "PUBLISHED", cancellationToken);
        if (upgrade is null)
        {
            return NotFound(new ProblemDetails
            {
                Type = "https://tools.ietf.org/html/rfc7807",
                Title = "Upgrade Not Found",
                Status = StatusCodes.Status404NotFound,
                Detail = $"ไม่พบไอเทมอัปเกรด '{upgradeId}'."
            });
        }

        // ระดับอัปเกรดปัจจุบันของผู้เล่น (แบบ Track เพื่อให้อัปเดตและบันทึกค่าจริงได้)
        var playerUpgrade = await database.PlayerUpgrades
            .SingleOrDefaultAsync(pu => pu.PlayerPK == userId.Value && pu.UpgradePK == upgrade.PK, cancellationToken);
        var currentLevel = playerUpgrade?.Level ?? 0;

        if (currentLevel >= upgrade.MaxLevel)
        {
            return Conflict(new ProblemDetails
            {
                Type = "https://tools.ietf.org/html/rfc7807",
                Title = "Upgrade Maxed",
                Status = StatusCodes.Status409Conflict,
                Detail = "อัปเกรดนี้ถึงระดับสูงสุดแล้ว."
            });
        }

        // ราคาต่อระดับ = ราคาพื้นฐาน * (เลเวลปัจจุบัน + 1) ให้ตรงกับหน้า Shop
        var basePrice = (int)upgrade.Price;
        var diamondPrice = upgrade.DiamondPrice;
        var coinCost = basePrice * (currentLevel + 1);
        var diamondCost = diamondPrice > 0 ? (int)(diamondPrice * (currentLevel + 1)) : 0;
        bool paidWithDiamonds = diamondPrice > 0 && user.Diamonds >= diamondCost;

        if (user.Coins < coinCost)
        {
            var insufficient = new ProblemDetails
            {
                Type = "https://tools.ietf.org/html/rfc7807",
                Title = "Insufficient Coins",
                Status = StatusCodes.Status409Conflict,
                Detail = $"ต้องใช้ {coinCost} เหรียญ แต่มี {user.Coins} เหรียญ."
            };
            insufficient.Extensions["code"] = "INSUFFICIENT_COINS";
            return Conflict(insufficient);
        }

        // หักค่าเหรียญและอัปเดตเลเวลอัปเกรด
        var oldCoins = user.Coins;
        user.Coins -= coinCost;
        user.UpdatedDate = DateTimeOffset.UtcNow;

        var newLevel = currentLevel + 1;
        if (playerUpgrade is null)
        {
            playerUpgrade = new PlayerUpgrade
            {
                PK = Guid.NewGuid(),
                Code = $"PU_{Guid.NewGuid():N}".Substring(0, 16),
                Status = "ACTIVE",
                PlayerPK = userId.Value,
                UpgradePK = upgrade.PK,
                Level = newLevel,
                CreatedDate = DateTimeOffset.UtcNow,
                UpdatedDate = DateTimeOffset.UtcNow
            };
            database.PlayerUpgrades.Add(playerUpgrade);
        }
        else
        {
            playerUpgrade.Level = newLevel;
            playerUpgrade.UpdatedDate = DateTimeOffset.UtcNow;
        }

        // บันทึกธุรกรรมลดเหรียญลง WalletTransactions (DEBIT)
        await SyncWalletBalanceAsync(user.Id, oldCoins, user.Coins, cancellationToken);

        await database.SaveChangesAsync(cancellationToken);

        logger.LogInformation(GameEvent, "Player {PlayerId} purchased upgrade {UpgradeId} to level {Level} for {Cost} coins", userId, upgradeId, newLevel, coinCost);

        return Ok(new PurchaseResponse(
            UpgradeId: upgradeId,
            NewLevel: newLevel,
            RemainingCoins: user.Coins,
            RemainingDiamonds: user.Diamonds));
    }

    // ==========================================
    // 4.1 GET /api/v1/shop/cosmetics (ร้านเครื่องแต่งกาย — ราคาจากตาราง Cosmetics master)
    // ==========================================
    [HttpGet("shop/cosmetics")]
    [ProducesResponseType(typeof(CosmeticsShopResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(StatusCodes.Status500InternalServerError)]
    public async Task<ActionResult<CosmeticsShopResponse>> GetCosmeticsShop(CancellationToken cancellationToken)
    {
        try
        {
            var userId = GetCurrentUserId();
            if (userId == null) return UnauthorizedProblem();

            var user = await database.Users.AsNoTracking().SingleOrDefaultAsync(u => u.Id == userId.Value, cancellationToken);
            if (user is null) return UnauthorizedProblem();
            if (user.IsSuspended) return ForbiddenProblem();

            var masters = await database.Cosmetics.AsNoTracking()
                .Where(c => c.Status == "PUBLISHED")
                .OrderBy(c => c.SortOrder)
                .ThenBy(c => c.DisplayName)
                .ToListAsync(cancellationToken);

            var ownedByKey = (await database.PlayerCosmetics.AsNoTracking()
                    .Where(c => c.PlayerPK == userId.Value)
                    .ToListAsync(cancellationToken))
                .GroupBy(c => c.CosmeticKey)
                .ToDictionary(g => g.Key, g => g.First());

            var now = DateTimeOffset.UtcNow;
            var items = masters.Select(m =>
            {
                ownedByKey.TryGetValue(m.CosmeticKey, out var ownedRow);
                var owned = ownedRow is not null && ownedRow.Unlocked;
                var available = !(m.IsLimited && m.LimitedUntil.HasValue && m.LimitedUntil.Value <= now);
                return new CosmeticShopItem(
                    CosmeticKey: m.CosmeticKey,
                    DisplayName: m.DisplayName,
                    Description: m.Description,
                    Category: m.Category,
                    CurrencyCode: m.CurrencyCode,
                    Price: m.Price,
                    ImageUrl: m.ImageUrl ?? "/assets/images/cosmetics/default.png",
                    SortOrder: m.SortOrder,
                    IsLimited: m.IsLimited,
                    LimitedUntil: m.LimitedUntil,
                    Owned: owned,
                    Equipped: owned && ownedRow!.IsEquipped,
                    IsAvailable: available);
            }).ToList();

            return Ok(new CosmeticsShopResponse(items, user.Coins, user.Diamonds));
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "An error occurred while fetching cosmetics shop.");
            return StatusCode(StatusCodes.Status500InternalServerError, new ProblemDetails
            {
                Type = "https://tools.ietf.org/html/rfc7807",
                Title = "Backend Error",
                Status = StatusCodes.Status500InternalServerError,
                Detail = "An unexpected error occurred while loading cosmetics shop."
            });
        }
    }

    // ==========================================
    // 4.2 POST /api/v1/shop/cosmetics/{cosmeticKey}/purchase (ซื้อเครื่องแต่งกาย)
    // ==========================================
    [HttpPost("shop/cosmetics/{cosmeticKey}/purchase")]
    [ProducesResponseType(typeof(PurchaseCosmeticResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public async Task<ActionResult<PurchaseCosmeticResponse>> PurchaseCosmetic(
        string cosmeticKey,
        CancellationToken cancellationToken)
    {
        var userId = GetCurrentUserId();
        if (userId == null) return UnauthorizedProblem();

        var user = await database.Users.SingleOrDefaultAsync(u => u.Id == userId, cancellationToken);
        if (user is null) return UnauthorizedProblem();
        if (user.IsSuspended) return ForbiddenProblem();

        var master = await database.Cosmetics
            .SingleOrDefaultAsync(c => c.CosmeticKey == cosmeticKey && c.Status == "PUBLISHED", cancellationToken);
        if (master is null)
        {
            return NotFound(new ProblemDetails
            {
                Type = "https://tools.ietf.org/html/rfc7807",
                Title = "Cosmetic Not Found",
                Status = StatusCodes.Status404NotFound,
                Detail = $"ไม่พบเครื่องแต่งกาย '{cosmeticKey}'."
            });
        }

        if (master.IsLimited && master.LimitedUntil.HasValue && master.LimitedUntil.Value <= DateTimeOffset.UtcNow)
        {
            return Conflict(new ProblemDetails
            {
                Type = "https://tools.ietf.org/html/rfc7807",
                Title = "Cosmetic Unavailable",
                Status = StatusCodes.Status409Conflict,
                Detail = "เครื่องแต่งกายชิ้นนี้หมดเวลาจำหน่ายแล้ว."
            });
        }

        var existing = await database.PlayerCosmetics
            .SingleOrDefaultAsync(c => c.PlayerPK == userId.Value && c.CosmeticKey == master.CosmeticKey, cancellationToken);
        if (existing is not null && existing.Unlocked)
        {
            var alreadyOwned = new ProblemDetails
            {
                Type = "https://tools.ietf.org/html/rfc7807",
                Title = "Already Owned",
                Status = StatusCodes.Status409Conflict,
                Detail = "มีเครื่องแต่งกายชิ้นนี้อยู่แล้ว."
            };
            alreadyOwned.Extensions["code"] = "ALREADY_OWNED";
            return Conflict(alreadyOwned);
        }

        var cost = master.Price;
        var currency = master.CurrencyCode.ToUpperInvariant();
        if (cost > 0 && currency == "COINS")
        {
            if (user.Coins < cost)
            {
                var insufficient = new ProblemDetails
                {
                    Type = "https://tools.ietf.org/html/rfc7807",
                    Title = "Insufficient Coins",
                    Status = StatusCodes.Status409Conflict,
                    Detail = $"ต้องใช้ {cost} เหรียญ แต่มี {user.Coins} เหรียญ."
                };
                insufficient.Extensions["code"] = "INSUFFICIENT_COINS";
                return Conflict(insufficient);
            }
        }
        else if (cost > 0 && currency == "DIAMONDS")
        {
            if (user.Diamonds < cost)
            {
                var insufficient = new ProblemDetails
                {
                    Type = "https://tools.ietf.org/html/rfc7807",
                    Title = "Insufficient Diamonds",
                    Status = StatusCodes.Status409Conflict,
                    Detail = $"ต้องใช้ {cost} เพชร แต่มี {user.Diamonds} เพชร."
                };
                insufficient.Extensions["code"] = "INSUFFICIENT_DIAMONDS";
                return Conflict(insufficient);
            }
        }
        else if (cost > 0)
        {
            return Conflict(new ProblemDetails
            {
                Type = "https://tools.ietf.org/html/rfc7807",
                Title = "Invalid Currency",
                Status = StatusCodes.Status409Conflict,
                Detail = $"สกุลเงินของเครื่องแต่งกาย '{master.CosmeticKey}' ไม่ถูกต้อง."
            });
        }

        // หักเงินตามสกุลของ master (coins ลง WalletTransactions ผ่าน SyncWalletBalanceAsync, diamonds หักตรงเหมือน refill)
        if (cost > 0 && currency == "COINS")
        {
            var oldCoins = user.Coins;
            user.Coins -= (int)cost;
            await SyncWalletBalanceAsync(user.Id, oldCoins, user.Coins, cancellationToken);
        }
        else if (cost > 0 && currency == "DIAMONDS")
        {
            user.Diamonds -= (int)cost;
        }
        user.UpdatedDate = DateTimeOffset.UtcNow;

        var now = DateTimeOffset.UtcNow;
        if (existing is null)
        {
            existing = new PlayerCosmetic
            {
                PK = Guid.NewGuid(),
                Code = $"PC_{Guid.NewGuid():N}".Substring(0, 16),
                Status = "ACTIVE",
                PlayerPK = userId.Value,
                CosmeticPK = master.PK,
                CosmeticKey = master.CosmeticKey,
                DisplayName = master.DisplayName,
                Unlocked = true,
                IsEquipped = false,
                ImageUrl = master.ImageUrl,
                CreatedDate = now,
                UpdatedDate = now
            };
            database.PlayerCosmetics.Add(existing);
        }
        else
        {
            // แถวเดิมที่ยังไม่ unlock (เช่น แถว default) — ปลดล็อกแถวเดิมแทนการสร้างซ้ำ (unique PlayerPK+CosmeticKey)
            existing.Status = "ACTIVE";
            existing.CosmeticPK = master.PK;
            existing.DisplayName = master.DisplayName;
            existing.Unlocked = true;
            existing.ImageUrl = master.ImageUrl;
            existing.UpdatedDate = now;
        }

        await database.SaveChangesAsync(cancellationToken);

        logger.LogInformation(GameEvent, "Player {PlayerId} purchased cosmetic {CosmeticKey} for {Cost} {Currency}", userId, master.CosmeticKey, cost, currency);

        return Ok(new PurchaseCosmeticResponse(
            CosmeticKey: master.CosmeticKey,
            DisplayName: master.DisplayName,
            Category: master.Category,
            CurrencyCode: currency,
            Price: cost,
            RemainingCoins: user.Coins,
            RemainingDiamonds: user.Diamonds,
            Owned: true,
            Equipped: existing.IsEquipped));
    }

    // ==========================================
    // 5. GET /api/v1/players/me (Full Player Status)
    // ==========================================
     [HttpGet("players/me")]
    [ProducesResponseType(typeof(FullPlayerResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    public async Task<ActionResult<FullPlayerResponse>> GetFullPlayerProfile(CancellationToken cancellationToken)
    {
        var userId = GetCurrentUserId();
        if (userId == null) return UnauthorizedProblem();

        var user = await database.Users.SingleOrDefaultAsync(u => u.Id == userId, cancellationToken);
        if (user is null) return UnauthorizedProblem();
        if (user.IsSuspended) return ForbiddenProblem();

        // 🔋 Energy Recovery
        await RecoverEnergyAsync(user, cancellationToken);
        await database.SaveChangesAsync(cancellationToken);

        // อ่านและส่งคืนข้อมูลจริงจาก Database
        return Ok(new FullPlayerResponse(
            Id: $"p_{user.Id:N}".Substring(0, 12),
            Username: user.UserName,
            DisplayName: user.DisplayName ?? user.UserName ?? "ผู้เล่นใหม่",
            Level: user.Level,
            Coins: user.Coins,
            Diamonds: user.Diamonds,
            Energy: user.Energy,
            MaxEnergy: user.MaxEnergy,
            BestScore: user.BestScore,
            TotalServed: user.TotalServed,
            Upgrades: await database.GetPlayerUpgradeLevelsAsync(userId.Value, cancellationToken),
            CreatedAt: user.CreatedAtUtc.ToString("yyyy-MM-ddTHH:mm:ss") + "Z",
            AvatarUrl: user.AvatarUrl ?? "/assets/images/avatars/default.png",
            RunsPlayed: user.RunsPlayed));
    }

    // ==========================================
    // GET /api/v1/profile (Init Profile สำหรับเข้าเกม)
    // ==========================================
    [HttpGet("profile")]
    [ProducesResponseType(typeof(ProfileResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(StatusCodes.Status500InternalServerError)]
    public async Task<ActionResult<ProfileResponse>> GetInitProfile(CancellationToken cancellationToken)
    {
        try
        {
            var userId = GetCurrentUserId();
            if (userId == null) return UnauthorizedProblem();

            var user = await database.Users
                .SingleOrDefaultAsync(u => u.Id == userId.Value, cancellationToken);

            if (user is null) return UnauthorizedProblem();
            if (user.IsSuspended) return ForbiddenProblem();

            // 🔋 Energy Recovery
            await RecoverEnergyAsync(user, cancellationToken);
            await database.SaveChangesAsync(cancellationToken);

            int joinedDays = Math.Max(1, (int)(DateTimeOffset.UtcNow - user.CreatedAtUtc).TotalDays);

            var response = new ProfileResponse(
                Id: $"p_{user.Id:N}".Substring(0, 12),
                DisplayName: user.DisplayName ?? user.UserName ?? $"ร้านใหม่ #{user.Id.ToString("N").Substring(0, 4).ToUpper()}",
                Email: user.Email,
                Level: user.Level,
                Coins: user.Coins,
                Diamonds: user.Diamonds,
                Energy: user.Energy,
                MaxEnergy: user.MaxEnergy,
                BestScore: user.BestScore,
                TotalServed: user.TotalServed,
                Upgrades: await database.GetPlayerUpgradeLevelsAsync(userId.Value, cancellationToken),
                CreatedAt: user.CreatedAtUtc.ToString("yyyy-MM-ddTHH:mm:ss.fffZ"),
                JoinedDays: joinedDays,
                RunsPlayed: user.RunsPlayed,
                AvatarUrl: user.AvatarUrl ?? "/assets/images/avatars/default.png");

            logger.LogInformation(GameEvent, "Init profile fetched successfully for player {PlayerId}", userId);

            return Ok(response);
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "An error occurred while fetching player profile.");
            return StatusCode(StatusCodes.Status500InternalServerError, new ProblemDetails
            {
                Type = "https://tools.ietf.org/html/rfc7807",
                Title = "Backend Error",
                Status = StatusCodes.Status500InternalServerError,
                Detail = "An unexpected error occurred while loading profile.",
                Instance = HttpContext.Request.Path
            });
        }
    }

    

    // Helper Methods สำหรับ RFC 7807 Errors
    private static readonly EventId ChaosTriggeredEvent = new(1002, "ChaosTriggered");
    private static readonly EventId ShopEvent = new(1003, "ShopEvent");

    private Guid? GetCurrentUserId()
    {
        var subject = User.FindFirstValue(ClaimTypes.NameIdentifier) ?? User.FindFirstValue("sub");
        return Guid.TryParse(subject, out var userId) ? userId : null;
    }

    /// <summary>
    /// คำนวณและอัปเดต Energy ตามเวลาที่ผ่านไป (Recovery ทุก 1 ชั่วโมง = +1 Energy จนถึง Max)
    /// </summary>
    private async Task RecoverEnergyAsync(ApplicationUser user, CancellationToken cancellationToken)
    {
        var now = DateTimeOffset.UtcNow;
        
        // หากยังไม่เคยมีการ recovery ให้ตั้งค่าเป็นตอนนี้
        if (user.LastEnergyRecoveryAt == null)
        {
            user.LastEnergyRecoveryAt = now;
            return;
        }

        var elapsed = now - user.LastEnergyRecoveryAt.Value;
        var hoursElapsed = (int)elapsed.TotalHours;
        
        if (hoursElapsed >= 1 && user.Energy < user.MaxEnergy)
        {
            var energyToRecover = Math.Min(hoursElapsed, user.MaxEnergy - user.Energy);
            user.Energy += energyToRecover;
            user.LastEnergyRecoveryAt = user.LastEnergyRecoveryAt.Value.AddHours(hoursElapsed);
            user.UpdatedDate = now;
            
            logger.LogInformation("Energy recovered for user {UserId}: +{Recovered} (now {Energy}/{MaxEnergy})", 
                user.Id, energyToRecover, user.Energy, user.MaxEnergy);
        }
    }

    private UnauthorizedObjectResult UnauthorizedProblem() => Unauthorized(new ProblemDetails
    {
        Type = "https://tools.ietf.org/html/rfc7807",
        Title = "Unauthorized",
        Status = StatusCodes.Status401Unauthorized,
        Detail = "Token is expired or invalid."
    });

    private ObjectResult ForbiddenProblem() => StatusCode(StatusCodes.Status403Forbidden, new ProblemDetails
    {
        Type = "https://tools.ietf.org/html/rfc7807",
        Title = "Forbidden",
        Status = StatusCodes.Status403Forbidden,
        Detail = "Account is suspended."
    });

     /// <summary>
    /// ดึงข้อมูลคลังของผู้เล่น (Energy, Ingredients, Cosmetics) จาก Database จริง
    /// GET /api/v1/inventory
    /// </summary>
    [HttpGet("inventory")]
    [ProducesResponseType(typeof(InventoryResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(StatusCodes.Status500InternalServerError)]
    public async Task<ActionResult<InventoryResponse>> GetInventory(CancellationToken cancellationToken)
    {
        try
        {
            var userId = GetCurrentUserId();
            if (userId == null) return UnauthorizedProblem();

            var user = await database.Users
                .SingleOrDefaultAsync(u => u.Id == userId.Value, cancellationToken);

            if (user is null) return UnauthorizedProblem();
            if (user.IsSuspended) return ForbiddenProblem();

            // 🔋 Energy Recovery: คำนวณและเพิ่ม Energy ตามเวลาที่ผ่านไป
            await RecoverEnergyAsync(user, cancellationToken);
            await database.SaveChangesAsync(cancellationToken);

            // 1. ดึง Master Ingredients
            var masterIngredients = await database.Ingredients
                .AsNoTracking()
                .Where(i => i.Status == "ACTIVE")
                .OrderBy(i => i.SortOrder)
                .ToListAsync(cancellationToken);

            // 2. ดึงข้อมูล PlayerIngredients พร้อม navigation
            var playerIngredients = await database.PlayerIngredients
                .Include(pi => pi.Ingredient)
                .Where(i => i.PlayerPK == userId.Value)
                .ToListAsync(cancellationToken);

            // หากยังไม่มีข้อมูลเริ่มต้น ให้สร้างชุดเริ่มต้นให้ (จาก master data)
            if (playerIngredients.Count == 0)
            {
                var defaultIngredients = masterIngredients.Select(m => new PlayerIngredient
                {
                    PK = Guid.NewGuid(),
                    PlayerPK = userId.Value,
                    IngredientPK = m.PK,
                    ItemKey = m.ItemKey,
                    Quantity = m.BaseMaxQuantity > 0 ? 5 : 0,
                    Status = "ACTIVE",
                    CreatedDate = DateTimeOffset.UtcNow,
                    UpdatedDate = DateTimeOffset.UtcNow
                }).ToList();
                
                database.PlayerIngredients.AddRange(defaultIngredients);
                await database.SaveChangesAsync(cancellationToken);
                playerIngredients = defaultIngredients;
            }

            // 3. ดึงข้อมูลคอสเมติกส์ (Cosmetics) จาก Database ของผู้เล่น
            var playerCosmetics = await database.PlayerCosmetics
                .Where(c => c.PlayerPK == userId.Value)
                .ToListAsync(cancellationToken);

            if (playerCosmetics.Count == 0)
            {
                var defaultCosmetics = new List<PlayerCosmetic>
                {
                    new() { PK = Guid.NewGuid(), PlayerPK = userId.Value, CosmeticKey = "cart-classic", DisplayName = "รถเข็นคู่ใจ", Unlocked = true, Status = "ACTIVE" },
                    new() { PK = Guid.NewGuid(), PlayerPK = userId.Value, CosmeticKey = "neon-sign", DisplayName = "ป้ายนีออน", Unlocked = false, Status = "INACTIVE" }
                };
                database.PlayerCosmetics.AddRange(defaultCosmetics);
                await database.SaveChangesAsync(cancellationToken);
                playerCosmetics = defaultCosmetics;
            }

            var playerIngredientDict = playerIngredients
                .Where(pi => pi.Ingredient != null)
                .ToDictionary(pi => pi.Ingredient!.ItemKey, pi => pi.Quantity);

            var ingredientsWithMeta = masterIngredients.Select(m => new IngredientDetail(
                ItemKey: m.ItemKey,
                DisplayName: m.DisplayName,
                Description: m.Description,
                ImageUrl: m.ImageUrl,
                Category: m.Category,
                PricePerUnit: m.PricePerUnit,
                MaxQuantity: m.BaseMaxQuantity + (user.Level - 1) * m.MaxQuantityPerLevel,
                CurrentQuantity: playerIngredientDict.GetValueOrDefault(m.ItemKey, 0),
                SortOrder: m.SortOrder
            )).ToList();

            var cosmeticsList = playerCosmetics.Select(c => new CosmeticItem(
                c.CosmeticKey, 
                c.DisplayName, 
                c.Unlocked, 
                c.ImageUrl ?? "/assets/images/cosmetics/default.png")).ToList();

            var response = new InventoryResponse(
                Energy: user.Energy,
                MaxEnergy: user.MaxEnergy,
                Diamonds: user.Diamonds,
                Ingredients: ingredientsWithMeta,
                Cosmetics: cosmeticsList);

            logger.LogInformation(InventoryFetchedEvent, "Inventory fetched successfully from DB for player {PlayerId}", userId);

            return Ok(response);
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "An error occurred while fetching player inventory.");
            return StatusCode(StatusCodes.Status500InternalServerError, new ProblemDetails
            {
                Type = "https://tools.ietf.org/html/rfc7807",
                Title = "Backend Error",
                Status = StatusCodes.Status500InternalServerError,
                Detail = "An unexpected error occurred while loading inventory.",
                Instance = HttpContext.Request.Path
            });
        }
    }

    // ==========================================
    // GET /api/v1/ingredients/master (Master Ingredient List - ราคา, รายละเอียดทั้งหมด)
    // ==========================================
    [HttpGet("ingredients/master")]
    [ProducesResponseType(typeof(MasterIngredientsResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    public async Task<ActionResult<MasterIngredientsResponse>> GetMasterIngredients(CancellationToken cancellationToken)
    {
        try
        {
            var userId = GetCurrentUserId();
            if (userId == null) return UnauthorizedProblem();

            var user = await database.Users.AsNoTracking().SingleOrDefaultAsync(u => u.Id == userId.Value, cancellationToken);
            if (user is null) return UnauthorizedProblem();
            if (user.IsSuspended) return ForbiddenProblem();

            var masterIngredients = await database.Ingredients
                .AsNoTracking()
                .Where(i => i.Status == "ACTIVE")
                .OrderBy(i => i.SortOrder)
                .ToListAsync(cancellationToken);

            var items = masterIngredients.Select(m => new MasterIngredientItem(
                ItemKey: m.ItemKey,
                DisplayName: m.DisplayName,
                Description: m.Description,
                ImageUrl: m.ImageUrl,
                Category: m.Category,
                PricePerUnit: m.PricePerUnit,
                BaseMaxQuantity: m.BaseMaxQuantity,
                MaxQuantityPerLevel: m.MaxQuantityPerLevel,
                SortOrder: m.SortOrder
            )).ToList();

            return Ok(new MasterIngredientsResponse(items));
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Error fetching master ingredients.");
            return StatusCode(StatusCodes.Status500InternalServerError, new ProblemDetails
            {
                Type = "https://tools.ietf.org/html/rfc7807",
                Title = "Backend Error",
                Status = StatusCodes.Status500InternalServerError,
                Detail = "An unexpected error occurred while loading master ingredients."
            });
        }
    }

    // ==========================================
    // PATCH /api/v1/ingredients (ปรับปรุงจำนวน ingredient โดยตรง - Admin/Internal)
    // ==========================================
    [HttpPatch("ingredients")]
    [ProducesResponseType(typeof(InventoryResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    public async Task<ActionResult<InventoryResponse>> UpdateIngredients(
        [FromBody] UpdateIngredientsRequest request,
        CancellationToken cancellationToken)
    {
        try
        {
            var userId = GetCurrentUserId();
            if (userId == null) return UnauthorizedProblem();

            var user = await database.Users.SingleOrDefaultAsync(u => u.Id == userId.Value, cancellationToken);
            if (user is null) return UnauthorizedProblem();
            if (user.IsSuspended) return ForbiddenProblem();

            if (request.Ingredients == null || request.Ingredients.Count == 0)
            {
                return ValidationProblem(new ValidationProblemDetails
                {
                    Type = "https://tools.ietf.org/html/rfc7807",
                    Title = "Bad Request",
                    Status = StatusCodes.Status400BadRequest,
                    Detail = "ต้องระบุ ingredient อย่างน้อย 1 รายการ"
                });
            }

            // Load master ingredients for validation
            var masterIngredients = await database.Ingredients
                .AsNoTracking()
                .Where(i => i.Status == "ACTIVE")
                .ToListAsync(cancellationToken);

            var masterIngredientDict = masterIngredients.ToDictionary(i => i.ItemKey, i => i, StringComparer.OrdinalIgnoreCase);

            var playerIngredients = await database.PlayerIngredients
                .Where(i => i.PlayerPK == userId.Value)
                .ToListAsync(cancellationToken);

            var playerIngredientDict = playerIngredients.ToDictionary(i => i.IngredientPK, i => i);

            foreach (var (itemKey, quantity) in request.Ingredients)
            {
                if (!masterIngredientDict.TryGetValue(itemKey, out var master))
                {
                    return ValidationProblem(new ValidationProblemDetails
                    {
                        Type = "https://tools.ietf.org/html/rfc7807",
                        Title = "Bad Request",
                        Status = StatusCodes.Status400BadRequest,
                        Detail = $"Ingredient '{itemKey}' ไม่มีในระบบ"
                    });
                }

                if (quantity < 0)
                {
                    return ValidationProblem(new ValidationProblemDetails
                    {
                        Type = "https://tools.ietf.org/html/rfc7807",
                        Title = "Bad Request",
                        Status = StatusCodes.Status400BadRequest,
                        Detail = $"จำนวน {master.DisplayName} ต้องไม่ติดลบ"
                    });
                }

                var maxQty = master.BaseMaxQuantity + (user.Level - 1) * master.MaxQuantityPerLevel;
                if (quantity > maxQty)
                {
                    return ValidationProblem(new ValidationProblemDetails
                    {
                        Type = "https://tools.ietf.org/html/rfc7807",
                        Title = "Bad Request",
                        Status = StatusCodes.Status400BadRequest,
                        Detail = $"{master.DisplayName} เกินจำนวนสูงสุด {maxQty} สำหรับ Level {user.Level}"
                    });
                }

                if (playerIngredientDict.TryGetValue(master.PK, out var existing))
                {
                    existing.Quantity = quantity;
                    existing.UpdatedDate = DateTimeOffset.UtcNow;
                }
                else
                {
                    var newIngredient = new PlayerIngredient
                    {
                        PK = Guid.NewGuid(),
                        PlayerPK = userId.Value,
                        IngredientPK = master.PK,
                        ItemKey = master.ItemKey,
                        Quantity = quantity,
                        Status = "ACTIVE",
                        CreatedDate = DateTimeOffset.UtcNow,
                        UpdatedDate = DateTimeOffset.UtcNow
                    };
                    database.PlayerIngredients.Add(newIngredient);
                    playerIngredientDict[master.PK] = newIngredient;
                }
            }

            await database.SaveChangesAsync(cancellationToken);

            // Reload master ingredients for response
            var reloadedMasterIngredients = await database.Ingredients
                .AsNoTracking()
                .Where(i => i.Status == "ACTIVE")
                .OrderBy(i => i.SortOrder)
                .ToListAsync(cancellationToken);

            // Reload player ingredients with navigation
            var reloadedPlayerIngredients = await database.PlayerIngredients
                .Include(pi => pi.Ingredient)
                .Where(i => i.PlayerPK == userId.Value)
                .ToListAsync(cancellationToken);

            var reloadedPlayerIngredientDict = reloadedPlayerIngredients
                .Where(pi => pi.Ingredient != null)
                .ToDictionary(pi => pi.Ingredient!.ItemKey, pi => pi.Quantity);

            var ingredientsWithMeta = reloadedMasterIngredients.Select(m => new IngredientDetail(
                ItemKey: m.ItemKey,
                DisplayName: m.DisplayName,
                Description: m.Description,
                ImageUrl: m.ImageUrl,
                Category: m.Category,
                PricePerUnit: m.PricePerUnit,
                MaxQuantity: m.BaseMaxQuantity + (user.Level - 1) * m.MaxQuantityPerLevel,
                CurrentQuantity: reloadedPlayerIngredientDict.GetValueOrDefault(m.ItemKey, 0),
                SortOrder: m.SortOrder
            )).ToList();

            var response = new InventoryResponse(
                Energy: user.Energy,
                MaxEnergy: user.MaxEnergy,
                Diamonds: user.Diamonds,
                Ingredients: ingredientsWithMeta,
                Cosmetics: (await database.PlayerCosmetics
                    .Where(c => c.PlayerPK == userId.Value)
                    .ToListAsync(cancellationToken))
                    .Select(c => new CosmeticItem(c.CosmeticKey, c.DisplayName, c.Unlocked, c.ImageUrl ?? "/assets/images/cosmetics/default.png"))
                    .ToList());

            return Ok(response);
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Error updating ingredients for player {PlayerId}", GetCurrentUserId());
            return StatusCode(StatusCodes.Status500InternalServerError, new ProblemDetails
            {
                Type = "https://tools.ietf.org/html/rfc7807",
                Title = "Backend Error",
                Status = StatusCodes.Status500InternalServerError,
                Detail = "An unexpected error occurred while updating ingredients."
            });
        }
    }

    // ==========================================
    // POST /api/v1/ingredients/buy (ซื้อ ingredient ด้วย coins)
    // ==========================================
    [HttpPost("ingredients/buy")]
    [ProducesResponseType(typeof(BuyIngredientsResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public async Task<ActionResult<BuyIngredientsResponse>> BuyIngredients(
        [FromBody] BuyIngredientsRequest request,
        CancellationToken cancellationToken)
    {
        try
        {
            var userId = GetCurrentUserId();
            if (userId == null) return UnauthorizedProblem();

            var user = await database.Users.SingleOrDefaultAsync(u => u.Id == userId.Value, cancellationToken);
            if (user is null) return UnauthorizedProblem();
            if (user.IsSuspended) return ForbiddenProblem();

            if (request.Items == null || request.Items.Count == 0)
            {
                return ValidationProblem(new ValidationProblemDetails
                {
                    Type = "https://tools.ietf.org/html/rfc7807",
                    Title = "Bad Request",
                    Status = StatusCodes.Status400BadRequest,
                    Detail = "ต้องระบุรายการซื้ออย่างน้อย 1 รายการ"
                });
            }

            // Load master ingredients
            var masterIngredients = await database.Ingredients
                .AsNoTracking()
                .Where(i => i.Status == "ACTIVE")
                .ToListAsync(cancellationToken);

            var masterIngredientDict = masterIngredients.ToDictionary(i => i.ItemKey, i => i, StringComparer.OrdinalIgnoreCase);

            var playerIngredients = await database.PlayerIngredients
                .Where(i => i.PlayerPK == userId.Value)
                .ToListAsync(cancellationToken);

            var playerIngredientDict = playerIngredients.ToDictionary(i => i.IngredientPK, i => i);

            int totalCost = 0;
            var purchaseDetails = new List<BuyIngredientItem>();

            // Validate and calculate total cost
            foreach (var item in request.Items)
            {
                if (!masterIngredientDict.TryGetValue(item.ItemKey, out var master))
                {
                    return ValidationProblem(new ValidationProblemDetails
                    {
                        Type = "https://tools.ietf.org/html/rfc7807",
                        Title = "Bad Request",
                        Status = StatusCodes.Status400BadRequest,
                        Detail = $"Ingredient '{item.ItemKey}' ไม่มีในระบบ"
                    });
                }

                if (item.Quantity <= 0)
                {
                    return ValidationProblem(new ValidationProblemDetails
                    {
                        Type = "https://tools.ietf.org/html/rfc7807",
                        Title = "Bad Request",
                        Status = StatusCodes.Status400BadRequest,
                        Detail = $"จำนวน {item.ItemKey} ต้องมากกว่า 0"
                    });
                }

                var currentQty = playerIngredientDict.GetValueOrDefault(master.PK)?.Quantity ?? 0;
                var maxQty = master.BaseMaxQuantity + (user.Level - 1) * master.MaxQuantityPerLevel;
                var newQty = currentQty + item.Quantity;

                if (newQty > maxQty)
                {
                    return Conflict(new ProblemDetails
                    {
                        Type = "https://tools.ietf.org/html/rfc7807",
                        Title = "Exceeds Maximum",
                        Status = StatusCodes.Status409Conflict,
                        Detail = $"{master.DisplayName} เกินจำนวนสูงสุด (ปัจจุบัน {currentQty}, ซื้อ {item.Quantity}, สูงสุด {maxQty} สำหรับ Level {user.Level})"
                    });
                }

                var itemCost = master.PricePerUnit * item.Quantity;
                totalCost += itemCost;

                purchaseDetails.Add(new BuyIngredientItem(
                    ItemKey: master.ItemKey,
                    Quantity: item.Quantity,
                    PricePerUnit: master.PricePerUnit,
                    TotalPrice: itemCost,
                    PreviousQuantity: currentQty,
                    NewQuantity: newQty));
            }

            // Check if player has enough coins
            if (user.Coins < totalCost)
            {
                return Conflict(new ProblemDetails
                {
                    Type = "https://tools.ietf.org/html/rfc7807",
                    Title = "Insufficient Coins",
                    Status = StatusCodes.Status409Conflict,
                    Detail = $"เหรียญไม่พอ (ต้องการ {totalCost} มี {user.Coins})"
                });
            }

            // Deduct coins and add ingredients
            var oldCoins = user.Coins;
            user.Coins -= totalCost;
            await SyncWalletBalanceAsync(user.Id, oldCoins, user.Coins, cancellationToken);

            foreach (var detail in purchaseDetails)
            {
                var master = masterIngredientDict[detail.ItemKey];
                if (playerIngredientDict.TryGetValue(master.PK, out var existing))
                {
                    existing.Quantity = detail.NewQuantity;
                    existing.UpdatedDate = DateTimeOffset.UtcNow;
                }
                else
                {
                    var newIngredient = new PlayerIngredient
                    {
                        PK = Guid.NewGuid(),
                        PlayerPK = userId.Value,
                        IngredientPK = master.PK,
                        ItemKey = master.ItemKey,
                        Quantity = detail.NewQuantity,
                        Status = "ACTIVE",
                        CreatedDate = DateTimeOffset.UtcNow,
                        UpdatedDate = DateTimeOffset.UtcNow
                    };
                    database.PlayerIngredients.Add(newIngredient);
                }
            }

            await database.SaveChangesAsync(cancellationToken);

            var response = new BuyIngredientsResponse(
                TotalCost: totalCost,
                RemainingCoins: user.Coins,
                Items: purchaseDetails);

            logger.LogInformation(GameEvent, "Player {PlayerId} bought ingredients for {Cost} coins: {Details}", 
                userId, totalCost, string.Join(", ", purchaseDetails.Select(d => $"{d.ItemKey}x{d.Quantity}")));

            return Ok(response);
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Error buying ingredients for player {PlayerId}", GetCurrentUserId());
            return StatusCode(StatusCodes.Status500InternalServerError, new ProblemDetails
            {
                Type = "https://tools.ietf.org/html/rfc7807",
                Title = "Backend Error",
                Status = StatusCodes.Status500InternalServerError,
                Detail = "An unexpected error occurred while buying ingredients."
            });
        }
    }

    // ==========================================
    // GET /api/v1/modifiers (ความป่วน/การ์ดซาบอตาจที่ใช้ได้)
    // ==========================================
    [HttpGet("modifiers")]
    [ProducesResponseType(typeof(ModifiersResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    public async Task<ActionResult<ModifiersResponse>> GetModifiers(CancellationToken cancellationToken)
    {
        try
        {
            var userId = GetCurrentUserId();
            if (userId == null) return UnauthorizedProblem();

            var user = await database.Users.AsNoTracking().SingleOrDefaultAsync(u => u.Id == userId, cancellationToken);
            if (user is null) return UnauthorizedProblem();
            if (user.IsSuspended) return ForbiddenProblem();

            // ดึง SabotageCards ที่ PUBLISHED และ RulesetKey = DEFAULT
            var cards = await database.SabotageCards
                .AsNoTracking()
                .Where(c => c.Status == "PUBLISHED" && c.RulesetKey == "DEFAULT")
                .OrderBy(c => c.Tier)
                .ThenBy(c => c.CardKey)
                .ToListAsync(cancellationToken);

            var modifiers = cards.Select(c => new ModifierItem(
                Id: c.CardKey,
                Name: c.DisplayName,
                Kind: c.Kind,
                Tier: c.Tier ?? 1,
                EnergyCostPct: c.EnergyCostPct,
                EffectDurationSeconds: c.EffectDurationSeconds,
                CounterActionCode: c.CounterActionCode ?? string.Empty,
                EffectConfig: c.EffectConfig,
                ImageUrl: c.ImageUrl ?? GetDefaultModifierImage(c.Kind))).ToList();

            return Ok(new ModifiersResponse(modifiers));
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Error fetching modifiers.");
            return StatusCode(500, new ProblemDetails { Title = "Backend Error", Detail = "Failed to load modifiers." });
        }
    }

    private static string GetDefaultModifierImage(string kind)
    {
        return kind switch
        {
            "distraction" => "/assets/images/modifiers/fly_swarm.png",
            "environment" => "/assets/images/modifiers/environment.png",
            "resource" => "/assets/images/modifiers/resource.png",
            "customer" => "/assets/images/modifiers/customer.png",
            "penalty" => "/assets/images/modifiers/penalty.png",
            "direct" => "/assets/images/modifiers/direct.png",
            "equipment" => "/assets/images/modifiers/equipment.png",
            "logistics" => "/assets/images/modifiers/logistics.png",
            _ => "/assets/images/modifiers/default.png"
        };
    }

    // ==========================================
    // GET /api/v1/stages (พื้นที่ขาย/เวทีทั้งหมด)
    // ==========================================
    [HttpGet("stages")]
    [ProducesResponseType(typeof(StagesResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    public async Task<ActionResult<StagesResponse>> GetStages(CancellationToken cancellationToken)
    {
        try
        {
            var userId = GetCurrentUserId();
            if (userId == null) return UnauthorizedProblem();

            var user = await database.Users.AsNoTracking().SingleOrDefaultAsync(u => u.Id == userId, cancellationToken);
            if (user is null) return UnauthorizedProblem();
            if (user.IsSuspended) return ForbiddenProblem();

            // ดึง Stages ที่ PUBLISHED พร้อม StageConfigs
            var stages = await database.Stages
                .AsNoTracking()
                .Where(s => s.Status == "PUBLISHED")
                .OrderBy(s => s.SortOrder)
                .ToListAsync(cancellationToken);

            // ดึง PlayerStageProgress ของผู้เล่น
            var progresses = await database.PlayerStageProgress
                .AsNoTracking()
                .Where(p => p.UserPK == userId.Value)
                .ToListAsync(cancellationToken);

            var progressDict = progresses.ToDictionary(p => p.StagePK, p => p);

            // คำนวณ TotalStars รวมของผู้เล่น (ผลรวม TotalStars สะสมทุกด่าน - cumulative stars สำหรับปลดล็อกด่าน)
            var totalPlayerStars = progresses.Sum(p => p.TotalStars);

            var stageItems = new List<StageItem>();
            foreach (var stage in stages)
            {
                var configs = await database.StageConfigs
                    .AsNoTracking()
                    .Where(sc => sc.StagePK == stage.PK && sc.Status == "PUBLISHED")
                    .OrderBy(sc => sc.ConfigVersion)
                    .ToListAsync(cancellationToken);

                var configItems = configs.Select(c => new StageConfigItem(
                    ConfigVersion: c.ConfigVersion,
                    RulesetKey: c.RulesetKey,
                    DurationSeconds: c.DurationSeconds,
                    TargetSalesAmount: c.TargetSalesAmount ?? 0,
                    MaxTableCapacity: c.MaxTableCapacity,
                    DeliveryQueueLimit: c.DeliveryQueueLimit,
                    RawMaterialCostRate: c.RawMaterialCostRate ?? 0,
                    ChaosConfig: c.ChaosConfig)).ToList();

                // หา progress ของด่านนี้
                progressDict.TryGetValue(stage.PK, out var progress);

                // คำนวณสถานะ: ถ้าไม่มี progress และดาวไม่พอ = LOCKED, ถ้ามี progress = ใช้ Status จาก DB
                var status = progress?.Status ?? (totalPlayerStars >= stage.RequiredUnlockStars ? "UNLOCKED" : "LOCKED");
                var isUnlocked = status != "LOCKED";

                stageItems.Add(new StageItem(
                    Id: stage.StageKey,
                    Name: stage.DisplayName,
                    SortOrder: stage.SortOrder,
                    RequiredUnlockStars: stage.RequiredUnlockStars,
                    Configs: configItems,
                    Status: status,
                    IsUnlocked: isUnlocked,
                    BestStars: progress?.BestStars ?? 0,
                    TotalStars: progress?.TotalStars ?? 0,
                    BestNetProfit: progress?.BestNetProfit ?? 0,
                    PlayerTotalStars: totalPlayerStars,
                    BackgroundUrl: stage.BackgroundUrl));
            }

            return Ok(new StagesResponse(stageItems));
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Error fetching stages.");
            return StatusCode(500, new ProblemDetails { Title = "Backend Error", Detail = "Failed to load stages." });
        }
    }

    // สูตรประจำเมนู (MenuRecipes) — กรองตามด่านผ่านตาราง StageMenuRecipes
    // ถ้าด่านนั้นยังไม่มีการผูกเมนูใด ๆ จะ fallback คืนทุกเมนู (พฤติกรรมเดิม)
    private async Task<List<MenuRecipeItem>> LoadMenuRecipesAsync(Guid stagePK, CancellationToken cancellationToken)
    {
        try
        {
            // ดึงเมนูที่ผูกกับด่านนี้ (ใช้งานได้และสถานะ ACTIVE)
            var stageMenuLinks = await database.StageMenuRecipes
                .AsNoTracking()
                .Where(sm => sm.StagePK == stagePK && sm.Status == "ACTIVE" && sm.IsActive)
                .Select(sm => sm.MenuRecipePK)
                .ToListAsync(cancellationToken);

            IQueryable<MenuRecipe> recipeQuery = database.MenuRecipes
                .AsNoTracking()
                .Where(r => r.Status == "ACTIVE" && r.IsActive);

            // ถ้าด่านนี้มีการระบุเมนูไว้ ให้กรองเฉพาะเมนูที่ผูกไว้เท่านั้น
            if (stageMenuLinks.Count > 0)
            {
                recipeQuery = recipeQuery.Where(r => stageMenuLinks.Contains(r.PK));
            }

            var recipes = await recipeQuery
                .OrderBy(r => r.SortOrder)
                .ToListAsync(cancellationToken);

            if (recipes.Count == 0) return new List<MenuRecipeItem>();

            var recipeIds = recipes.Select(r => r.PK).ToList();
            var lines = await database.MenuRecipeIngredients
                .AsNoTracking()
                .Where(l => l.Status == "ACTIVE" && l.Quantity > 0 && recipeIds.Contains(l.MenuRecipePK))
                .ToListAsync(cancellationToken);

            var linesByRecipe = lines.GroupBy(l => l.MenuRecipePK)
                .ToDictionary(g => g.Key, g => g.ToList());

            return recipes.Select(r => new MenuRecipeItem(
                MenuKey: r.MenuKey,
                Dish: r.DisplayName,
                Ingredients: linesByRecipe.TryGetValue(r.PK, out var recipeLines)
                    ? recipeLines.Select(l => new MenuRecipeIngredientItem(l.ItemKey, l.Quantity)).ToList()
                    : new List<MenuRecipeIngredientItem>())).ToList();
        }
        catch (Exception ex)
        {
            logger.LogWarning(ex, "Failed to load menu recipes for stage {StagePK} — returning empty recipes.", stagePK);
            return new List<MenuRecipeItem>();
        }
    }

    // ==========================================
    // GET /api/v1/stages/{stageId}/config (ดึงคอนฟิกด่าน)
    // ==========================================
    [HttpGet("stages/{stageId}/config")]
    [ProducesResponseType(typeof(StageConfigDetailResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<StageConfigDetailResponse>> GetStageConfig(
        string stageId,
        [FromQuery] int? configVersion,
        CancellationToken cancellationToken)
    {
        try
        {
            var userId = GetCurrentUserId();
            if (userId == null) return UnauthorizedProblem();

            var user = await database.Users.AsNoTracking().SingleOrDefaultAsync(u => u.Id == userId, cancellationToken);
            if (user is null) return UnauthorizedProblem();
            if (user.IsSuspended) return ForbiddenProblem();

            // หา Stage จาก StageKey
            var stage = await database.Stages
                .AsNoTracking()
                .SingleOrDefaultAsync(s => s.StageKey == stageId && s.Status == "PUBLISHED", cancellationToken);

            if (stage is null)
            {
                return NotFound(new ProblemDetails
                {
                    Type = "https://tools.ietf.org/html/rfc7807",
                    Title = "Stage Not Found",
                    Status = StatusCodes.Status404NotFound,
                    Detail = $"ไม่พบด่าน '{stageId}' หรือด่านยังไม่เปิดให้บริการ."
                });
            }

            // หา StageConfig - ถ้าไม่ระบุ version ใช้ DefaultConfigVersion หรือ version ล่าสุดที่ PUBLISHED
            StageConfig? config;
            if (configVersion.HasValue)
            {
                config = await database.StageConfigs
                    .AsNoTracking()
                    .SingleOrDefaultAsync(sc => sc.StagePK == stage.PK 
                        && sc.ConfigVersion == configVersion.Value 
                        && sc.Status == "PUBLISHED", cancellationToken);
            }
            else
            {
                // ลอง DefaultConfigVersion ก่อน
                config = await database.StageConfigs
                    .AsNoTracking()
                    .SingleOrDefaultAsync(sc => sc.StagePK == stage.PK 
                        && sc.ConfigVersion == stage.DefaultConfigVersion 
                        && sc.Status == "PUBLISHED", cancellationToken);
                
                // ถ้าไม่มี ใช้ version ล่าสุดที่ PUBLISHED
                config ??= await database.StageConfigs
                    .AsNoTracking()
                    .Where(sc => sc.StagePK == stage.PK && sc.Status == "PUBLISHED")
                    .OrderByDescending(sc => sc.ConfigVersion)
                    .FirstOrDefaultAsync(cancellationToken);
            }

            if (config is null)
            {
                return NotFound(new ProblemDetails
                {
                    Type = "https://tools.ietf.org/html/rfc7807",
                    Title = "Stage Config Not Found",
                    Status = StatusCodes.Status404NotFound,
                    Detail = configVersion.HasValue 
                        ? $"ไม่พบคอนฟิกด่าน '{stageId}' เวอร์ชัน {configVersion.Value}."
                        : $"ด่าน '{stageId}' ไม่มีคอนฟิกที่เผยแพร่."
                });
            }

            // Parse ChaosConfig เพื่อดึง chaosPool
            var activeChaosMechanics = new List<string>();
            if (!string.IsNullOrWhiteSpace(config.ChaosConfig))
            {
                try
                {
                    using var doc = JsonDocument.Parse(config.ChaosConfig);
                    if (doc.RootElement.TryGetProperty("chaosPool", out var chaosPool) 
                        && chaosPool.ValueKind == JsonValueKind.Array)
                    {
                        foreach (var item in chaosPool.EnumerateArray())
                        {
                            activeChaosMechanics.Add(item.GetString() ?? string.Empty);
                        }
                    }
                }
                catch (JsonException)
                {
                    // ChaosConfig ไม่ใช่ JSON ที่ถูกต้อง - ข้ามไป (ใช้ list ว่าง)
                }
            }

            // ดึง PlayerStageProgress
            var progress = await database.PlayerStageProgress
                .AsNoTracking()
                .SingleOrDefaultAsync(p => p.UserPK == userId.Value && p.StagePK == stage.PK, cancellationToken);

            // คำนวณ TotalStars รวมของผู้เล่น (ผลรวม TotalStars สะสมทุกด่าน)
            var totalPlayerStars = await database.PlayerStageProgress
                .AsNoTracking()
                .Where(p => p.UserPK == userId.Value)
                .SumAsync(p => p.TotalStars, cancellationToken);

            var isUnlocked = progress != null ? progress.Status != "LOCKED" : totalPlayerStars >= stage.RequiredUnlockStars;

            var menuRecipes = await LoadMenuRecipesAsync(stage.PK, cancellationToken);

            var response = new StageConfigDetailResponse(
                StageId: stage.StageKey,
                StageName: stage.DisplayName,
                ConfigVersion: config.ConfigVersion,
                RequiredUnlockStars: stage.RequiredUnlockStars,
                TargetSalesAmount: config.TargetSalesAmount ?? 0,
                DurationSeconds: config.DurationSeconds,
                MaxTableCapacity: config.MaxTableCapacity,
                DeliveryQueueLimit: config.DeliveryQueueLimit,
                RawMaterialCostRate: config.RawMaterialCostRate ?? 0,
                RulesetKey: config.RulesetKey,
                ActiveChaosMechanics: activeChaosMechanics,
                ChaosConfig: config.ChaosConfig,
                GameType: config.GameType,
                PlayerStatus: progress?.Status ?? (isUnlocked ? "UNLOCKED" : "LOCKED"),
                IsUnlocked: isUnlocked,
                BestStars: progress?.BestStars ?? 0,
                TotalStarsEarned: progress?.TotalStars ?? 0,
                BestNetProfit: progress?.BestNetProfit ?? 0,
                PlayerTotalStars: totalPlayerStars,
                MenuRecipes: menuRecipes,
                BackgroundUrl: stage.BackgroundUrl);

            return Ok(response);
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Error fetching stage config for stage {StageId}.", stageId);
            return StatusCode(500, new ProblemDetails { Title = "Backend Error", Detail = "Failed to load stage config." });
        }
    }

    // ดึงเลเวล attribute ของผู้เล่น (lazy-init เลเวล 1 ให้ตัวที่ยังไม่มี) คืน dict AttributePK -> Level
    private async Task<Dictionary<Guid, int>> LoadPlayerAttributeLevelsAsync(Guid userId, List<AttributeDefinition> masters, CancellationToken cancellationToken)
    {
        var rows = await database.PlayerAttributes
            .Where(p => p.PlayerPK == userId)
            .ToListAsync(cancellationToken);

        var owned = rows.Select(p => p.AttributePK).ToHashSet();
        var missing = masters.Where(m => !owned.Contains(m.PK)).ToList();
        if (missing.Count > 0)
        {
            var created = missing.Select(m => new PlayerAttribute
            {
                PK = Guid.NewGuid(),
                Code = $"PAT_{Guid.NewGuid():N}".Substring(0, 16),
                PlayerPK = userId,
                AttributePK = m.PK,
                AttributeKey = m.AttributeKey,
                Level = 1,
                Status = "ACTIVE",
                CreatedDate = DateTimeOffset.UtcNow,
                UpdatedDate = DateTimeOffset.UtcNow
            }).ToList();

            database.PlayerAttributes.AddRange(created);
            await database.SaveChangesAsync(cancellationToken);
            rows.AddRange(created);
        }

        return rows.ToDictionary(p => p.AttributePK, p => p.Level);
    }

    // คำนวณ Effective Attributes: ค่าถาวรจากเลเวล บวก mods ของการ์ดที่ยัง Active ในรันนี้ (ถ้าระบุ session)
    private async Task<List<EffectiveAttributeItem>> ComputeEffectiveAttributesAsync(Guid userId, Guid? sessionPk, CancellationToken cancellationToken)
    {
        var masters = await database.Attributes
            .AsNoTracking()
            .Where(a => a.Status == "ACTIVE")
            .OrderBy(a => a.SortOrder)
            .ToListAsync(cancellationToken);

        if (masters.Count == 0) return new List<EffectiveAttributeItem>();

        var levels = await LoadPlayerAttributeLevelsAsync(userId, masters, cancellationToken);
        var masterByKey = masters.ToDictionary(m => m.AttributeKey, m => m, StringComparer.OrdinalIgnoreCase);

        var percentMods = new Dictionary<Guid, decimal>();
        var flatMods = new Dictionary<Guid, decimal>();

        if (sessionPk.HasValue)
        {
            var now = DateTimeOffset.UtcNow;
            var instances = await database.RunCardInstances
                .AsNoTracking()
                .Where(i => i.SessionPK == sessionPk.Value && i.Status == "ACTIVE" && (i.ExpiresAt == null || i.ExpiresAt > now))
                .ToListAsync(cancellationToken);

            foreach (var instance in instances)
            {
                // ใช้ EffectSnapshot ณ เวลาที่เล่นการ์ด (แก้ master ทีหลังไม่กระทบรันที่กำลังเล่น)
                try
                {
                    using var doc = JsonDocument.Parse(string.IsNullOrWhiteSpace(instance.EffectSnapshot) ? "[]" : instance.EffectSnapshot);
                    if (doc.RootElement.ValueKind != JsonValueKind.Array) continue;
                    foreach (var mod in doc.RootElement.EnumerateArray())
                    {
                        var key = mod.TryGetProperty("attributeKey", out var k) ? k.GetString() : null;
                        if (key == null || !masterByKey.TryGetValue(key, out var master)) continue;
                        var type = mod.TryGetProperty("modType", out var t) ? t.GetString() : null;
                        var value = mod.TryGetProperty("value", out var v) ? v.GetDecimal() : 0m;
                        if (type == "PERCENT") percentMods[master.PK] = percentMods.GetValueOrDefault(master.PK) + value;
                        else if (type == "FLAT") flatMods[master.PK] = flatMods.GetValueOrDefault(master.PK) + value;
                    }
                }
                catch (JsonException)
                {
                    // Snapshot เสียหาย - ข้าม instance นี้
                }
            }
        }

        // Effective = clamp(Permanent x (1 + sum(PercentMods)/100) + sum(FlatMods), Min, Max)
        return masters.Select(m =>
        {
            var level = levels.GetValueOrDefault(m.PK, 1);
            var permanent = m.BaseValue + (level - 1) * m.GrowthPerLevel;
            var effective = permanent * (1 + percentMods.GetValueOrDefault(m.PK) / 100m) + flatMods.GetValueOrDefault(m.PK);
            effective = Math.Clamp(effective, m.MinValue, m.MaxValue);
            return new EffectiveAttributeItem(m.AttributeKey, m.AttributeGroup, Math.Round(effective, 2));
        }).ToList();
    }

    // คำนวณเวลาตำ canonical ฝั่งเซิร์ฟเวอร์: PoundSecondsEffective = max(1, round(Base x clamp(100/pounding_speed, 0.5, 2)) - MortarReduction - LevelBonus)
    // cooking_speed ไม่ถูกนำมาเฉลี่ย (design doc: pounding_speed = ลดเวลาตำโดยตรง) — การ์ด SPEED/เต๋าของ frontend เป็น local buff แยกต่างหาก ไม่อยู่ในค่านี้
    private async Task<PoundTiming> ComputePoundTimingAsync(Guid userId, List<EffectiveAttributeItem> attributes, CancellationToken cancellationToken)
    {
        var config = await database.GameConfigs.AsNoTracking()
            .OrderByDescending(c => c.CreatedDate)
            .FirstOrDefaultAsync(cancellationToken);
        var baseSeconds = config?.PoundSecondsBase is > 0 ? config.PoundSecondsBase : 10;
        var mortarPerLevel = config?.PoundMortarReduction ?? 1;

        // เลเวลครก = ผลรวมเลเวลไอเทมหมวด MORTAR ในแคตตาล็อกจริง (mortar_level_1..5) + brass_mortar (legacy)
        // หมายเหตุ: แคตตาล็อกจริงไม่มี brass_mortar ให้ซื้อ — เดิม query หาเฉพาะคีย์นี้ทำให้ mortarLevel เป็น 0 เสมอทั้งที่ผู้เล่นซื้อครกแล้ว
        var mortarLevel = await database.PlayerUpgrades.AsNoTracking()
            .Where(pu => pu.PlayerPK == userId && pu.Upgrade != null && (pu.Upgrade.Category == "MORTAR" || pu.Upgrade.UpgradeKey == "brass_mortar"))
            .Select(pu => (int?)pu.Level)
            .SumAsync(cancellationToken) ?? 0;

        var totalServed = await database.Users.AsNoTracking()
            .Where(u => u.Id == userId)
            .Select(u => (int?)u.TotalServed)
            .FirstOrDefaultAsync(cancellationToken) ?? 0;

        var poundingSpeed = attributes.FirstOrDefault(a => a.AttributeKey == "pounding_speed")?.Value ?? 100m;
        var cookingSpeed = attributes.FirstOrDefault(a => a.AttributeKey == "cooking_speed")?.Value ?? 100m;
        var speedFactor = poundingSpeed > 0 ? Math.Clamp(100m / poundingSpeed, 0.5m, 2m) : 1m;

        var mortarReduction = mortarLevel * mortarPerLevel;
        var levelBonus = totalServed / 20;
        var effective = Math.Max(1, (int)Math.Round(baseSeconds * speedFactor) - mortarReduction - levelBonus);

        return new PoundTiming(
            PoundSecondsBase: baseSeconds,
            PoundingSpeedPercent: poundingSpeed,
            CookingSpeedPercent: cookingSpeed,
            SpeedFactor: Math.Round(speedFactor, 4),
            MortarLevel: mortarLevel,
            MortarReductionSeconds: mortarReduction,
            LevelBonusReductionSeconds: levelBonus,
            PoundSecondsEffective: effective);
    }

    private static List<string> ParseCounteredCardKeys(string? effectConfig)
    {
        var result = new List<string>();
        if (string.IsNullOrWhiteSpace(effectConfig)) return result;
        try
        {
            using var doc = JsonDocument.Parse(effectConfig);
            if (doc.RootElement.TryGetProperty("counters", out var counters) && counters.ValueKind == JsonValueKind.Array)
            {
                foreach (var item in counters.EnumerateArray())
                {
                    var key = item.GetString();
                    if (!string.IsNullOrWhiteSpace(key)) result.Add(key);
                }
            }
        }
        catch (JsonException)
        {
            // EffectConfig ไม่ใช่ JSON ที่ถูกต้อง - ไม่มี counter
        }
        return result;
    }

    // จับเฉพาะกรณีชน unique (SessionPK, EventSequence) ใน ChaosEventInstances — เงื่อนไข race ของ trigger พร้อมกัน ไม่ใช่ข้อมูลเสียหายทั่วไป
    private static bool IsChaosEventSequenceConflict(Exception exception)
    {
        for (var current = exception; current is not null; current = current.InnerException)
        {
            if (current is PostgresException postgres
                && postgres.SqlState == "23505"
                && postgres.ConstraintName == "IX_ChaosEventInstances_SessionPK_EventSequence")
            {
                return true;
            }
        }
        return false;
    }

    // อ่าน sabotageCardKey จาก ActiveEffects ของ ChaosEventDefinition (mapping chaos -> การ์ด debuff)
    private static string? ParseSabotageCardKey(string? activeEffects)
    {
        if (string.IsNullOrWhiteSpace(activeEffects)) return null;
        try
        {
            using var doc = JsonDocument.Parse(activeEffects);
            if (doc.RootElement.TryGetProperty("sabotageCardKey", out var key))
            {
                var value = key.GetString();
                return string.IsNullOrWhiteSpace(value) ? null : value;
            }
        }
        catch (JsonException)
        {
            // ActiveEffects ไม่ใช่ JSON ที่ถูกต้อง - ไม่มี mapping
        }
        return null;
    }

    // ==========================================
    // GET /api/v1/attributes (attribute รถเข็น/ตัวละคร ของผู้เล่น)
    // ==========================================
    [HttpGet("attributes")]
    [ProducesResponseType(typeof(PlayerAttributesResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(StatusCodes.Status500InternalServerError)]
    public async Task<ActionResult<PlayerAttributesResponse>> GetPlayerAttributes(CancellationToken cancellationToken)
    {
        try
        {
            var userId = GetCurrentUserId();
            if (userId == null) return UnauthorizedProblem();

            var user = await database.Users.SingleOrDefaultAsync(u => u.Id == userId.Value, cancellationToken);
            if (user is null) return UnauthorizedProblem();
            if (user.IsSuspended) return ForbiddenProblem();

            // 1. Master attributes ที่เปิดใช้งาน
            var masters = await database.Attributes
                .AsNoTracking()
                .Where(a => a.Status == "ACTIVE")
                .OrderBy(a => a.SortOrder)
                .ToListAsync(cancellationToken);

            // 2. เลเวลของผู้เล่น (lazy-init เลเวล 1 ให้ตัวที่ยังไม่มี)
            var levelByAttributePk = await LoadPlayerAttributeLevelsAsync(userId.Value, masters, cancellationToken);

            // PermanentValue = BaseValue + (Level - 1) x GrowthPerLevel
            var items = masters.Select(m =>
            {
                var level = levelByAttributePk.GetValueOrDefault(m.PK, 1);
                return new PlayerAttributeItem(
                    AttributeKey: m.AttributeKey,
                    DisplayName: m.DisplayName,
                    Description: m.Description,
                    Group: m.AttributeGroup,
                    ValueType: m.ValueType,
                    Level: level,
                    MaxLevel: m.MaxLevel,
                    Value: m.BaseValue + (level - 1) * m.GrowthPerLevel,
                    BaseValue: m.BaseValue,
                    GrowthPerLevel: m.GrowthPerLevel,
                    ImageUrl: m.ImageUrl,
                    LevelUpCost: m.LevelUpCost);
            }).ToList();

            return Ok(new PlayerAttributesResponse(items));
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Error fetching player attributes.");
            return StatusCode(500, new ProblemDetails { Title = "Backend Error", Detail = "Failed to load player attributes." });
        }
    }

    // ==========================================
    // POST /api/v1/runs/{runId}/cards/{cardKey}/play (ใช้การ์ดกลางรัน)
    // ==========================================
    [HttpPost("runs/{runId}/cards/{cardKey}/play")]
    [ProducesResponseType(typeof(PlayCardResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public async Task<ActionResult<PlayCardResponse>> PlayCard(
        string runId,
        string cardKey,
        CancellationToken cancellationToken)
    {
        try
        {
            var userId = GetCurrentUserId();
            if (userId == null) return UnauthorizedProblem();

            var user = await database.Users.SingleOrDefaultAsync(u => u.Id == userId.Value, cancellationToken);
            if (user is null) return UnauthorizedProblem();
            if (user.IsSuspended) return ForbiddenProblem();
            await RecoverEnergyAsync(user, cancellationToken);

            var session = await database.GameSessions
                .SingleOrDefaultAsync(s => (s.PK.ToString() == runId || s.Code == runId) && s.UserPK == userId.Value, cancellationToken);
            if (session is null)
            {
                return NotFound(new ProblemDetails
                {
                    Type = "https://tools.ietf.org/html/rfc7807",
                    Title = "Run Not Found",
                    Status = StatusCodes.Status404NotFound,
                    Detail = $"ไม่พบรัน '{runId}'."
                });
            }
            if (session.Status != "ACTIVE")
            {
                return Conflict(new ProblemDetails
                {
                    Type = "https://tools.ietf.org/html/rfc7807",
                    Title = "Run Not Active",
                    Status = StatusCodes.Status409Conflict,
                    Detail = "รันนี้จบไปแล้ว ไม่สามารถใช้การ์ดได้."
                });
            }

            // หา SabotageCard (ถ้ามีหลาย ruleset ใช้ CardKey เดียวกัน ให้เลือก DEFAULT ก่อน)
            var card = await database.SabotageCards
                .AsNoTracking()
                .Where(c => c.CardKey == cardKey && c.Status == "PUBLISHED")
                .OrderBy(c => c.RulesetKey == "DEFAULT" ? 0 : 1)
                .FirstOrDefaultAsync(cancellationToken);
            if (card is null)
            {
                return NotFound(new ProblemDetails
                {
                    Type = "https://tools.ietf.org/html/rfc7807",
                    Title = "Card Not Found",
                    Status = StatusCodes.Status404NotFound,
                    Detail = $"ไม่พบการ์ด '{cardKey}'."
                });
            }

            var isCounterCard = string.Equals(card.Kind, "counter", StringComparison.OrdinalIgnoreCase);

            // การ์ดเล่นแล้วจบชีวิตในรันนั้น: ใบเดียวกันเล่นซ้ำไม่ได้แม้ effect หมดอายุไปแล้ว (ยกเว้นการ์ด counter)
            if (!isCounterCard)
            {
                var alreadyPlayed = await database.RunCardInstances
                    .AsNoTracking()
                    .AnyAsync(i => i.SessionPK == session.PK && i.SabotageCardPK == card.PK && i.Status == "ACTIVE", cancellationToken);
                if (alreadyPlayed)
                {
                    return Conflict(new ProblemDetails
                    {
                        Type = "https://tools.ietf.org/html/rfc7807",
                        Title = "Card Already Used",
                        Status = StatusCodes.Status409Conflict,
                        Detail = $"การ์ด '{card.DisplayName}' ถูกใช้ไปแล้วในรันนี้."
                    });
                }
            }

            // หัก Energy ตาม EnergyCostPct ของการ์ด: cost = ceil(EnergyCostPct x MaxEnergy) — ไม่พอคืน 409 โดยไม่บันทึกอะไร
            var energyCost = (int)Math.Ceiling(card.EnergyCostPct * user.MaxEnergy);
            if (energyCost > 0 && user.Energy < energyCost)
            {
                return Conflict(new ProblemDetails
                {
                    Type = "https://tools.ietf.org/html/rfc7807",
                    Title = "Insufficient Energy",
                    Status = StatusCodes.Status409Conflict,
                    Detail = $"พลังงานไม่พอสำหรับใช้การ์ดนี้ (ต้องการ {energyCost} มี {user.Energy})"
                });
            }

            var now = DateTimeOffset.UtcNow;

            // การ์ด counter: ล้าง debuff ของการ์ดที่มัน counter อยู่ (instance -> REMOVED)
            if (isCounterCard)
            {
                var counteredKeys = ParseCounteredCardKeys(card.EffectConfig);
                if (counteredKeys.Count > 0)
                {
                    var counteredPks = await database.SabotageCards
                        .AsNoTracking()
                        .Where(c => counteredKeys.Contains(c.CardKey))
                        .Select(c => c.PK)
                        .ToListAsync(cancellationToken);

                    var toRemove = await database.RunCardInstances
                        .Where(i => i.SessionPK == session.PK && i.Status == "ACTIVE" && counteredPks.Contains(i.SabotageCardPK))
                        .ToListAsync(cancellationToken);
                    foreach (var inst in toRemove)
                    {
                        inst.Status = "REMOVED";
                        inst.UpdatedDate = now;
                    }
                }
            }

            // Snapshot mods ณ เวลาที่เล่น (กัน master เปลี่ยนทีหลังแล้วกระทบรันนี้)
            var mods = await database.SabotageCardAttributeMods
                .AsNoTracking()
                .Where(m => m.SabotageCardPK == card.PK && m.Status == "ACTIVE")
                .ToListAsync(cancellationToken);
            var snapshot = JsonSerializer.Serialize(mods.Select(m => new { attributeKey = m.AttributeKey, modType = m.ModType, value = m.Value }));

            var instance = new RunCardInstance
            {
                PK = Guid.NewGuid(),
                Code = $"RCI_{Guid.NewGuid():N}".Substring(0, 16),
                Status = "ACTIVE",
                SessionPK = session.PK,
                SabotageCardPK = card.PK,
                PlayedByUserPK = userId.Value,
                PlayedAt = now,
                ExpiresAt = card.EffectDurationSeconds > 0 ? now.AddSeconds((double)card.EffectDurationSeconds) : null,
                EffectSnapshot = snapshot,
                CreatedDate = now,
                UpdatedDate = now
            };
            if (energyCost > 0)
            {
                user.Energy -= energyCost;
                user.UpdatedDate = now;
            }
            database.RunCardInstances.Add(instance);
            await database.SaveChangesAsync(cancellationToken);

            var attributes = await ComputeEffectiveAttributesAsync(userId.Value, session.PK, cancellationToken);
            var timing = await ComputePoundTimingAsync(userId.Value, attributes, cancellationToken);

            logger.LogInformation(GameEvent, "Player {PlayerId} played card {CardKey} in run {RunId} (instance {InstanceId}, expires {ExpiresAt})",
                userId, card.CardKey, runId, instance.PK, instance.ExpiresAt);

            return Ok(new PlayCardResponse(
                RunId: session.PK.ToString(),
                CardKey: card.CardKey,
                CardName: card.DisplayName,
                ExpiresAt: instance.ExpiresAt,
                EnergyCost: energyCost,
                RemainingEnergy: user.Energy,
                Attributes: attributes,
                Timing: timing));
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Error playing card {CardKey} in run {RunId}.", cardKey, runId);
            return StatusCode(500, new ProblemDetails { Title = "Backend Error", Detail = "Failed to play card." });
        }
    }

    // ==========================================
    // POST /api/v1/attributes/{attributeKey}/levelup (อัปเลเวล attribute ถาวร)
    // ==========================================
    [HttpPost("attributes/{attributeKey}/levelup")]
    [ProducesResponseType(typeof(LevelUpAttributeResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public async Task<ActionResult<LevelUpAttributeResponse>> LevelUpAttribute(
        string attributeKey,
        CancellationToken cancellationToken)
    {
        try
        {
            var userId = GetCurrentUserId();
            if (userId == null) return UnauthorizedProblem();

            var user = await database.Users.SingleOrDefaultAsync(u => u.Id == userId.Value, cancellationToken);
            if (user is null) return UnauthorizedProblem();
            if (user.IsSuspended) return ForbiddenProblem();

            var master = await database.Attributes
                .AsNoTracking()
                .SingleOrDefaultAsync(a => a.AttributeKey == attributeKey && a.Status == "ACTIVE", cancellationToken);
            if (master is null)
            {
                return NotFound(new ProblemDetails
                {
                    Type = "https://tools.ietf.org/html/rfc7807",
                    Title = "Attribute Not Found",
                    Status = StatusCodes.Status404NotFound,
                    Detail = $"ไม่พบ attribute '{attributeKey}'."
                });
            }

            var row = await database.PlayerAttributes
                .SingleOrDefaultAsync(p => p.PlayerPK == userId.Value && p.AttributePK == master.PK, cancellationToken);
            if (row is null)
            {
                row = new PlayerAttribute
                {
                    PK = Guid.NewGuid(),
                    Code = $"PAT_{Guid.NewGuid():N}".Substring(0, 16),
                    PlayerPK = userId.Value,
                    AttributePK = master.PK,
                    AttributeKey = master.AttributeKey,
                    Level = 1,
                    Status = "ACTIVE",
                    CreatedDate = DateTimeOffset.UtcNow,
                    UpdatedDate = DateTimeOffset.UtcNow
                };
                database.PlayerAttributes.Add(row);
                await database.SaveChangesAsync(cancellationToken);
            }

            if (row.Level >= master.MaxLevel)
            {
                return Conflict(new ProblemDetails
                {
                    Type = "https://tools.ietf.org/html/rfc7807",
                    Title = "Max Level",
                    Status = StatusCodes.Status409Conflict,
                    Detail = $"Attribute '{master.DisplayName}' ถึงเลเวลสูงสุดแล้ว ({master.MaxLevel})."
                });
            }

            // ราคา = LevelUpCost x Level ปัจจุบัน (สูตรเดียวกับ shop upgrades)
            var cost = (int)Math.Ceiling(master.LevelUpCost * row.Level);
            if (user.Coins < cost)
            {
                return Conflict(new ProblemDetails
                {
                    Type = "https://tools.ietf.org/html/rfc7807",
                    Title = "Insufficient Coins",
                    Status = StatusCodes.Status409Conflict,
                    Detail = $"เหรียญไม่พอ (ต้องการ {cost} มี {user.Coins})"
                });
            }

            var oldCoins = user.Coins;
            user.Coins -= cost;
            await SyncWalletBalanceAsync(user.Id, oldCoins, user.Coins, cancellationToken);
            row.Level += 1;
            row.UpdatedDate = DateTimeOffset.UtcNow;
            await database.SaveChangesAsync(cancellationToken);

            var value = master.BaseValue + (row.Level - 1) * master.GrowthPerLevel;

            logger.LogInformation(GameEvent, "Player {PlayerId} leveled up attribute {AttributeKey} to level {Level} for {Cost} coins",
                userId, master.AttributeKey, row.Level, cost);

            return Ok(new LevelUpAttributeResponse(
                AttributeKey: master.AttributeKey,
                Level: row.Level,
                MaxLevel: master.MaxLevel,
                Value: value,
                Cost: cost,
                RemainingCoins: user.Coins));
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Error leveling up attribute {AttributeKey}.", attributeKey);
            return StatusCode(500, new ProblemDetails { Title = "Backend Error", Detail = "Failed to level up attribute." });
        }
    }

    // ==========================================
    // POST /api/v1/inventory/refill (เติมพลังงานด้วย Diamond หรือ Coins)
    // ==========================================
    [HttpPost("inventory/refill")]
    [ProducesResponseType(typeof(EnergyRefillResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public async Task<ActionResult<EnergyRefillResponse>> RefillEnergy(
        [FromBody] EnergyRefillRequest request,
        CancellationToken cancellationToken)
    {
        try
        {
            var userId = GetCurrentUserId();
            if (userId == null) return UnauthorizedProblem();

            if (!ModelState.IsValid)
            {
                return ValidationProblem(new ValidationProblemDetails(ModelState)
                {
                    Type = "https://tools.ietf.org/html/rfc7807",
                    Title = "Bad Request",
                    Status = StatusCodes.Status400BadRequest,
                    Detail = "Currency must be 'diamonds' or 'coins'."
                });
            }

            var user = await database.Users.SingleOrDefaultAsync(u => u.Id == userId, cancellationToken);
            if (user is null) return UnauthorizedProblem();
            if (user.IsSuspended) return ForbiddenProblem();

            const int energyPerRefill = 1;
            const int diamondCost = 2;
            const int coinCost = 100;

            if (user.Energy >= user.MaxEnergy)
            {
                return Conflict(new ProblemDetails
                {
                    Type = "https://tools.ietf.org/html/rfc7807",
                    Title = "Energy Full",
                    Status = StatusCodes.Status409Conflict,
                    Detail = "Energy is already full."
                });
            }

            var currency = request.Currency.ToLowerInvariant();
            int newEnergy = Math.Min(user.Energy + energyPerRefill, user.MaxEnergy);

            if (currency == "diamonds")
            {
                if (user.Diamonds < diamondCost)
                {
                    return Conflict(new ProblemDetails
                    {
                        Type = "https://tools.ietf.org/html/rfc7807",
                        Title = "Insufficient Diamonds",
                        Status = StatusCodes.Status409Conflict,
                        Detail = $"Need {diamondCost} diamonds, have {user.Diamonds}."
                    });
                }
                user.Diamonds -= diamondCost;
            }
            else if (currency == "coins")
            {
                if (user.Coins < coinCost)
                {
                    return Conflict(new ProblemDetails
                    {
                        Type = "https://tools.ietf.org/html/rfc7807",
                        Title = "Insufficient Coins",
                        Status = StatusCodes.Status409Conflict,
                        Detail = $"Need {coinCost} coins, have {user.Coins}."
                    });
                }
                var oldCoins = user.Coins;
                user.Coins -= coinCost;
                await SyncWalletBalanceAsync(user.Id, oldCoins, user.Coins, cancellationToken);
            }
            else
            {
                return ValidationProblem(new ValidationProblemDetails(ModelState)
                {
                    Type = "https://tools.ietf.org/html/rfc7807",
                    Title = "Bad Request",
                    Status = StatusCodes.Status400BadRequest,
                    Detail = "Currency must be 'diamonds' or 'coins'."
                });
            }

            user.Energy = newEnergy;
            user.UpdatedDate = DateTimeOffset.UtcNow;

            await database.SaveChangesAsync(cancellationToken);

            logger.LogInformation(GameEvent, "Player {PlayerId} refilled energy using {Currency}. Energy: {Energy}", userId, currency, newEnergy);

            return Ok(new EnergyRefillResponse(
                Energy: newEnergy,
                Diamonds: user.Diamonds,
                Coins: user.Coins));
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Error refilling energy.");
            return StatusCode(500, new ProblemDetails { Title = "Backend Error", Detail = "Failed to refill energy." });
        }
    }

    // GET/PUT/DELETE on /inventory/refill — not supported, return 405 Method Not Allowed
    [HttpGet("inventory/refill")]
    [ProducesResponseType(StatusCodes.Status405MethodNotAllowed)]
    public IActionResult RefillEnergyGet()
    {
        return StatusCode(StatusCodes.Status405MethodNotAllowed, new ProblemDetails
        {
            Type = "https://tools.ietf.org/html/rfc7807",
            Title = "Method Not Allowed",
            Status = StatusCodes.Status405MethodNotAllowed,
            Detail = "GET method is not supported on this endpoint. Use POST /api/v1/inventory/refill."
        });
    }

    [HttpPut("inventory/refill")]
    [ProducesResponseType(StatusCodes.Status405MethodNotAllowed)]
    public IActionResult RefillEnergyPut()
    {
        return StatusCode(StatusCodes.Status405MethodNotAllowed, new ProblemDetails
        {
            Type = "https://tools.ietf.org/html/rfc7807",
            Title = "Method Not Allowed",
            Status = StatusCodes.Status405MethodNotAllowed,
            Detail = "PUT method is not supported on this endpoint. Use POST /api/v1/inventory/refill."
        });
    }

    [HttpDelete("inventory/refill")]
    [ProducesResponseType(StatusCodes.Status405MethodNotAllowed)]
    public IActionResult RefillEnergyDelete()
    {
        return StatusCode(StatusCodes.Status405MethodNotAllowed, new ProblemDetails
        {
            Type = "https://tools.ietf.org/html/rfc7807",
            Title = "Method Not Allowed",
            Status = StatusCodes.Status405MethodNotAllowed,
            Detail = "DELETE method is not supported on this endpoint. Use POST /api/v1/inventory/refill."
        });
    }
    //         var userId = GetCurrentUserId();
    //         if (userId == null) return UnauthorizedProblem();

    //         var user = await database.Users
    //             .SingleOrDefaultAsync(u => u.Id == userId.Value, cancellationToken);

    //         if (user is null) return UnauthorizedProblem();
    //         if (user.IsSuspended) return ForbiddenProblem();

    //         // ค้นหาภารกิจของผู้เล่น
    //         var mission = await database.PlayerMissions
    //             .SingleOrDefaultAsync(m => m.PlayerPK == userId.Value && m.MissionKey == missionId, cancellationToken);

    //         if (mission is null)
    //         {
    //             return NotFound(new ProblemDetails
    //             {
    //                 Type = "https://tools.ietf.org/html/rfc7807",
    //                 Title = "Not Found",
    //                 Status = StatusCodes.Status404NotFound,
    //                 Detail = "Mission not found."
    //             });
    //         }

    //         // ตรวจสอบว่าภารกิจทำสำเร็จหรือยัง และเคลมไปแล้วหรือยัง
    //         if (!mission.IsCompleted)
    //         {
    //             return BadRequest(new ProblemDetails
    //             {
    //                 Type = "https://tools.ietf.org/html/rfc7807",
    //                 Title = "Bad Request",
    //                 Status = StatusCodes.Status400BadRequest,
    //                 Detail = "Mission is not yet completed."
    //             });
    //         }

    //         if (mission.IsClaimed)
    //         {
    //             return Conflict(new ProblemDetails
    //             {
    //                 Type = "https://tools.ietf.org/html/rfc7807",
    //                 Title = "Conflict",
    //                 Status = StatusCodes.Status409Conflict,
    //                 Detail = "Mission reward has already been claimed."
    //             });
    //         }

    //         // ให้รางวัลเหรียญ (Coins) และอัปเดตสถานะภารกิจว่าเคลมแล้ว
    //         int rewardCoins = 50;
    //         user.Coins += rewardCoins;
    //         mission.IsClaimed = true;
    //         mission.UpdatedDate = DateTimeOffset.UtcNow;

    //         await database.SaveChangesAsync(cancellationToken);

    //         logger.LogInformation(MissionEvent, "Mission {MissionId} claimed successfully by player {PlayerId}, earned {Coins} coins", missionId, userId, rewardCoins);

    //         return Ok(new ClaimMissionResponse(
    //             MissionId: missionId,
    //             CoinsAwarded: rewardCoins,
    //             TotalCoins: user.Coins));
    //     }
    //     catch (Exception ex)
    //     {
    //         logger.LogError(ex, "An error occurred while claiming mission reward.");
    //         return StatusCode(StatusCodes.Status500InternalServerError, new ProblemDetails
    //         {
    //             Type = "https://tools.ietf.org/html/rfc7807",
    //             Title = "Backend Error",
    //             Status = StatusCodes.Status500InternalServerError,
    //             Detail = "An unexpected error occurred while claiming mission.",
    //             Instance = HttpContext.Request.Path
    //         });
    //     }
    // }

     // ตัวอย่างการใช้ ADO.NET ดึงข้อมูล Missions ร่วมกับการ JOIN
    private async Task<List<MissionItem>> GetMissionsViaAdoNetAsync(Guid playerPk, CancellationToken cancellationToken)
    {
        var missions = new List<MissionItem>();
        var connection = database.Database.GetDbConnection();

        if (connection.State != System.Data.ConnectionState.Open)
        {
            await connection.OpenAsync(cancellationToken);
        }

        using var command = connection.CreateCommand();
        command.CommandText = @"
            SELECT pm.""MissionKey"", 
                   COALESCE(m.""Title"", 'ภารกิจพิเศษ') AS ""Title"", 
                   COALESCE(m.""Description"", 'ทำภารกิจเพื่อรับรางวัล') AS ""Description"", 
                   pm.""Progress"", 
                   pm.""TargetValue"", 
                   COALESCE(m.""RewardCoins"", 50) AS ""RewardCoins"", 
                   pm.""IsCompleted"", 
                   pm.""IsClaimed""
            FROM public.""PlayerMissions"" pm
            LEFT JOIN public.""Missions"" m ON pm.""MissionKey"" = m.""MissionKey""
            WHERE pm.""PlayerPK"" = @PlayerPK;
        ";

        var parameter = command.CreateParameter();
        parameter.ParameterName = "@PlayerPK";
        parameter.Value = playerPk;
        command.Parameters.Add(parameter);

        using var reader = await command.ExecuteReaderAsync(cancellationToken);
        while (await reader.ReadAsync(cancellationToken))
        {
            missions.Add(new MissionItem(
                Id: reader.GetString(0),
                Title: reader.GetString(1),
                Description: reader.GetString(2),
                Progress: reader.GetInt32(3),
                Target: reader.GetInt32(4),
                RewardCoins: reader.GetInt32(5),
                IsCompleted: reader.GetBoolean(6),
                IsClaimed: reader.GetBoolean(7),
                ImageUrl: "/assets/images/missions/default.png"
            ));
        }

        return missions;
    }


    // [HttpGet("missions")]
    // [ProducesResponseType(typeof(MissionsResponse), StatusCodes.Status200OK)]
    // [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    // [ProducesResponseType(StatusCodes.Status403Forbidden)]
    // [ProducesResponseType(StatusCodes.Status500InternalServerError)]
    // public async Task<ActionResult<MissionsResponse>> GetMissions(CancellationToken cancellationToken)
    // {
    //     try
    //     {
    //         var userId = GetCurrentUserId();
    //         if (userId == null) return UnauthorizedProblem();

    //         var user = await database.Users
    //             .AsNoTracking()
    //             .SingleOrDefaultAsync(u => u.Id == userId.Value, cancellationToken);

    //         if (user is null) return UnauthorizedProblem();
    //         if (user.IsSuspended) return ForbiddenProblem();

    //         // EF Core: JOIN ตาราง PlayerMissions กับ Master Table (Missions)
    //         var query = from pm in database.PlayerMissions.AsNoTracking()
    //                     join m in database.Missions.AsNoTracking() on pm.MissionKey equals m.MissionKey into missionDetails
    //                     from m in missionDetails.DefaultIfEmpty()
    //                     where pm.PlayerPK == userId.Value
    //                     select new MissionItem(
    //                         Id: pm.MissionKey,
    //                         Title: m != null ? m.Title : "ภารกิจพิเศษ",
    //                         Description: m != null ? m.Description : "ทำภารกิจในเกมให้สำเร็จเพื่อรับรางวัล",
    //                         Progress: pm.Progress,
    //                         Target: pm.TargetValue,
    //                         RewardCoins: m != null ? m.RewardCoins : 50,
    //                         IsCompleted: pm.IsCompleted,
    //                         IsClaimed: pm.IsClaimed
    //                     );

    //         var missions = await query.ToListAsync(cancellationToken);

    //         logger.LogInformation(MissionEvent, "Missions fetched successfully via EF Core for player {PlayerId}", userId);

    //         return Ok(new MissionsResponse(missions));
    //     }
    //     catch (Exception ex)
    //     {
    //         logger.LogError(ex, "An error occurred while fetching player missions.");
    //         return StatusCode(StatusCodes.Status500InternalServerError, new ProblemDetails
    //         {
    //             Type = "https://tools.ietf.org/html/rfc7807",
    //             Title = "Backend Error",
    //             Status = StatusCodes.Status500InternalServerError,
    //             Detail = "An unexpected error occurred while loading missions.",
    //             Instance = HttpContext.Request.Path
    //         });
    //     }
    // }
    // ==========================================
    // GET /api/v1/daily-rewards (ดึงสถานะรางวัลประจำวัน)
    // ==========================================
    [HttpGet("daily-rewards")]
    [ProducesResponseType(typeof(DailyRewardsResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(StatusCodes.Status500InternalServerError)]
    public async Task<ActionResult<DailyRewardsResponse>> GetDailyRewards(CancellationToken cancellationToken)
    {
        try
        {
            var subject = User.FindFirstValue(ClaimTypes.NameIdentifier) ?? User.FindFirstValue("sub");
            if (!Guid.TryParse(subject, out var playerPk)) return UnauthorizedProblem();

            var user = await database.Users.AsNoTracking().SingleOrDefaultAsync(u => u.Id == playerPk, cancellationToken);
            if (user is null) return UnauthorizedProblem();
            if (user.IsSuspended) return ForbiddenProblem();

            var dailyState = await database.PlayerDailyStates
                .SingleOrDefaultAsync(d => d.PlayerPK == playerPk, cancellationToken);

            var todayUtc = DateTime.UtcNow.Date;

            if (dailyState is null)
            {
                dailyState = new PlayerDailyState
                {
                    PK = Guid.NewGuid(),
                    Code = $"DLY_{Guid.NewGuid():N}".Substring(0, 16),
                    Status = "ACTIVE",
                    PlayerPK = playerPk,
                    CurrentStreak = 0,
                    TodayClaimed = false,
                    ClaimedDays = "[]",
                    CreatedDate = DateTimeOffset.UtcNow,
                    UpdatedDate = DateTimeOffset.UtcNow
                };
                database.PlayerDailyStates.Add(dailyState);
                await database.SaveChangesAsync(cancellationToken);
            }
            else
            {
                var lastClaimedUtc = dailyState.LastClaimedDate?.UtcDateTime.Date;

                // ตรวจสอบว่าข้ามวันหรือไม่ หากข้ามวันและไม่ได้กดรับเมื่อวาน ให้รีเซ็ต Streak และรอบการรับ
                if (lastClaimedUtc.HasValue && lastClaimedUtc.Value < todayUtc.AddDays(-1))
                {
                    dailyState.CurrentStreak = 0;
                    dailyState.TodayClaimed = false;
                    dailyState.ClaimedDays = "[]";
                    dailyState.UpdatedDate = DateTimeOffset.UtcNow;
                    await database.SaveChangesAsync(cancellationToken);
                }
                else if (lastClaimedUtc.HasValue && lastClaimedUtc.Value == todayUtc)
                {
                    dailyState.TodayClaimed = true;
                }
                else if (lastClaimedUtc.HasValue && lastClaimedUtc.Value < todayUtc)
                {
                    // กรณีรับครบ 7 วันไปแล้วเมื่อวาน วันนี้ขึ้นรอบใหม่
                    if (dailyState.CurrentStreak >= 7)
                    {
                        dailyState.CurrentStreak = 0;
                        dailyState.ClaimedDays = "[]";
                        dailyState.UpdatedDate = DateTimeOffset.UtcNow;
                        await database.SaveChangesAsync(cancellationToken);
                    }
                    dailyState.TodayClaimed = false;
                }
            }

            // ใช้ ClaimedDays (JSONB) ของรอบปัจจุบันเป็นหลัก
            var claimedDays = JsonSerializer.Deserialize<List<int>>(dailyState.ClaimedDays ?? "[]") ?? new List<int>();
            int nextDayToClaim = (dailyState.CurrentStreak % 7) + 1;
            bool canClaimToday = !dailyState.TodayClaimed;

            var rewards = new List<DailyRewardItem>
            {
                new(Day: 1, Coins: 100, Claimed: claimedDays.Contains(1), Current: canClaimToday && !claimedDays.Contains(1) && nextDayToClaim == 1, ImageUrl: "/assets/images/daily/default.png"),
                new(Day: 2, Coins: 200, Claimed: claimedDays.Contains(2), Current: canClaimToday && !claimedDays.Contains(2) && nextDayToClaim == 2, ImageUrl: "/assets/images/daily/default.png"),
                new(Day: 3, Coins: 300, Claimed: claimedDays.Contains(3), Current: canClaimToday && !claimedDays.Contains(3) && nextDayToClaim == 3, ImageUrl: "/assets/images/daily/default.png"),
                new(Day: 4, Coins: 400, Claimed: claimedDays.Contains(4), Current: canClaimToday && !claimedDays.Contains(4) && nextDayToClaim == 4, ImageUrl: "/assets/images/daily/default.png"),
                new(Day: 5, Coins: 500, Claimed: claimedDays.Contains(5), Current: canClaimToday && !claimedDays.Contains(5) && nextDayToClaim == 5, ImageUrl: "/assets/images/daily/default.png"),
                new(Day: 6, Coins: 600, Claimed: claimedDays.Contains(6), Current: canClaimToday && !claimedDays.Contains(6) && nextDayToClaim == 6, ImageUrl: "/assets/images/daily/default.png"),
                new(Day: 7, Coins: 700, Claimed: claimedDays.Contains(7), Current: canClaimToday && !claimedDays.Contains(7) && nextDayToClaim == 7, ImageUrl: "/assets/images/daily/default.png")
            };

            // Ensure streak is never 0 for display (show 1 if new player)
            var displayStreak = dailyState.CurrentStreak == 0 ? 1 : dailyState.CurrentStreak;

            return Ok(new DailyRewardsResponse(
                Streak: displayStreak,
                ClaimedToday: dailyState.TodayClaimed,
                Days: rewards));
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "An error occurred while fetching daily rewards.");
            return StatusCode(StatusCodes.Status500InternalServerError, new ProblemDetails
            {
                Type = "https://tools.ietf.org/html/rfc7807",
                Title = "Backend Error",
                Status = StatusCodes.Status500InternalServerError,
                Detail = "An unexpected error occurred while loading daily rewards."
            });
        }
    }

    // ==========================================
    // POST /api/v1/daily-rewards/claim (รับรางวัลประจำวัน)
    // ==========================================
    [HttpPost("daily-rewards/claim")]
    [ProducesResponseType(typeof(DailyRewardsResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    [ProducesResponseType(StatusCodes.Status500InternalServerError)]
    public async Task<ActionResult<DailyRewardsResponse>> ClaimDailyReward(CancellationToken cancellationToken)
    {
        try
        {
            var subject = User.FindFirstValue(ClaimTypes.NameIdentifier) ?? User.FindFirstValue("sub");
            if (!Guid.TryParse(subject, out var playerPk)) return UnauthorizedProblem();

            var user = await database.Users.SingleOrDefaultAsync(u => u.Id == playerPk, cancellationToken);
            if (user is null) return UnauthorizedProblem();
            if (user.IsSuspended) return ForbiddenProblem();

            var dailyState = await database.PlayerDailyStates
                .SingleOrDefaultAsync(d => d.PlayerPK == playerPk, cancellationToken);

            var todayUtc = DateTime.UtcNow.Date;

            if (dailyState is null)
            {
                dailyState = new PlayerDailyState
                {
                    PK = Guid.NewGuid(),
                    Code = $"DLY_{Guid.NewGuid():N}".Substring(0, 16),
                    Status = "ACTIVE",
                    PlayerPK = playerPk,
                    CurrentStreak = 0,
                    TodayClaimed = false,
                    ClaimedDays = "[]",
                    CreatedDate = DateTimeOffset.UtcNow,
                    UpdatedDate = DateTimeOffset.UtcNow
                };
                database.PlayerDailyStates.Add(dailyState);
            }

            var lastClaimedUtc = dailyState.LastClaimedDate?.UtcDateTime.Date;

            // 1. ตรวจสอบว่าวันนี้รับไปแล้วหรือยัง
            if (lastClaimedUtc.HasValue && lastClaimedUtc.Value == todayUtc)
            {
                return Conflict(new ProblemDetails
                {
                    Type = "https://tools.ietf.org/html/rfc7807",
                    Title = "Conflict",
                    Status = StatusCodes.Status409Conflict,
                    Detail = "Daily reward for today has already been claimed."
                });
            }

            // 2. คำนวณ Streak และรีเซ็ต ClaimedDays หากขาด Streak หรือวนรอบใหม่หลังครบ 7 วัน
            bool isConsecutive = lastClaimedUtc.HasValue && lastClaimedUtc.Value == todayUtc.AddDays(-1);
            if (isConsecutive)
            {
                if (dailyState.CurrentStreak >= 7)
                {
                    dailyState.CurrentStreak = 1;
                    dailyState.ClaimedDays = "[]";
                }
                else
                {
                    dailyState.CurrentStreak += 1;
                }
            }
            else
            {
                dailyState.CurrentStreak = 1;
                dailyState.ClaimedDays = "[]";
            }

            // 3. ลบประวัติ Claim เดิมของ Day นี้ (ป้องกันชน Unique Index IX_DailyRewardClaims_PlayerPK_Day เมื่อเริ่มรอบใหม่)
            var oldClaims = await database.DailyRewardClaims
                .Where(c => c.PlayerPK == playerPk && c.Day == dailyState.CurrentStreak)
                .ToListAsync(cancellationToken);
            if (oldClaims.Count > 0)
            {
                database.DailyRewardClaims.RemoveRange(oldClaims);
            }

            // 4. คำนวณรางวัลเหรียญและอัปเดต Wallet
            int rewardCoins = dailyState.CurrentStreak switch
            {
                1 => 100,
                2 => 200,
                3 => 300,
                4 => 400,
                5 => 500,
                6 => 600,
                7 => 700,
                _ => 100
            };

            var oldCoins = user.Coins;
            user.Coins += rewardCoins;
            await SyncWalletBalanceAsync(playerPk, oldCoins, user.Coins, cancellationToken);

            dailyState.TodayClaimed = true;
            dailyState.LastClaimedDate = DateTimeOffset.UtcNow;
            dailyState.UpdatedDate = DateTimeOffset.UtcNow;

            // Update ClaimedDays JSONB
            var claimedDays = JsonSerializer.Deserialize<List<int>>(dailyState.ClaimedDays ?? "[]") ?? new List<int>();
            if (!claimedDays.Contains(dailyState.CurrentStreak))
            {
                claimedDays.Add(dailyState.CurrentStreak);
                dailyState.ClaimedDays = JsonSerializer.Serialize(claimedDays);
            }

            // Save claim history
            var claimRecord = new DailyRewardClaim
            {
                PK = Guid.NewGuid(),
                Code = $"DLYC_{Guid.NewGuid():N}".Substring(0, 16),
                Status = "ACTIVE",
                PlayerPK = playerPk,
                Day = dailyState.CurrentStreak,
                Coins = rewardCoins,
                Streak = dailyState.CurrentStreak,
                CreatedDate = DateTimeOffset.UtcNow,
                UpdatedDate = DateTimeOffset.UtcNow
            };
            database.DailyRewardClaims.Add(claimRecord);

            await database.SaveChangesAsync(cancellationToken);

            logger.LogInformation(GameEvent, "Player {PlayerId} claimed daily reward. Streak: {Streak}, Coins: {Coins}", playerPk, dailyState.CurrentStreak, rewardCoins);

            // สร้างปฏิทินรางวัล 7 วันที่อัปเดตแล้ว
            int nextDayToClaim = (dailyState.CurrentStreak % 7) + 1;
            bool canClaimToday = !dailyState.TodayClaimed;

            var rewards = new List<DailyRewardItem>
            {
                new(Day: 1, Coins: 100, Claimed: claimedDays.Contains(1), Current: canClaimToday && !claimedDays.Contains(1) && nextDayToClaim == 1, ImageUrl: "/assets/images/daily/default.png"),
                new(Day: 2, Coins: 200, Claimed: claimedDays.Contains(2), Current: canClaimToday && !claimedDays.Contains(2) && nextDayToClaim == 2, ImageUrl: "/assets/images/daily/default.png"),
                new(Day: 3, Coins: 300, Claimed: claimedDays.Contains(3), Current: canClaimToday && !claimedDays.Contains(3) && nextDayToClaim == 3, ImageUrl: "/assets/images/daily/default.png"),
                new(Day: 4, Coins: 400, Claimed: claimedDays.Contains(4), Current: canClaimToday && !claimedDays.Contains(4) && nextDayToClaim == 4, ImageUrl: "/assets/images/daily/default.png"),
                new(Day: 5, Coins: 500, Claimed: claimedDays.Contains(5), Current: canClaimToday && !claimedDays.Contains(5) && nextDayToClaim == 5, ImageUrl: "/assets/images/daily/default.png"),
                new(Day: 6, Coins: 600, Claimed: claimedDays.Contains(6), Current: canClaimToday && !claimedDays.Contains(6) && nextDayToClaim == 6, ImageUrl: "/assets/images/daily/default.png"),
                new(Day: 7, Coins: 700, Claimed: claimedDays.Contains(7), Current: canClaimToday && !claimedDays.Contains(7) && nextDayToClaim == 7, ImageUrl: "/assets/images/daily/default.png")
            };

            var displayStreak = dailyState.CurrentStreak == 0 ? 1 : dailyState.CurrentStreak;

            return Ok(new DailyRewardsResponse(
                Streak: displayStreak,
                ClaimedToday: true,
                Days: rewards));
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "An error occurred while claiming daily reward.");
            return StatusCode(StatusCodes.Status500InternalServerError, new ProblemDetails
            {
                Type = "https://tools.ietf.org/html/rfc7807",
                Title = "Backend Error",
                Status = StatusCodes.Status500InternalServerError,
                Detail = "An unexpected error occurred while claiming daily reward."
            });
        }
    }


    // ==========================================
    // GET /api/v1/chaos-events (ดึงอุปสรรคที่ใช้งานอยู่ใน session ปัจจุบัน)
    // ==========================================
    [HttpGet("chaos-events")]
    [ProducesResponseType(typeof(ChaosEventsResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    public async Task<ActionResult<ChaosEventsResponse>> GetChaosEvents(CancellationToken cancellationToken)
    {
        try
        {
            var userId = GetCurrentUserId();
            if (userId == null) return UnauthorizedProblem();

            // หา session ที่ยังใช้งานอยู่ของผู้เล่น
            var activeSession = await database.GameSessions
                .AsNoTracking()
                .Where(s => s.UserPK == userId.Value && s.Status == "ACTIVE")
                .OrderByDescending(s => s.StartedDate)
                .FirstOrDefaultAsync(cancellationToken);

            if (activeSession is null)
                return Ok(new ChaosEventsResponse(new List<ChaosEventItem>()));

            // ดึงอุปสรรคที่ยังไม่ถูก resolve และยังไม่เลยเวลาตอบสนอง (instance เก่าที่หมดเวลาจะไม่ถูก mark EXPIRED จนกว่าจะมีคนกดตอบ
            // ถ้าไม่กรองตรงนี้ client จะเห็น popup เก่าค้างข้ามรอบ/ข้ามการกลับเข้าเกม และกดตอบเจอ 409 expired)
            var now = DateTimeOffset.UtcNow;
            var instances = await database.ChaosEventInstances
                .AsNoTracking()
                .Where(i => i.SessionPK == activeSession.PK &&
                            (i.Status == "WARNING" || i.Status == "ACTIVE") &&
                            (i.RespondByDate == null || i.RespondByDate > now))
                .OrderBy(i => i.EventSequence)
                .ToListAsync(cancellationToken);

            var items = new List<ChaosEventItem>();
            foreach (var inst in instances)
            {
                var def = await database.ChaosEventDefinitions
                    .AsNoTracking()
                    .FirstOrDefaultAsync(d => d.PK == inst.DefinitionPK, cancellationToken);
                if (def is null) continue;

                items.Add(new ChaosEventItem(
                    InstanceId: inst.PK,
                    EventKey: def.EventKey,
                    DisplayName: def.DisplayName,
                    Status: inst.Status,
                    TriggeredAt: inst.TriggeredDate.ToString("yyyy-MM-ddTHH:mm:ss.fffZ"),
                    RespondBy: inst.RespondByDate?.ToString("yyyy-MM-ddTHH:mm:ss.fffZ"),
                    AllowedActions: JsonSerializer.Deserialize<List<string>>(def.AllowedActions) ?? new(),
                    ActiveEffects: def.ActiveEffects,
                    FailureEffects: def.FailureEffects
                ));
            }

            return Ok(new ChaosEventsResponse(items));
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Error fetching chaos events.");
            return StatusCode(500, new ProblemDetails { Title = "Backend Error", Detail = "Failed to load chaos events." });
        }
    }

    // ==========================================
    // POST /api/v1/chaos-events/{instanceId}/respond (ตอบสนองอุปสรรค)
    // ==========================================
    [HttpPost("chaos-events/{instanceId}/respond")]
    [ProducesResponseType(typeof(ChaosEventRespondResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public async Task<ActionResult<ChaosEventRespondResponse>> RespondToChaosEvent(
        Guid instanceId,
        [FromBody] ChaosEventRespondRequest request,
        CancellationToken cancellationToken)
    {
        try
        {
            var userId = GetCurrentUserId();
            if (userId == null) return UnauthorizedProblem();

            var instance = await database.ChaosEventInstances
                .SingleOrDefaultAsync(i => i.PK == instanceId, cancellationToken);
            if (instance is null)
                return NotFound(new ProblemDetails { Title = "Not Found", Detail = "Chaos event instance not found." });

            if (instance.Status != "WARNING" && instance.Status != "ACTIVE")
                return Conflict(new ProblemDetails { Title = "Conflict", Detail = "This event is already resolved or expired." });

            // ตรวจสอบ deadline
            if (instance.RespondByDate.HasValue && instance.RespondByDate.Value < DateTimeOffset.UtcNow)
            {
                instance.Status = "EXPIRED";
                instance.UpdatedDate = DateTimeOffset.UtcNow;
                await database.SaveChangesAsync(cancellationToken);
                return Conflict(new ProblemDetails { Title = "Expired", Detail = "Response window has expired." });
            }

            var def = await database.ChaosEventDefinitions
                .SingleOrDefaultAsync(d => d.PK == instance.DefinitionPK, cancellationToken);
            if (def is null)
                return NotFound(new ProblemDetails { Title = "Not Found", Detail = "Event definition not found." });

            var allowedActions = JsonSerializer.Deserialize<List<string>>(def.AllowedActions) ?? new();
            if (!allowedActions.Contains(request.ActionCode))
                return Conflict(new ProblemDetails { Title = "Invalid Action", Detail = $"Action '{request.ActionCode}' is not allowed." });

            // Resolve the event
            instance.Status = "RESOLVED";
            instance.ResolvedDate = DateTimeOffset.UtcNow;
            instance.ResolvedByUserPK = userId.Value;
            instance.ActionCode = request.ActionCode;
            instance.ResultCode = "SUCCESS";
            instance.UpdatedDate = DateTimeOffset.UtcNow;

            // ตอบสำเร็จ = ล้าง attribute debuff ที่ chaos ตัวนี้สร้างไว้ในรันทันที (instance -> REMOVED)
            var mappedCardKey = ParseSabotageCardKey(def.ActiveEffects);
            if (!string.IsNullOrWhiteSpace(mappedCardKey))
            {
                var mappedCardPks = await database.SabotageCards
                    .AsNoTracking()
                    .Where(c => c.CardKey == mappedCardKey && c.Status == "PUBLISHED")
                    .Select(c => c.PK)
                    .ToListAsync(cancellationToken);
                var linkedInstances = await database.RunCardInstances
                    .Where(i => i.SessionPK == instance.SessionPK && i.Status == "ACTIVE" && mappedCardPks.Contains(i.SabotageCardPK))
                    .ToListAsync(cancellationToken);
                foreach (var linked in linkedInstances)
                {
                    linked.Status = "REMOVED";
                    linked.UpdatedDate = DateTimeOffset.UtcNow;
                }
                if (linkedInstances.Count > 0)
                {
                    logger.LogInformation(GameEvent, "Chaos response removed attribute debuff card {CardKey} in session {SessionPK}",
                        mappedCardKey, instance.SessionPK);
                }
            }

            await database.SaveChangesAsync(cancellationToken);

            // คำนวณ effective attributes หลังล้าง debuff แล้ว (เหมือน PlayCard) — เจ้าของเซสชันคือผู้ถือรัน ไม่จำเป็นต้องเป็นผู้กดตอบ
            var sessionOwnerPk = await database.GameSessions.AsNoTracking()
                .Where(s => s.PK == instance.SessionPK)
                .Select(s => (Guid?)s.UserPK)
                .FirstOrDefaultAsync(cancellationToken) ?? userId.Value;
            var attributes = await ComputeEffectiveAttributesAsync(sessionOwnerPk, instance.SessionPK, cancellationToken);
            var timing = await ComputePoundTimingAsync(sessionOwnerPk, attributes, cancellationToken);

            logger.LogInformation(GameEvent, "Player {PlayerId} resolved chaos event {InstanceId} with action {Action}",
                userId, instanceId, request.ActionCode);

            return Ok(new ChaosEventRespondResponse(
                InstanceId: instanceId,
                Result: "SUCCESS",
                ActionCode: request.ActionCode,
                ResolvedAt: instance.ResolvedDate.Value.ToString("yyyy-MM-ddTHH:mm:ss.fffZ"),
                Attributes: attributes,
                Timing: timing
            ));
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Error responding to chaos event.");
            return StatusCode(500, new ProblemDetails { Title = "Backend Error", Detail = "Failed to respond to chaos event." });
        }
    }

    // ==========================================
    // POST /api/v1/runs/{runId}/chaos-event (สร้างอุปสรรคใหม่ใน run)
    // ==========================================
    [HttpPost("runs/{runId}/chaos-event")]
    [ProducesResponseType(typeof(ChaosEventTriggerResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<ChaosEventTriggerResponse>> TriggerChaosEvent(
        string runId,
        [FromBody] ChaosEventTriggerRequest request,
        CancellationToken cancellationToken)
    {
        try
        {
            var userId = GetCurrentUserId();
            if (userId == null) return UnauthorizedProblem();

            // หา session ที่ active
            var session = await database.GameSessions
                .Where(s => s.UserPK == userId.Value && s.Status == "ACTIVE")
                .OrderByDescending(s => s.StartedDate)
                .FirstOrDefaultAsync(cancellationToken);
            if (session is null)
                return NotFound(new ProblemDetails { Title = "Not Found", Detail = "No active game session." });

            // หา definition จาก eventKey หรือ Code (รองรับทั้งสองแบบ)
            var def = await database.ChaosEventDefinitions
                .Where(d => (d.EventKey == request.EventKey || d.Code == request.EventKey) && d.Status == "PUBLISHED")
                .FirstOrDefaultAsync(cancellationToken);
            if (def is null)
                return NotFound(new ProblemDetails { Title = "Not Found", Detail = $"Event definition '{request.EventKey}' not found." });

            // คำนวณ sequence ถัดไป — trigger พร้อมกันหลายตัว (เช่น frontend ยิงหลาย event ใน loop เดียว) อ่าน MAX เดียวกันแล้วชน unique (SessionPK, EventSequence)
            // วิธีแก้: ลองบันทึก และถ้าชน 23505 ของ index นี้ให้ detach ของที่เพิ่งสร้างในรอบนี้ทิ้ง แล้วคำนวณ MAX ใหม่สูงสุด 5 ครั้ง
            ChaosEventInstance? instance = null;
            for (var attempt = 1; attempt <= 5; attempt++)
            {
                var maxSeq = await database.ChaosEventInstances
                    .Where(i => i.SessionPK == session.PK)
                    .MaxAsync(i => (int?)i.EventSequence, cancellationToken) ?? 0;

                var now = DateTimeOffset.UtcNow;
                instance = new ChaosEventInstance
                {
                    PK = Guid.NewGuid(),
                    Code = $"CE_{Guid.NewGuid():N}".Substring(0, 16),
                    Status = "ACTIVE",
                    SessionPK = session.PK,
                    DefinitionPK = def.PK,
                    EventSequence = maxSeq + 1,
                    TriggeredDate = now,
                    RespondByDate = def.ResponseWindowSeconds.HasValue
                        ? now.AddSeconds((double)def.ResponseWindowSeconds.Value)
                        : null,
                    EffectSnapshot = def.ActiveEffects,
                    SourceType = "RUN",
                    SourceCode = runId,
                    CreatedDate = now,
                    UpdatedDate = now
                };
                database.ChaosEventInstances.Add(instance);

                // ผูก chaos เข้า attribute debuff: ถ้า definition มี sabotageCardKey ให้สร้าง RunCardInstance ให้อัตโนมัติ
                var mappedCardKey = ParseSabotageCardKey(def.ActiveEffects);
                if (!string.IsNullOrWhiteSpace(mappedCardKey))
                {
                    var mappedCard = await database.SabotageCards
                        .AsNoTracking()
                        .Where(c => c.CardKey == mappedCardKey && c.Status == "PUBLISHED")
                        .OrderBy(c => c.RulesetKey == "DEFAULT" ? 0 : 1)
                        .FirstOrDefaultAsync(cancellationToken);

                    if (mappedCard is not null)
                    {
                        // กัน debuff ซ้อนใบเดียวกันที่ยัง active อยู่ (trigger ซ้ำไม่ stack)
                        var alreadyActive = await database.RunCardInstances
                            .AsNoTracking()
                            .AnyAsync(i => i.SessionPK == session.PK
                                && i.SabotageCardPK == mappedCard.PK
                                && i.Status == "ACTIVE"
                                && (i.ExpiresAt == null || i.ExpiresAt > now), cancellationToken);

                        if (!alreadyActive)
                        {
                            var mods = await database.SabotageCardAttributeMods
                                .AsNoTracking()
                                .Where(m => m.SabotageCardPK == mappedCard.PK && m.Status == "ACTIVE")
                                .ToListAsync(cancellationToken);
                            var snapshot = JsonSerializer.Serialize(mods.Select(m => new { attributeKey = m.AttributeKey, modType = m.ModType, value = m.Value }));

                            database.RunCardInstances.Add(new RunCardInstance
                            {
                                PK = Guid.NewGuid(),
                                Code = $"RCI_{Guid.NewGuid():N}".Substring(0, 16),
                                Status = "ACTIVE",
                                SessionPK = session.PK,
                                SabotageCardPK = mappedCard.PK,
                                PlayedByUserPK = userId.Value,
                                PlayedAt = now,
                                // หมดอายุตาม EffectDurationSeconds ของการ์ด (ResponseWindow เป็นแค่เส้นตายการตอบ chaos คนละความหมายกัน)
                                ExpiresAt = mappedCard.EffectDurationSeconds > 0 ? now.AddSeconds((double)mappedCard.EffectDurationSeconds) : null,
                                EffectSnapshot = snapshot,
                                CreatedDate = now,
                                UpdatedDate = now
                            });
                            logger.LogInformation(GameEvent, "Chaos {EventKey} applied attribute debuff card {CardKey} in session {SessionPK}",
                                def.EventKey, mappedCard.CardKey, session.PK);
                        }
                    }
                }

                try
                {
                    await database.SaveChangesAsync(cancellationToken);
                    break;
                }
                catch (DbUpdateException ex) when (attempt < 5 && IsChaosEventSequenceConflict(ex))
                {
                    foreach (var entry in database.ChangeTracker.Entries()
                        .Where(e => e.State == EntityState.Added && (e.Entity is ChaosEventInstance || e.Entity is RunCardInstance))
                        .ToList())
                    {
                        entry.State = EntityState.Detached;
                    }
                    instance = null;
                    logger.LogInformation(GameEvent, "Chaos trigger sequence conflict for session {SessionPK} (attempt {Attempt}) — retrying", session.PK, attempt);
                }
            }

            // คำนวณ effective attributes หลังสร้าง debuff แล้ว (เหมือน PlayCard) ให้ frontend sync HUD ตอน popup เด้ง
            var attributes = await ComputeEffectiveAttributesAsync(userId.Value, session.PK, cancellationToken);
            var timing = await ComputePoundTimingAsync(userId.Value, attributes, cancellationToken);

            logger.LogInformation(GameEvent, "Triggered chaos event {EventKey} for player {PlayerId} in run {RunId}",
                request.EventKey, userId, runId);

            return Ok(new ChaosEventTriggerResponse(
                InstanceId: instance!.PK,
                EventKey: def.EventKey,
                DisplayName: def.DisplayName,
                Status: instance.Status,
                RespondBy: instance.RespondByDate?.ToString("yyyy-MM-ddTHH:mm:ss.fffZ"),
                Attributes: attributes,
                Timing: timing
            ));
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Error triggering chaos event.");
            return StatusCode(500, new ProblemDetails { Title = "Backend Error", Detail = "Failed to trigger chaos event." });
        }
    }

    // DTO Records สำหรับ Chaos Events
    public sealed record ChaosEventItem(
        Guid InstanceId,
        string EventKey,
        string DisplayName,
        string Status,
        string TriggeredAt,
        string? RespondBy,
        List<string> AllowedActions,
        string ActiveEffects,
        string FailureEffects);
    public sealed record ChaosEventsResponse(List<ChaosEventItem> Events);
    public sealed record ChaosEventRespondRequest(string ActionCode);
    // Attributes = effective attributes ของรันหลัง debuff ถูกสร้าง/ถูกล้างแล้ว (frontend ใช้ sync HUD ได้ทันที ไม่ต้องกะเอง)
    public sealed record ChaosEventRespondResponse(Guid InstanceId, string Result, string ActionCode, string ResolvedAt, List<EffectiveAttributeItem> Attributes, PoundTiming? Timing = null);
    public sealed record ChaosEventTriggerRequest(string EventKey);
    public sealed record ChaosEventTriggerResponse(Guid InstanceId, string EventKey, string DisplayName, string Status, string? RespondBy, List<EffectiveAttributeItem> Attributes, PoundTiming? Timing = null);

    // DTO Records เพิ่มเติมสำหรับ Daily Rewards
    public sealed record DailyRewardItem(int Day, int Coins, bool Claimed, bool Current, string ImageUrl);
    public sealed record DailyRewardsResponse(int Streak, bool ClaimedToday, List<DailyRewardItem> Days);
    public sealed record ClaimDailyRewardResponse(int RewardCoins, int CurrentStreak, int TotalCoins);

     // DTO Records สำหรับ Missions
    public sealed record MissionsResponse(List<MissionItem> Missions);
    public sealed record MissionItem(
        string Id,
        string Title,
        string Description,
        int Progress,
        int Target,
        int RewardCoins,
        bool IsCompleted,
        bool IsClaimed,
        string ImageUrl);
    public sealed record ClaimMissionResponse(
        string MissionId,
        int CoinsAwarded,
        int TotalCoins);

    public sealed record IngredientDetail(
        string ItemKey,
        string DisplayName,
        string Description,
        string ImageUrl,
        string Category,
        int PricePerUnit,
        int MaxQuantity,
        int CurrentQuantity,
        int SortOrder);

    public sealed record MasterIngredientItem(
        string ItemKey,
        string DisplayName,
        string Description,
        string ImageUrl,
        string Category,
        int PricePerUnit,
        int BaseMaxQuantity,
        int MaxQuantityPerLevel,
        int SortOrder);

    public sealed record MasterIngredientsResponse(List<MasterIngredientItem> Items);

    public sealed record InventoryResponse(
        int Energy,
        int MaxEnergy,
        int Diamonds,
        List<IngredientDetail> Ingredients,
        List<CosmeticItem> Cosmetics);

    public sealed record CosmeticItem(
        string Id,
        string Name,
        bool Unlocked,
        string ImageUrl);

     // DTO Records สำหรับ Collection
    public sealed record CollectionItem(string Id, string Name, bool Unlocked, bool IsEquipped, string ImageUrl);
    public sealed record CollectionResponse(List<CollectionItem> Items);
    public sealed record EquipCollectionResponse(string ItemId, bool IsEquipped, string Message);


    // DTO Records สำหรับ Wallet & Transactions
    public sealed record WalletResponse(string CurrencyCode, decimal Balance, decimal AvailableBalance);
    public sealed record WalletTransactionItem(Guid Id, string TransactionType, decimal Amount, decimal BalanceAfter, string Description, string CreatedAt);
    public sealed record WalletTransactionsResponse(List<WalletTransactionItem> Transactions, string? NextCursor);

    // Records สำหรับ Request/Response
    public sealed record RunResponse(
        string RunId, 
        string Status, 
        string StartedAt,
        string StageId = "",
        string StageName = "",
        int ConfigVersion = 1,
        int DurationSeconds = 300,
        decimal TargetSalesAmount = 0,
        int MaxTableCapacity = 0,
        int DeliveryQueueLimit = 0,
        List<EffectiveAttributeItem>? Attributes = null,
        PoundTiming? Timing = null,
        string? BackgroundUrl = null);
    public sealed record FinishRunRequest([Range(0, int.MaxValue)] int Score, int TotalServed, Dictionary<string, int>? IngredientsUsed = null, int TotalFled = 0, int TotalWarnings = 0);
    public sealed record FinishRunResponse(
        string RunId, 
        int Score, 
        int CoinsEarned, 
        int TotalCoins, 
        bool NewBestScore,
        Dictionary<string, int>? ConsumedIngredients = null,
        decimal GrossRevenue = 0,
        decimal NetProfit = 0,
        int EarnedStars = 0,
        bool TargetReached = false,
        int PenaltyScore = 0,
        int EffectiveScore = 0);
    public sealed record LeaderboardItem(int Rank, string PlayerId, string DisplayName, int BestScore, string AvatarUrl);
    public sealed record LeaderboardResponse(List<LeaderboardItem> Leaders, LeaderboardItem Me);
    public sealed record DailyLeaderboardItem(int Rank, string PlayerId, string DisplayName, decimal Score, string AvatarUrl, DateTimeOffset? PlayedAt);
    public sealed record DailyLeaderboardResponse(List<DailyLeaderboardItem> Leaders, DailyLeaderboardItem? Me);
    public sealed record PurchaseResponse(string UpgradeId, int NewLevel, int RemainingCoins, int RemainingDiamonds);

    // DTO Records สำหรับร้าน Cosmetics (GET/POST /api/v1/shop/cosmetics)
    public sealed record CosmeticShopItem(
        string CosmeticKey,
        string DisplayName,
        string? Description,
        string Category,
        string CurrencyCode,
        decimal Price,
        string ImageUrl,
        int SortOrder,
        bool IsLimited,
        DateTimeOffset? LimitedUntil,
        bool Owned,
        bool Equipped,
        bool IsAvailable);

    public sealed record CosmeticsShopResponse(List<CosmeticShopItem> Cosmetics, int Coins, int Diamonds);

    public sealed record PurchaseCosmeticResponse(
        string CosmeticKey,
        string DisplayName,
        string Category,
        string CurrencyCode,
        decimal Price,
        int RemainingCoins,
        int RemainingDiamonds,
        bool Owned,
        bool Equipped);
    public sealed record FullPlayerResponse(
        string Id,
        string? Username,
        string DisplayName,
        int Level,
        int Coins,
        int Diamonds,
        int Energy,
        int MaxEnergy,
        int BestScore,
        int TotalServed,
        Dictionary<string, int> Upgrades,
        string CreatedAt,
        string AvatarUrl,
        int RunsPlayed);

    
    public sealed record ProfileResponse(
        string Id,
        string DisplayName,
        string? Email,
        int Level,
        int Coins,
        int Diamonds,
        int Energy,
        int MaxEnergy,
        int BestScore,
        int TotalServed,
        Dictionary<string, int> Upgrades,
        string CreatedAt,
        int JoinedDays,
        int RunsPlayed,
        string AvatarUrl);

    
    // DTO Records สำหรับ Achievements
    public sealed record AchievementItem(
        string Id,
        string Title,
        string Description,
        int Progress,
        int Target,
        int RewardCoins,
        int RewardDiamonds,
        bool IsCompleted,
        bool IsClaimed,
        string ImageUrl);

    public sealed record AchievementsResponse(List<AchievementItem> Achievements);

    public sealed record ClaimAchievementResponse(
        FullPlayerResponse Player,
        int RewardCoins,
        int RewardDiamonds);

    public sealed record EventItem(string Id, string Title, string Description, string StartsAt, string EndsAt, string ImageUrl);
    public sealed record EventsResponse(List<EventItem> Events);
    public sealed record EventDetailResponse(
        string Id,
        string Title,
        string Description,
        string StartsAt,
        string EndsAt,
        int Progress,
        int Target,
        bool IsCompleted,
        bool IsClaimed,
        string RewardConfig,
        string ImageUrl);

    // DTO Records สำหรับ Modifiers (ความป่วน/การ์ดซาบอตาจ)
    public sealed record ModifierItem(
        string Id,
        string Name,
        string Kind,
        short Tier,
        decimal EnergyCostPct,
        decimal EffectDurationSeconds,
        string CounterActionCode,
        string EffectConfig,
        string? ImageUrl);
    public sealed record ModifiersResponse(List<ModifierItem> Modifiers);

    // DTO Records สำหรับ Stages (พื้นที่ขาย/เวที)
    public sealed record StageConfigItem(
        int ConfigVersion,
        string RulesetKey,
        int DurationSeconds,
        decimal TargetSalesAmount,
        int MaxTableCapacity,
        int DeliveryQueueLimit,
        decimal RawMaterialCostRate,
        string ChaosConfig);
    public sealed record StageItem(
        string Id,
        string Name,
        int SortOrder,
        int RequiredUnlockStars,
        List<StageConfigItem> Configs,
        string Status = "LOCKED",
        bool IsUnlocked = false,
        int BestStars = 0,
        int TotalStars = 0,
        decimal BestNetProfit = 0,
        int PlayerTotalStars = 0,
        string? BackgroundUrl = null);
    public sealed record StagesResponse(List<StageItem> Stages);

    // DTO Records สำหรับ Player Attributes (GET /api/v1/attributes)
    public sealed record PlayerAttributeItem(
        string AttributeKey,
        string DisplayName,
        string? Description,
        string Group,
        string ValueType,
        int Level,
        int MaxLevel,
        decimal Value,
        decimal BaseValue,
        decimal GrowthPerLevel,
        string? ImageUrl,
        // ค่าฐานสำหรับคำนวณราคาเลเวลถัดไปฝั่ง client: cost = ceil(LevelUpCost x Level ปัจจุบัน) — สูตรเดียวกับ POST levelup
        decimal LevelUpCost);

    public sealed record PlayerAttributesResponse(List<PlayerAttributeItem> Attributes);

    // DTO Records สำหรับ Effective Attributes ระหว่าง RUN
    public sealed record EffectiveAttributeItem(
        string AttributeKey,
        string Group,
        decimal Value);

    public sealed record PlayCardResponse(
        string RunId,
        string CardKey,
        string CardName,
        DateTimeOffset? ExpiresAt,
        int EnergyCost,
        int RemainingEnergy,
        List<EffectiveAttributeItem> Attributes,
        PoundTiming? Timing = null);

    // เวลาตำที่คำนวณจากเซิร์ฟเวอร์ (canonical — frontend ใช้ค่า PoundSecondsEffective ตรง ๆ ไม่ต้องแปลงสูตรเอง)
    // pounding_speed มีผลต่อเวลาตำโดยตรงตาม design doc ส่วน cooking_speed ส่งกลับมาเป็นข้อมูลเท่านั้น ไม่ถูกใช้หาค่าเวลาตำ
    public sealed record PoundTiming(
        int PoundSecondsBase,
        decimal PoundingSpeedPercent,
        decimal CookingSpeedPercent,
        decimal SpeedFactor,
        int MortarLevel,
        int MortarReductionSeconds,
        int LevelBonusReductionSeconds,
        int PoundSecondsEffective);

    // GET /api/v1/runs/{runId}/attributes — รีเฟรช effective attributes กลางรัน (การ์ดหมดอายุ / กลับเข้าเกมหลังรีเฟรช)
    public sealed record RunAttributesResponse(
        string RunId,
        List<EffectiveAttributeItem> Attributes,
        PoundTiming? Timing,
        int RemainingEnergy,
        int MaxEnergy);

    public sealed record LevelUpAttributeResponse(
        string AttributeKey,
        int Level,
        int MaxLevel,
        decimal Value,
        int Cost,
        int RemainingCoins);

    // DTO Record สำหรับ Stage Config Detail (GET /api/v1/stages/{stageId}/config)
    // Using shared DTOs from Somtumzing.Backend.Api.Models
    public sealed record StageConfigDetailResponse(
        string StageId,
        string StageName,
        int ConfigVersion,
        int RequiredUnlockStars,
        decimal TargetSalesAmount,
        int DurationSeconds,
        int MaxTableCapacity,
        int DeliveryQueueLimit,
        decimal RawMaterialCostRate,
        string RulesetKey,
        List<string> ActiveChaosMechanics,
        string ChaosConfig,
        int GameType,
        string PlayerStatus = "LOCKED",
        bool IsUnlocked = false,
        int BestStars = 0,
        int TotalStarsEarned = 0,
        decimal BestNetProfit = 0,
        int PlayerTotalStars = 0,
        List<MenuRecipeItem>? MenuRecipes = null,
        string? BackgroundUrl = null);

    // DTO Records สำหรับ Energy Refill
    public sealed record EnergyRefillRequest(
        [Required]
        [RegularExpression("^(diamonds|coins)$", ErrorMessage = "Currency must be 'diamonds' or 'coins'.")]
        string Currency);
    public sealed record EnergyRefillResponse(int Energy, int Diamonds, int Coins);

    // DTO Records สำหรับ Ingredients
    public sealed record UpdateIngredientsRequest(Dictionary<string, int> Ingredients);
    public sealed record BuyIngredientsRequest(List<BuyIngredientRequestItem> Items);
    public sealed record BuyIngredientRequestItem(string ItemKey, int Quantity);
    public sealed record BuyIngredientsResponse(int TotalCost, int RemainingCoins, List<BuyIngredientItem> Items);
    public sealed record BuyIngredientItem(
        string ItemKey,
        int Quantity,
        int PricePerUnit,
        int TotalPrice,
        int PreviousQuantity,
        int NewQuantity);
}
