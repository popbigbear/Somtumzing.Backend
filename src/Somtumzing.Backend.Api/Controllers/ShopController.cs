using System.Linq;
using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Somtumzing.Backend.Api.Data;
using Somtumzing.Backend.Api.Models;

namespace Somtumzing.Backend.Api.Controllers;

[ApiController]
[Authorize(Roles = "Player")]
[Route("api/v1/shop")]
public sealed class ShopController(
    GameDbContext database,
    ILogger<ShopController> logger) : ControllerBase
{
    private static readonly EventId UpgradesFetchedEvent = new(3001, "ShopUpgradesFetched");

     /// <summary>
    /// ดึงรายการอัปเกรดร้านค้าของผู้เล่น
    /// GET /api/v1/shop/upgrades
    /// Security Level: Protected — Authorization: Bearer <token>
    /// </summary>
     [HttpGet("upgrades")]
    [ProducesResponseType(typeof(UpgradesResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(StatusCodes.Status500InternalServerError)]
    public async Task<ActionResult<UpgradesResponse>> GetUpgrades(CancellationToken cancellationToken)
    {
        try
        {
            var subject = User.FindFirstValue(ClaimTypes.NameIdentifier) ?? User.FindFirstValue("sub");
            if (string.IsNullOrWhiteSpace(subject) || !Guid.TryParse(subject, out var userId))
            {
                return Unauthorized(new ProblemDetails
                {
                    Type = "https://tools.ietf.org/html/rfc7807",
                    Title = "Unauthorized",
                    Status = StatusCodes.Status401Unauthorized,
                    Detail = "Token is expired or invalid.",
                    Instance = HttpContext.Request.Path
                });
            }

            var user = await database.Users
                .AsNoTracking()
                .SingleOrDefaultAsync(u => u.Id == userId, cancellationToken);

            if (user is null) return UnauthorizedProblem();
            if (user.IsSuspended) return ForbiddenProblem();

            // มืออาชีพ: ใช้ Left Join ระหว่าง Upgrades (Master) และ PlayerUpgrades (ผู้เล่น)
            // เพื่อให้ผู้เล่นเห็นรายการอัปเกรดทั้งหมดในเกม แม้จะยังไม่เคยซื้อเลยก็ตาม (Level = 0)
            var baseQuery = from u in database.Upgrades.AsNoTracking()
                            join pu in database.PlayerUpgrades.AsNoTracking()
                                on new { UpgradePK = u.PK, PlayerPK = userId } equals new { pu.UpgradePK, pu.PlayerPK } into playerUpgrades
                            from pu in playerUpgrades.DefaultIfEmpty() // Left Join
                            where u.Status == "PUBLISHED"
                            select new
                            {
                                u.UpgradeKey,
                                u.DisplayName,
                                u.Description,
                                u.Category,
                                u.Price,
                                u.CoinPrice,
                                u.DiamondPrice,
                                u.MaxLevel,
                                u.ImageUrl,
                                PlayerLevel = pu != null ? pu.Level : 0,
                                IsUnlocked = pu != null && pu.Level > 0
                            };

            var rawUpgrades = await baseQuery.ToListAsync(cancellationToken);

            // Calculate costs array in memory (client-side evaluation)
            var upgrades = rawUpgrades.Select(u =>
            {
                var baseCoinPrice = (int)u.CoinPrice;
                var baseDiamondPrice = (int)u.DiamondPrice;
                var currentLevel = u.PlayerLevel;
                var costs = Enumerable.Range(1, u.MaxLevel).Select(l => new UpgradeCost(
                    Coin: baseCoinPrice * l,
                    Diamond: baseDiamondPrice * l
                )).ToArray();
                return new UpgradeItem(
                    Id: u.UpgradeKey,
                    Name: u.DisplayName,
                    Description: u.Description ?? "อัปเกรดเพิ่มความสามารถร้านค้า",
                    Category: u.Category,
                    Cost: baseCoinPrice * (currentLevel + 1),
                    CoinCost: baseCoinPrice * (currentLevel + 1),
                    DiamondCost: baseDiamondPrice * (currentLevel + 1),
                    Costs: costs,
                    Level: currentLevel,
                    MaxLevel: u.MaxLevel,
                    IsUnlocked: u.IsUnlocked,
                    ImageUrl: u.ImageUrl ?? "/assets/images/upgrades/default.png"
                );
            }).ToList();

            logger.LogInformation(UpgradesFetchedEvent, "Shop upgrades fetched successfully from database for player {PlayerId}", userId);

            return Ok(new UpgradesResponse(upgrades));
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "An error occurred while fetching shop upgrades.");
            return StatusCode(StatusCodes.Status500InternalServerError, new ProblemDetails
            {
                Type = "https://tools.ietf.org/html/rfc7807",
                Title = "Backend Error",
                Status = StatusCodes.Status500InternalServerError,
                Detail = "An unexpected error occurred while loading shop upgrades.",
                Instance = HttpContext.Request.Path
            });
        }
    }

    // POST /api/v1/shop/upgrades/{upgradeKey}/purchase — ซื้ออัปเกรดด้วย COINS หรือ DIAMONDS
    [HttpPost("upgrades/{upgradeKey}/purchase")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public async Task<IActionResult> PurchaseUpgrade(
        string upgradeKey,
        [FromBody] PurchaseUpgradeRequest request,
        CancellationToken cancellationToken)
    {
        try
        {
            var subject = User.FindFirstValue(ClaimTypes.NameIdentifier) ?? User.FindFirstValue("sub");
            if (string.IsNullOrWhiteSpace(subject) || !Guid.TryParse(subject, out var userId))
            {
                return UnauthorizedProblem();
            }

            var user = await database.Users.SingleOrDefaultAsync(u => u.Id == userId, cancellationToken);
            if (user is null) return UnauthorizedProblem();
            if (user.IsSuspended) return ForbiddenProblem();

            var currency = (request.CurrencyCode ?? "COINS").ToUpperInvariant();
            if (currency != "COINS" && currency != "DIAMONDS")
            {
                return BadRequest(new ProblemDetails
                {
                    Type = "https://tools.ietf.org/html/rfc7807",
                    Title = "Bad Request",
                    Status = StatusCodes.Status400BadRequest,
                    Detail = "CurrencyCode must be 'COINS' or 'DIAMONDS'."
                });
            }

            var upgrade = await database.Upgrades
                .SingleOrDefaultAsync(u => u.UpgradeKey == upgradeKey && u.Status == "PUBLISHED", cancellationToken);
            if (upgrade is null)
            {
                return NotFound(new ProblemDetails
                {
                    Type = "https://tools.ietf.org/html/rfc7807",
                    Title = "Upgrade Not Found",
                    Status = StatusCodes.Status404NotFound,
                    Detail = $"ไม่พบอัปเกรด '{upgradeKey}' หรือยังไม่เปิดให้บริการ."
                });
            }

            var existing = await database.PlayerUpgrades
                .SingleOrDefaultAsync(pu => pu.PlayerPK == userId && pu.UpgradePK == upgrade.PK, cancellationToken);

            var currentLevel = existing?.Level ?? 0;
            var nextLevel = currentLevel + 1;
            if (nextLevel > upgrade.MaxLevel)
            {
                return Conflict(new ProblemDetails
                {
                    Type = "https://tools.ietf.org/html/rfc7807",
                    Title = "Max Level Reached",
                    Status = StatusCodes.Status409Conflict,
                    Detail = $"อัปเกรด '{upgradeKey}' ถึงระดับสูงสุดแล้ว (MaxLevel = {upgrade.MaxLevel})"
                });
            }

            var coinPrice = upgrade.CoinPrice * nextLevel;
            var diamondPrice = upgrade.DiamondPrice * nextLevel;

            if (currency == "COINS")
            {
                if (user.Coins < coinPrice)
                {
                    return Conflict(new ProblemDetails
                    {
                        Type = "https://tools.ietf.org/html/rfc7807",
                        Title = "Insufficient Coins",
                        Status = StatusCodes.Status409Conflict,
                        Detail = $"ต้องการ {coinPrice} เหรียญ มีอยู่ {user.Coins} เหรียญ"
                    });
                }
                user.Coins -= (int)coinPrice;
            }
            else
            {
                if (user.Diamonds < diamondPrice)
                {
                    return Conflict(new ProblemDetails
                    {
                        Type = "https://tools.ietf.org/html/rfc7807",
                        Title = "Insufficient Diamonds",
                        Status = StatusCodes.Status409Conflict,
                        Detail = $"ต้องการ {diamondPrice} เพชร มีอยู่ {user.Diamonds} เพชร"
                    });
                }
                user.Diamonds -= (int)diamondPrice;
            }

            if (existing is null)
            {
                database.PlayerUpgrades.Add(new PlayerUpgrade
                {
                    PK = Guid.NewGuid(),
                    Code = $"PUP_{Guid.NewGuid():N}".Substring(0, 16),
                    Status = "ACTIVE",
                    PlayerPK = userId,
                    UpgradePK = upgrade.PK,
                    Level = nextLevel,
                    PurchasedDate = DateTimeOffset.UtcNow
                });
            }
            else
            {
                existing.Level = nextLevel;
                existing.PurchasedDate = DateTimeOffset.UtcNow;
                existing.UpdatedDate = DateTimeOffset.UtcNow;
            }

            user.UpdatedDate = DateTimeOffset.UtcNow;
            await database.SaveChangesAsync(cancellationToken);

            return Ok(new
            {
                UpgradeKey = upgradeKey,
                Level = nextLevel,
                Currency = currency,
                Coins = user.Coins,
                Diamonds = user.Diamonds
            });
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Error purchasing upgrade {UpgradeKey}.", upgradeKey);
            return StatusCode(StatusCodes.Status500InternalServerError, new ProblemDetails
            {
                Type = "https://tools.ietf.org/html/rfc7807",
                Title = "Backend Error",
                Status = StatusCodes.Status500InternalServerError,
                Detail = "Failed to purchase upgrade."
            });
        }
    }

    // POST /api/v1/shop/sabotage-cards/{cardKey}/purchase — ซื้อการ์ดด้วย COINS หรือ DIAMONDS
    [HttpPost("sabotage-cards/{cardKey}/purchase")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public async Task<IActionResult> PurchaseSabotageCard(
        string cardKey,
        [FromBody] PurchaseUpgradeRequest request,
        CancellationToken cancellationToken)
    {
        try
        {
            var subject = User.FindFirstValue(ClaimTypes.NameIdentifier) ?? User.FindFirstValue("sub");
            if (string.IsNullOrWhiteSpace(subject) || !Guid.TryParse(subject, out var userId))
            {
                return UnauthorizedProblem();
            }

            var user = await database.Users.SingleOrDefaultAsync(u => u.Id == userId, cancellationToken);
            if (user is null) return UnauthorizedProblem();
            if (user.IsSuspended) return ForbiddenProblem();

            var currency = (request.CurrencyCode ?? "COINS").ToUpperInvariant();
            if (currency != "COINS" && currency != "DIAMONDS")
            {
                return BadRequest(new ProblemDetails
                {
                    Type = "https://tools.ietf.org/html/rfc7807",
                    Title = "Bad Request",
                    Status = StatusCodes.Status400BadRequest,
                    Detail = "CurrencyCode must be 'COINS' or 'DIAMONDS'."
                });
            }

            var card = await database.SabotageCards
                .SingleOrDefaultAsync(c => c.CardKey == cardKey && c.Status == "ACTIVE", cancellationToken);
            if (card is null)
            {
                return NotFound(new ProblemDetails
                {
                    Type = "https://tools.ietf.org/html/rfc7807",
                    Title = "Card Not Found",
                    Status = StatusCodes.Status404NotFound,
                    Detail = $"ไม่พบการ์ด '{cardKey}' หรือยังไม่เปิดให้บริการ."
                });
            }

            if (currency == "COINS")
            {
                if (user.Coins < card.CoinPrice)
                {
                    return Conflict(new ProblemDetails
                    {
                        Type = "https://tools.ietf.org/html/rfc7807",
                        Title = "Insufficient Coins",
                        Status = StatusCodes.Status409Conflict,
                        Detail = $"ต้องการ {card.CoinPrice} เหรียญ มีอยู่ {user.Coins} เหรียญ"
                    });
                }
                user.Coins -= (int)card.CoinPrice;
            }
            else
            {
                if (user.Diamonds < card.DiamondPrice)
                {
                    return Conflict(new ProblemDetails
                    {
                        Type = "https://tools.ietf.org/html/rfc7807",
                        Title = "Insufficient Diamonds",
                        Status = StatusCodes.Status409Conflict,
                        Detail = $"ต้องการ {card.DiamondPrice} เพชร มีอยู่ {user.Diamonds} เพชร"
                    });
                }
                user.Diamonds -= (int)card.DiamondPrice;
            }

            user.UpdatedDate = DateTimeOffset.UtcNow;
            await database.SaveChangesAsync(cancellationToken);

            return Ok(new
            {
                CardKey = cardKey,
                Currency = currency,
                Coins = user.Coins,
                Diamonds = user.Diamonds
            });
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Error purchasing sabotage card {CardKey}.", cardKey);
            return StatusCode(StatusCodes.Status500InternalServerError, new ProblemDetails
            {
                Type = "https://tools.ietf.org/html/rfc7807",
                Title = "Backend Error",
                Status = StatusCodes.Status500InternalServerError,
                Detail = "Failed to purchase card."
            });
        }
    }

    // เพิ่ม Helper Methods สำหรับ Error Responses ตามมาตรฐาน RFC 7807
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

    public sealed record UpgradeCost(int Coin, int Diamond);

    public sealed record UpgradesResponse(List<UpgradeItem> Upgrades);

    public sealed record UpgradeItem(
        string Id,
        string Name,
        string Description,
        string Category,
        int Cost,
        int CoinCost,
        int DiamondCost,
        UpgradeCost[] Costs,
        int Level,
        int MaxLevel,
        bool IsUnlocked,
        string ImageUrl);

    public sealed record PurchaseUpgradeRequest(string? CurrencyCode);
}