using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Somtumzing.Backend.Api.Data;
using Somtumzing.Backend.Api.Models;

namespace Somtumzing.Backend.Api.Controllers;

[ApiController]
[Authorize(Roles = "Player")]
[Route("api/v1/missions")]
public sealed class MissionsController(
    GameDbContext database,
    ILogger<MissionsController> logger) : ControllerBase
{
    private static readonly EventId MissionsEvent = new(8001, "PlayerMissionsEvent");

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

    /// <summary>
    /// ดึงรายการภารกิจและความคืบหน้าของผู้เล่นปัจจุบัน
    /// GET /api/v1/missions
    /// </summary>
    [HttpGet]
    [ProducesResponseType(typeof(MissionsResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(StatusCodes.Status500InternalServerError)]
    public async Task<ActionResult<MissionsResponse>> GetMissions(CancellationToken cancellationToken)
    {
        try
        {
            var userId = GetCurrentUserId();
            if (userId == null) return UnauthorizedProblem();

            var user = await database.Users.AsNoTracking().SingleOrDefaultAsync(u => u.Id == userId, cancellationToken);
            if (user is null) return UnauthorizedProblem();
            if (user.IsSuspended) return ForbiddenProblem();

            // 1. ดึงรายการภารกิจของผู้เล่น
            var playerMissions = await database.PlayerMissions
                .Where(m => m.PlayerPK == userId.Value)
                .ToListAsync(cancellationToken);

            // 2. ดึงข้อมูล master missions สำหรับอ้างอิงชื่อ/คำอธิบาย/รางวัลจริง
            var masterMissions = await database.Missions
                .AsNoTracking()
                .Where(m => m.Status == "ACTIVE")
                .ToDictionaryAsync(m => m.MissionKey, cancellationToken);

            // 3. หากผู้เล่นยังไม่มีข้อมูลภารกิจ ให้สร้างจาก master missions ทั้งหมด
            if (playerMissions.Count == 0)
            {
                foreach (var master in masterMissions.Values)
                {
                    database.PlayerMissions.Add(new PlayerMission
                    {
                        PK = Guid.NewGuid(),
                        Code = $"PLM_{Guid.NewGuid():N}".Substring(0, 16),
                        PlayerPK = userId.Value,
                        MissionKey = master.MissionKey,
                        Progress = 0,
                        TargetValue = 10,
                        IsCompleted = false,
                        IsClaimed = false,
                        Status = "ACTIVE",
                        CreatedDate = DateTimeOffset.UtcNow,
                        UpdatedDate = DateTimeOffset.UtcNow
                    });
                }
                await database.SaveChangesAsync(cancellationToken);
                playerMissions = await database.PlayerMissions
                    .Where(m => m.PlayerPK == userId.Value)
                    .ToListAsync(cancellationToken);
            }

            // 4. แมปข้อมูลส่งกลับ (ดึง RewardCoins/Title/Description/ImageUrl จาก master table ถ้ามี)
            var missionItems = playerMissions.Select(m =>
            {
                var rewardCoins = masterMissions.TryGetValue(m.MissionKey, out var master)
                    ? master.RewardCoins
                    : 75;
                var title = masterMissions.TryGetValue(m.MissionKey, out master) && !string.IsNullOrEmpty(master.Title)
                    ? master.Title
                    : GetMissionTitle(m.MissionKey);
                var description = masterMissions.TryGetValue(m.MissionKey, out master) && !string.IsNullOrEmpty(master.Description)
                    ? master.Description
                    : GetMissionDescription(m.MissionKey);
                var imageUrl = masterMissions.TryGetValue(m.MissionKey, out master) && !string.IsNullOrEmpty(master.ImageUrl)
                    ? master.ImageUrl
                    : "/assets/images/missions/default.png";

                return new MissionItem(
                    Id: m.MissionKey,
                    Title: title,
                    Description: description,
                    Progress: m.Progress,
                    Target: m.TargetValue,
                    RewardCoins: rewardCoins,
                    Claimed: m.IsClaimed,
                    ImageUrl: imageUrl);
            }).ToList();

            logger.LogInformation(MissionsEvent, "Missions fetched successfully for player {PlayerId}", userId);

            return Ok(new MissionsResponse(missionItems));
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "An error occurred while fetching player missions.");
            return StatusCode(StatusCodes.Status500InternalServerError, new ProblemDetails
            {
                Type = "https://tools.ietf.org/html/rfc7807",
                Title = "Backend Error",
                Status = StatusCodes.Status500InternalServerError,
                Detail = "An unexpected error occurred while loading missions.",
                Instance = HttpContext.Request.Path
            });
        }
    }

    private static string GetMissionTitle(string missionKey) => missionKey switch
    {
        "serve-10" => "ตำให้ครบสิบ",
        _ => "ภารกิจพิเศษ"
    };

    private static string GetMissionDescription(string missionKey) => missionKey switch
    {
        "serve-10" => "เสิร์ฟออเดอร์ให้ครบ 10 ครก",
        _ => "ทำภารกิจในเกมให้สำเร็จเพื่อรับรางวัล"
    };

    // ==========================================
    // POST /api/v1/missions/{missionId}/claim (Claim Mission Reward)
    // ==========================================
     [HttpPost("{missionId}/claim")]
    [ProducesResponseType(typeof(ClaimMissionResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public async Task<ActionResult<ClaimMissionResponse>> ClaimMissionReward(
        string missionId,
        CancellationToken cancellationToken)
    {
        try
        {
            // ปรับปรุงการดึงและตรวจสอบผู้เล่นจาก Claims โดยตรงอย่างปลอดภัย
            var subject = User.FindFirstValue(ClaimTypes.NameIdentifier) ?? User.FindFirstValue("sub");
            if (!Guid.TryParse(subject, out var playerPk))
            {
                return UnauthorizedProblem();
            }

            var user = await database.Users.SingleOrDefaultAsync(u => u.Id == playerPk, cancellationToken);
            if (user is null) return UnauthorizedProblem();
            if (user.IsSuspended) return ForbiddenProblem();

            // ค้นหาภารกิจของผู้เล่นโดยใช้ playerPk ที่ผ่านการแปลงและตรวจสอบแล้ว
            var mission = await database.PlayerMissions
                .SingleOrDefaultAsync(m => m.PlayerPK == playerPk && m.MissionKey == missionId, cancellationToken);

            if (mission is null)
            {
                return NotFound(new ApiErrorResponse(
                    Code: "NOT_FOUND",
                    Message: "ไม่พบภารกิจ"));
            }

            if (mission.Progress < mission.TargetValue)
            {
                return Conflict(new ApiErrorResponse(
                    Code: "VALIDATION_FAILED",
                    Message: "ยังทำภารกิจไม่ครบ เป้าหมาย: " + mission.TargetValue + " ครั้ง ปัจจุบัน: " + mission.Progress));
            }

            if (mission.IsClaimed)
            {
                return Conflict(new ApiErrorResponse(
                    Code: "MISSION_ALREADY_CLAIMED",
                    Message: "รับรางวัลภารกิจไปแล้ว"));
            }

            // ดึงรางวัลเหรียญจาก master Missions table (ถ้าไม่พบให้ใช้ค่าเริ่มต้น 75)
            var masterMission = await database.Missions
                .AsNoTracking()
                .SingleOrDefaultAsync(m => m.MissionKey == missionId, cancellationToken);
            var rewardCoins = masterMission?.RewardCoins ?? 75;

            var oldCoins = user.Coins;
            user.Coins += rewardCoins;
            await SyncWalletBalanceAsync(playerPk, oldCoins, user.Coins, cancellationToken);
            mission.IsClaimed = true;
            mission.UpdatedDate = DateTimeOffset.UtcNow;

            await database.SaveChangesAsync(cancellationToken);

            logger.LogInformation(MissionsEvent, "Player {PlayerId} claimed reward for mission {MissionId}", playerPk, missionId);

            var updatedPlayer = new PlayerProfileResponse(
                Id: $"p_{user.Id:N}".Substring(0, 12),
                DisplayName: user.DisplayName ?? user.UserName ?? $"ร้านใหม่ #{user.Id.ToString("N").Substring(0, 4).ToUpper()}",
                Coins: user.Coins,
                BestScore: user.BestScore,
                TotalServed: user.TotalServed,
                Upgrades: new Dictionary<string, int>(),
                CreatedAt: user.CreatedAtUtc.ToString("yyyy-MM-ddTHH:mm:ss.fffZ"),
                JoinedDays: Math.Max(1, (int)(DateTimeOffset.UtcNow - user.CreatedAtUtc).TotalDays),
                RunsPlayed: user.RunsPlayed,
                AvatarUrl: user.AvatarUrl ?? "/assets/images/avatars/default.png");

            return Ok(new ClaimMissionResponse(
                Player: updatedPlayer,
                RewardCoins: rewardCoins));
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "An error occurred while claiming mission reward.");
            return StatusCode(StatusCodes.Status500InternalServerError, new ProblemDetails
            {
                Type = "https://tools.ietf.org/html/rfc7807",
                Title = "Backend Error",
                Status = StatusCodes.Status500InternalServerError,
                Detail = "An unexpected error occurred while claiming reward.",
                Instance = HttpContext.Request.Path
            });
        }
    }

    private Guid? GetCurrentUserId()
    {
        var subject = User.FindFirstValue(ClaimTypes.NameIdentifier) ?? User.FindFirstValue("sub");
        return Guid.TryParse(subject, out var userId) ? userId : null;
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

    public sealed record MissionsResponse(List<MissionItem> Missions);

    public sealed record MissionItem(
        string Id,
        string Title,
        string Description,
        int Progress,
        int Target,
        int RewardCoins,
        bool Claimed,
        string ImageUrl);

    public sealed record ApiErrorResponse(
        string Code,
        string Message);

    public sealed record ClaimMissionResponse(
        PlayerProfileResponse Player,
        int RewardCoins);

    public sealed record PlayerProfileResponse(
        string Id,
        string DisplayName,
        int Coins,
        int BestScore,
        int TotalServed,
        Dictionary<string, int> Upgrades,
        string CreatedAt,
        int JoinedDays,
        int RunsPlayed,
        string AvatarUrl);
}