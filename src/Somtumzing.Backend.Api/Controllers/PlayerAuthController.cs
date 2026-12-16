using System.ComponentModel.DataAnnotations;
using System.Security.Claims;
using System.Security.Cryptography;
using System.Text.RegularExpressions;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.EntityFrameworkCore;
using Microsoft.AspNetCore.WebUtilities;
using Somtumzing.Backend.Api.Data;
using Somtumzing.Backend.Api.Models;
using Somtumzing.Backend.Api.Services;

namespace Somtumzing.Backend.Api.Controllers;

[ApiController]
[Route("api/v1/auth")]
public sealed class PlayerAuthController(
    GameDbContext database,
    UserManager<ApplicationUser> userManager,
    AccessTokenService accessTokens,
    IAuditLogWriter auditLogWriter,
    ILogger<PlayerAuthController> logger) : ControllerBase
{
    private static readonly EventId PlayerLoginEvent = new(1001, "PlayerLogin");
    private static readonly EventId PlayerTokenRefreshEvent = new(1002, "PlayerTokenRefresh");
    private static readonly EventId PlayerLogoutEvent = new(1003, "PlayerLogout");
    private static readonly EventId PlayerTokenRefreshRejectedEvent = new(1004, "PlayerTokenRefreshRejected");


    // เพิ่ม EventId สำหรับ Player Profile เพื่อแก้ปัญหา error CS0103
    private static readonly EventId PlayerProfileEvent = new(1005, "PlayerProfileEvent");

    // รูปโปรไฟล์ที่ผู้เล่นเลือกได้ (ตรงกับ AVATAR_OPTIONS ฝั่ง frontend) — เก็บ key ลง AvatarUrl ใน DB, "default" = ล้างกลับรูปเริ่มต้น
    private static readonly HashSet<string> AllowedAvatarKeys = new(StringComparer.OrdinalIgnoreCase)
    {
        "profile-01", "profile-02", "profile-03", "profile-04", "profile-05", "profile-06",
        "profile-07", "profile-08", "profile-09", "profile-10", "profile-11", "profile-12",
    };

    [HttpPost("createGuest")]
    [EnableRateLimiting("guest-bootstrap")]
    public async Task<ActionResult<AuthSessionResponse>> CreateGuest(CancellationToken cancellationToken)
    {

        var now = DateTimeOffset.UtcNow;

        var userId = Guid.NewGuid();



        var user = new ApplicationUser

        {

            Id = userId,

            UserName = $"guest-{Guid.NewGuid():N}",

            DisplayName = $"ร้านใหม่ #{Guid.NewGuid():N}".Substring(0, 4).ToUpper(),

            CreatedAtUtc = now,

            SecurityStamp = Guid.NewGuid().ToString("D"),

            ConcurrencyStamp = Guid.NewGuid().ToString("D"),

        };


        // แฮชรหัสผ่านให้เรียบร้อยก่อน Add เข้า DbContext เพื่อให้บันทึกในรอบเดียวจบ (Single Round-trip)

        var password = WebEncoders.Base64UrlEncode(RandomNumberGenerator.GetBytes(48)) + "aA1!";

        var passwordHasher = new PasswordHasher<ApplicationUser>();

        user.PasswordHash = passwordHasher.HashPassword(user, password);


        // เพิ่ม User เข้า DbSet

        database.Users.Add(user);


        // สร้าง Refresh Token รอไว้เลยเพื่อบันทึกพร้อมกันใน Transaction เดียว

        var refresh = RefreshTokenFactory.Create(userId, now);

        database.RefreshTokens.Add(refresh.Entity);


        // บันทึกครั้งเดียวจบ (Atomic Operation) ป้องกันการกระตุ้น Trigger ซ้ำซ้อน

        await database.SaveChangesAsync(cancellationToken);


        // กำหนด Role หลังจากบันทึกตัว User ลงฐานข้อมูลเรียบร้อยแล้ว (UserManager จำเป็นต้องใช้ User ที่มีสถานะ Attached/Persisted)

        var roleResult = await userManager.AddToRoleAsync(user, "Player");

        EnsureSucceeded(roleResult, "assigning the player role");


        await auditLogWriter.WriteAsync(

            "PlayerLogin",

            "Information",

            "GuestCreated",

            cancellationToken,

            actorUserId: user.Id,

            actorUsername: user.UserName,

            targetType: "Player",

            targetId: user.Id.ToString("D"));


        logger.LogInformation(

            PlayerLoginEvent,

            "Player authentication completed. {EventType} {PlayerId} {Outcome}",

            "PlayerLogin",

            user.Id,

            "GuestCreated");


        return Ok(new AuthSessionResponse(

            user.Id,

            accessTokens.CreatePlayerToken(user, now),

            refresh.PlainText,

            now.AddMinutes(15),

            refresh.Entity.ExpiresAtUtc));

    }

    // ==========================================
    // Guest Login Endpoint (Updated with DeviceId tracking & RFC 7807 Error format)
    // ==========================================
    [HttpPost("guest")]
    [EnableRateLimiting("guest-bootstrap")]
    public async Task<ActionResult<GuestAuthResponse>> GuestLogin(
        [FromBody] GuestLoginRequest request,
        CancellationToken cancellationToken)
    {
        if (!ModelState.IsValid)
        {
            return ValidationProblem(new ValidationProblemDetails(ModelState)
            {
                Type = "https://tools.ietf.org/html/rfc7807",
                Title = "Bad Request",
                Status = StatusCodes.Status400BadRequest,
                Detail = "Request parameters are invalid."
            });
        }

        try
        {
            var now = DateTimeOffset.UtcNow;
            var guestUserName = $"guest-{request.DeviceId}";

            // 1. ค้นหาผู้เล่นเดิมจาก DeviceId
            var existingUser = await database.Users
                .SingleOrDefaultAsync(u => u.UserName == guestUserName, cancellationToken);

            ApplicationUser user;
            if (existingUser is not null)
            {
                if (existingUser.IsSuspended)
                {
                    return StatusCode(StatusCodes.Status403Forbidden, new ProblemDetails
                    {
                        Type = "https://tools.ietf.org/html/rfc7807",
                        Title = "Forbidden",
                        Status = StatusCodes.Status403Forbidden,
                        Detail = "Account is suspended."
                    });
                }
                user = existingUser;

                 // ตรวจสอบและกำหนด SecurityStamp หากของเดิมใน DB เป็นค่าว่าง (ป้องกัน Error "Player security stamp is not initialized")
                if (string.IsNullOrEmpty(user.SecurityStamp))
                {
                    user.SecurityStamp = Guid.NewGuid().ToString("D");
                    user.ConcurrencyStamp = Guid.NewGuid().ToString("D");
                    await database.SaveChangesAsync(cancellationToken);
        }
    }


            else
            {
                // 2. สร้างผู้เล่นใหม่โดยกำหนดค่าทั้งหมดครั้งเดียวจบ แล้วสั่ง SaveChangesAsync ครั้งเดียวเพื่อไม่ให้ Trigger ทำงานซ้ำซ้อน
                var defaultDisplayName = $"ร้านใหม่ #{Guid.NewGuid():N}".Substring(0, 4).ToUpper();
                user = new ApplicationUser
                {
                    Id = Guid.NewGuid(),
                    UserName = guestUserName,
                    DisplayName = defaultDisplayName,
                    SecurityStamp = Guid.NewGuid().ToString("D"),
                    ConcurrencyStamp = Guid.NewGuid().ToString("D"),
                    Coins = 100, // ค่าเริ่มต้น
                    Energy = 10,
                    BestScore = 0,
                    TotalServed = 0,
                    CreatedAtUtc = now
                };

                var password = WebEncoders.Base64UrlEncode(RandomNumberGenerator.GetBytes(48)) + "aA1!";
                var passwordHasher = new PasswordHasher<ApplicationUser>();
                user.PasswordHash = passwordHasher.HashPassword(user, password);

                // บันทึกครั้งเดียวจบ ไม่มีการ UPDATE ซ้ำซ้อน
                database.Users.Add(user);
                await database.SaveChangesAsync(cancellationToken);

                await userManager.AddToRoleAsync(user, "Player");
            }

            var accessToken = accessTokens.CreatePlayerToken(user, now);
            var refresh = RefreshTokenFactory.Create(user.Id, now);
            database.RefreshTokens.Add(refresh.Entity);
            await database.SaveChangesAsync(cancellationToken);

            logger.LogInformation(
                PlayerLoginEvent,
                "Guest login completed for device {DeviceId} on platform {Platform}",
                request.DeviceId,
                request.Platform);

            // Check if user has accepted policy (required for all users)
            if (user.PolicyAcceptedAt == null)
            {
                return Ok(new GuestAuthResponse(
                    Token: accessToken,
                    Player: new PlayerResponse(
                        Id: $"p_{user.Id:N}".Substring(0, 12),
                        Username: user.UserName,
                        DisplayName: user.DisplayName ?? user.UserName ?? "ผู้เล่นใหม่",
                        Level: user.Level,
                        Coins: user.Coins,
                        Diamonds: user.Diamonds,
                        BestScore: user.BestScore,
                        TotalServed: user.TotalServed,
                        Upgrades: await database.GetPlayerUpgradeLevelsAsync(user.Id, cancellationToken),
                        CreatedAt: user.CreatedAtUtc.ToString("yyyy-MM-ddTHH:mm:ss.fffZ"),
                        AvatarUrl: user.AvatarUrl ?? "/assets/images/avatars/default.png"),
                    RequiresPolicyAcceptance: true));
            }

            return Ok(new GuestAuthResponse(
                Token: accessToken,
                Player: new PlayerResponse(
                    Id: $"p_{user.Id:N}".Substring(0, 12),
                    Username: user.UserName,
                    DisplayName: user.DisplayName ?? user.UserName ?? "ผู้เล่นใหม่",
                    Level: user.Level,
                    Coins: user.Coins,
                    Diamonds: user.Diamonds,
                    BestScore: user.BestScore,
                    TotalServed: user.TotalServed,
                    Upgrades: await database.GetPlayerUpgradeLevelsAsync(user.Id, cancellationToken),
                    CreatedAt: user.CreatedAtUtc.ToString("yyyy-MM-ddTHH:mm:ss.fffZ"),
                    AvatarUrl: user.AvatarUrl ?? "/assets/images/avatars/default.png"),
                RequiresPolicyAcceptance: false));
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "An error occurred during guest login.");
            return StatusCode(StatusCodes.Status500InternalServerError, new ProblemDetails
            {
                Type = "https://tools.ietf.org/html/rfc7807",
                Title = "Backend Error",
                Status = StatusCodes.Status500InternalServerError,
                Detail = ex.Message
            });
        }
    }




    // ==========================================
    // POST /api/v1/auth/accept-policy (Record policy acceptance)
    // ==========================================
    [HttpPost("accept-policy")]
    [EnableRateLimiting("guest-bootstrap")]
    public async Task<ActionResult<PolicyAcceptanceResponse>> AcceptPolicy(
        [FromBody] AcceptPolicyRequest request,
        CancellationToken cancellationToken)
    {
        if (!ModelState.IsValid)
        {
            return ValidationProblem(new ValidationProblemDetails(ModelState)
            {
                Type = "https://tools.ietf.org/html/rfc7807",
                Title = "Bad Request",
                Status = StatusCodes.Status400BadRequest,
                Detail = "Policy version is required."
            });
        }

        try
        {
            var userId = GetCurrentUserId();
            if (userId == null) return UnauthorizedProblem();

            var user = await database.Users.SingleOrDefaultAsync(u => u.Id == userId, cancellationToken);
            if (user is null) return UnauthorizedProblem();

            // Get the latest published policy version
            var latestPolicy = await database.Policies
                .Where(p => p.PolicyKey == "TERMS_OF_SERVICE" && p.Status == "PUBLISHED" && p.EffectiveFromUtc <= DateTimeOffset.UtcNow)
                .OrderByDescending(p => p.Version)
                .FirstOrDefaultAsync(cancellationToken);

            var policyVersion = latestPolicy?.Version ?? request.PolicyVersion ?? "1.0";

            user.PolicyAcceptedAt = DateTimeOffset.UtcNow;
            user.PolicyVersion = policyVersion;
            if (!string.IsNullOrWhiteSpace(request.DeviceId))
            {
                user.DeviceId = request.DeviceId;
            }
            user.UpdatedDate = DateTimeOffset.UtcNow;

            await database.SaveChangesAsync(cancellationToken);

            await auditLogWriter.WriteAsync(
                "PlayerPolicyAcceptance",
                "Information",
                "PolicyAccepted",
                cancellationToken,
                actorUserId: user.Id,
                actorUsername: user.UserName,
                targetType: "Player",
                targetId: user.Id.ToString("D"),
                details: $"Policy version: {policyVersion}");

            logger.LogInformation("Player {PlayerId} accepted policy version {Version}", user.Id, policyVersion);

            return Ok(new PolicyAcceptanceResponse(
                Success: true,
                PolicyVersion: policyVersion,
                AcceptedAt: user.PolicyAcceptedAt.Value));
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Error recording policy acceptance.");
            return StatusCode(StatusCodes.Status500InternalServerError, new ProblemDetails
            {
                Type = "https://tools.ietf.org/html/rfc7807",
                Title = "Backend Error",
                Status = StatusCodes.Status500InternalServerError,
                Detail = "Failed to record policy acceptance."
            });
        }
    }

    public sealed record AcceptPolicyRequest(string PolicyVersion, string? DeviceId = null);

    public sealed record PolicyAcceptanceResponse(bool Success, string PolicyVersion, DateTimeOffset AcceptedAt);

    [HttpPost("refresh")]
    public async Task<ActionResult<AuthSessionResponse>> Refresh(
        [FromBody] RefreshRequest request,
        CancellationToken cancellationToken)
    {
        if (!ModelState.IsValid)
        {
            return ValidationProblem(new ValidationProblemDetails(ModelState)
            {
                Type = "https://tools.ietf.org/html/rfc7807",
                Title = "Bad Request",
                Status = StatusCodes.Status400BadRequest,
                Detail = "Refresh token must be between 64 and 128 characters."
            });
        }

        var now = DateTimeOffset.UtcNow;
        await using var transaction = await database.Database.BeginTransactionAsync(cancellationToken);

        var tokenHash = RefreshTokenFactory.Hash(request.RefreshToken);
        var token = await database.RefreshTokens
            .Include(refreshToken => refreshToken.User)
            .SingleOrDefaultAsync(
                refreshToken => refreshToken.TokenHash == tokenHash,
                cancellationToken);

        if (token is null || token.RevokedAtUtc is not null || token.ExpiresAtUtc <= now)
        {
            await auditLogWriter.WriteAsync(
                "PlayerTokenRefreshRejected",
                "Warning",
                "InvalidOrExpired",
                cancellationToken);
            await transaction.CommitAsync(cancellationToken);

            logger.LogWarning(
                PlayerTokenRefreshRejectedEvent,
                "Player refresh was rejected. {EventType} {Outcome}",
                "PlayerTokenRefreshRejected",
                "InvalidOrExpired");

            // ส่งคืน Error 401 ตามมาตรฐาน RFC 7807
            return Unauthorized(new ProblemDetails
            {
                Type = "https://tools.ietf.org/html/rfc7807",
                Title = "Unauthorized",
                Status = StatusCodes.Status401Unauthorized,
                Detail = "Refresh token is invalid, revoked, or expired. Please login again."
            });
        }

        if (token.User.IsSuspended)
        {
            await auditLogWriter.WriteAsync(
                "PlayerTokenRefreshRejected",
                "Warning",
                "AccountSuspended",
                cancellationToken,
                actorUserId: token.UserId,
                actorUsername: token.User.UserName,
                targetType: "Player",
                targetId: token.UserId.ToString("D"));
            await transaction.CommitAsync(cancellationToken);

            logger.LogWarning(
                PlayerTokenRefreshRejectedEvent,
                "Player refresh was rejected. {EventType} {PlayerId} {Outcome}",
                "PlayerTokenRefreshRejected",
                token.UserId,
                "AccountSuspended");

            // ส่งคืน Error 403 ตามมาตรฐาน RFC 7807
            return StatusCode(StatusCodes.Status403Forbidden, new ProblemDetails
            {
                Type = "https://tools.ietf.org/html/rfc7807",
                Title = "Forbidden",
                Status = StatusCodes.Status403Forbidden,
                Detail = "Account is suspended."
            });
        }

        token.RevokedAtUtc = now;
        token.Status = "REVOKED";
        var next = RefreshTokenFactory.Create(token.UserId, now);
        token.ReplacedByTokenId = next.Entity.Id;
        database.RefreshTokens.Add(next.Entity);

        try
        {
            await auditLogWriter.WriteAsync(
                "PlayerTokenRefresh",
                "Information",
                "Succeeded",
                cancellationToken,
                actorUserId: token.UserId,
                actorUsername: token.User.UserName,
                targetType: "Player",
                targetId: token.UserId.ToString("D"));
            await transaction.CommitAsync(cancellationToken);
        }
        catch (DbUpdateConcurrencyException)
        {
            await transaction.RollbackAsync(cancellationToken);
            logger.LogWarning(
                PlayerTokenRefreshRejectedEvent,
                "Concurrent player refresh was rejected. {EventType} {Outcome}",
                "PlayerTokenRefreshRejected",
                "ConcurrentUse");

            return Conflict(new ProblemDetails
            {
                Type = "https://tools.ietf.org/html/rfc7807",
                Title = "Conflict",
                Status = StatusCodes.Status409Conflict,
                Detail = "Concurrent refresh token usage detected."
            });
        }

        logger.LogInformation(
            PlayerTokenRefreshEvent,
            "Player refresh completed. {EventType} {PlayerId} {Outcome}",
            "PlayerTokenRefresh",
            token.UserId,
            "Succeeded");

        return Ok(new AuthSessionResponse(
            token.UserId,
            accessTokens.CreatePlayerToken(token.User, now),
            next.PlainText,
            now.AddMinutes(15),
            next.Entity.ExpiresAtUtc));
    }

    [Authorize(Roles = "Player")]
    [HttpPost("logout")]
    public async Task<IActionResult> Logout(
        [FromBody] RefreshRequest request,
        CancellationToken cancellationToken)
    {
        if (!ModelState.IsValid)
        {
            return ValidationProblem(new ValidationProblemDetails(ModelState)
            {
                Type = "https://tools.ietf.org/html/rfc7807",
                Title = "Bad Request",
                Status = StatusCodes.Status400BadRequest,
                Detail = "Refresh token is required and must be valid."
            });
        }

        var subject = User.FindFirstValue(ClaimTypes.NameIdentifier) ?? User.FindFirstValue("sub");
        if (string.IsNullOrWhiteSpace(subject) || !Guid.TryParse(subject, out var userId))
        {
            return Unauthorized(new ProblemDetails
            {
                Type = "https://tools.ietf.org/html/rfc7807",
                Title = "Unauthorized",
                Status = StatusCodes.Status401Unauthorized,
                Detail = "Token is expired or invalid."
            });
        }

        var hash = RefreshTokenFactory.Hash(request.RefreshToken);
        var token = await database.RefreshTokens.SingleOrDefaultAsync(
            refreshToken => refreshToken.TokenHash == hash && refreshToken.UserId == userId,
            cancellationToken);

        if (token is null || token.RevokedAtUtc is not null)
        {
            // หากไม่พบโทเค็นหรือถูกเพิกถอนไปแล้ว ให้ตอบกลับ 200 OK ตามหลัก Idempotency เพื่อความปลอดภัย
            return Ok();
        }

        token.RevokedAtUtc = DateTimeOffset.UtcNow;
        token.Status = "REVOKED";

        try
        {
            await database.SaveChangesAsync(cancellationToken);
            await auditLogWriter.WriteAsync(
                "PlayerLogout",
                "Information",
                "Succeeded",
                cancellationToken,
                actorUserId: userId,
                actorUsername: User.Identity?.Name,
                targetType: "Player",
                targetId: userId.ToString("D"));
        }
        catch (DbUpdateConcurrencyException)
        {
            logger.LogWarning(
                PlayerLogoutEvent,
                "Concurrent player logout was ignored. {EventType} {PlayerId} {Outcome}",
                "PlayerLogout",
                userId,
                "AlreadyRevoked");
            return Ok();
        }

        logger.LogInformation(
            PlayerLogoutEvent,
            "Player logged out. {EventType} {PlayerId} {Outcome}",
            "PlayerLogout",
            userId,
            "Succeeded");

        return Ok();
    }

    // ==========================================
    // POST /api/v1/auth/register (Upgrade guest to member)
    // ==========================================
    [HttpPost("register")]
    [EnableRateLimiting("guest-bootstrap")]
    public async Task<ActionResult<MemberAuthResponse>> RegisterMember(
        [FromBody] RegisterMemberRequest request,
        CancellationToken cancellationToken)
    {
        if (!ModelState.IsValid)
        {
            return ValidationProblem(new ValidationProblemDetails(ModelState)
            {
                Type = "https://tools.ietf.org/html/rfc7807",
                Title = "Bad Request",
                Status = StatusCodes.Status400BadRequest,
                Detail = "Email, PIN, and display name are required."
            });
        }

        try
        {
            var now = DateTimeOffset.UtcNow;

            // Check if email already exists
            var existingUser = await database.Users
                .SingleOrDefaultAsync(u => u.Email == request.Email, cancellationToken);
            if (existingUser is not null)
            {
                return Conflict(new ProblemDetails
                {
                    Type = "https://tools.ietf.org/html/rfc7807",
                    Title = "Conflict",
                    Status = StatusCodes.Status409Conflict,
                    Detail = "Email is already registered."
                });
            }

            // Find guest user by the provided guest token/Id
            var guestUserId = GetCurrentUserId();
            if (guestUserId == null)
                return UnauthorizedProblem();

            var user = await database.Users
                .SingleOrDefaultAsync(u => u.Id == guestUserId, cancellationToken);
            if (user is null)
                return UnauthorizedProblem();

            if (user.IsMember)
                return Conflict(new ProblemDetails
                {
                    Type = "https://tools.ietf.org/html/rfc7807",
                    Title = "Conflict",
                    Status = StatusCodes.Status409Conflict,
                    Detail = "Account is already a member."
                });

            // Require policy acceptance before registration
            if (user.PolicyAcceptedAt == null)
            {
                return BadRequest(new ProblemDetails
                {
                    Type = "https://tools.ietf.org/html/rfc7807",
                    Title = "Policy Acceptance Required",
                    Status = StatusCodes.Status400BadRequest,
                    Detail = "ต้องยอมรับข้อตกลงการใช้งานก่อนสมัครสมาชิก"
                });
            }

            // Hash PIN
            var pinHasher = new PasswordHasher<ApplicationUser>();
            user.PinHash = pinHasher.HashPassword(user, request.Pin);
            user.IsMember = true;
            user.Email = request.Email;
            user.UserName = request.Email;
            user.DisplayName = request.DisplayName;
            user.UpdatedDate = now;

            await database.SaveChangesAsync(cancellationToken);

            // 🔔 Add default welcome notifications for new member
            await AddDefaultNotificationsAsync(user.Id, new[] { "NOTIF_WELCOME", "NOTIF_TIP" }, cancellationToken);

            await auditLogWriter.WriteAsync(
                "PlayerRegister",
                "Information",
                "GuestUpgradedToMember",
                cancellationToken,
                actorUserId: user.Id,
                actorUsername: user.UserName,
                targetType: "Player",
                targetId: user.Id.ToString("D"));

            logger.LogInformation(PlayerLoginEvent,
                "Guest upgraded to member. PlayerId: {PlayerId}, Email: {Email}",
                user.Id, user.Email);

            var accessToken = accessTokens.CreatePlayerToken(user, now);
            var refresh = RefreshTokenFactory.Create(user.Id, now);
            database.RefreshTokens.Add(refresh.Entity);
            await database.SaveChangesAsync(cancellationToken);

            return Ok(new MemberAuthResponse(
                Token: accessToken,
                RefreshToken: refresh.PlainText,
                Player: new PlayerResponse(
                    Id: $"p_{user.Id:N}".Substring(0, 12),
                    Username: user.UserName,
                    DisplayName: user.DisplayName ?? user.UserName ?? "สมาชิกใหม่",
                    Level: user.Level,
                    Coins: user.Coins,
                    Diamonds: user.Diamonds,
                    BestScore: user.BestScore,
                    TotalServed: user.TotalServed,
                    Upgrades: await database.GetPlayerUpgradeLevelsAsync(user.Id, cancellationToken),
                    CreatedAt: user.CreatedAtUtc.ToString("yyyy-MM-ddTHH:mm:ss.fffZ"),
                    AvatarUrl: user.AvatarUrl ?? "/assets/images/avatars/default.png"
                )));
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Error during member registration.");
            return StatusCode(500, new ProblemDetails
            {
                Title = "Backend Error",
                Detail = "Registration failed."
            });
        }
    }

    // ==========================================
    // POST /api/v1/auth/login (Member login with email + PIN)
    // ==========================================
    [HttpPost("login")]
    [EnableRateLimiting("guest-bootstrap")]
    public async Task<ActionResult<MemberAuthResponse>> MemberLogin(
        [FromBody] MemberLoginRequest request,
        CancellationToken cancellationToken)
    {
        if (!ModelState.IsValid)
        {
            return ValidationProblem(new ValidationProblemDetails(ModelState)
            {
                Type = "https://tools.ietf.org/html/rfc7807",
                Title = "Bad Request",
                Status = StatusCodes.Status400BadRequest,
                Detail = "Email and PIN are required."
            });
        }

        try
        {
            var now = DateTimeOffset.UtcNow;

            var user = await database.Users
                .SingleOrDefaultAsync(u => u.Email == request.Email, cancellationToken);

            if (user is null || !user.IsMember || string.IsNullOrEmpty(user.PinHash))
            {
                return Unauthorized(new ProblemDetails
                {
                    Type = "https://tools.ietf.org/html/rfc7807",
                    Title = "Unauthorized",
                    Status = StatusCodes.Status401Unauthorized,
                    Detail = "Invalid email or PIN."
                });
            }

            if (user.IsSuspended)
            {
                return StatusCode(StatusCodes.Status403Forbidden, new ProblemDetails
                {
                    Title = "Forbidden",
                    Detail = "Account is suspended."
                });
            }

            // Verify PIN
            var pinHasher = new PasswordHasher<ApplicationUser>();
            var result = pinHasher.VerifyHashedPassword(user, user.PinHash, request.Pin);
            if (result == PasswordVerificationResult.Failed)
            {
                return Unauthorized(new ProblemDetails
                {
                    Type = "https://tools.ietf.org/html/rfc7807",
                    Title = "Unauthorized",
                    Status = StatusCodes.Status401Unauthorized,
                    Detail = "Invalid email or PIN."
                });
            }

            var accessToken = accessTokens.CreatePlayerToken(user, now);
            var refresh = RefreshTokenFactory.Create(user.Id, now);
            database.RefreshTokens.Add(refresh.Entity);
            await database.SaveChangesAsync(cancellationToken);

            logger.LogInformation(PlayerLoginEvent,
                "Member login. PlayerId: {PlayerId}, Email: {Email}",
                user.Id, user.Email);

            return Ok(new MemberAuthResponse(
                Token: accessToken,
                RefreshToken: refresh.PlainText,
                Player: new PlayerResponse(
                    Id: $"p_{user.Id:N}".Substring(0, 12),
                    Username: user.UserName,
                    DisplayName: user.DisplayName ?? user.UserName ?? "สมาชิก",
                    Level: user.Level,
                    Coins: user.Coins,
                    Diamonds: user.Diamonds,
                    BestScore: user.BestScore,
                    TotalServed: user.TotalServed,
                    Upgrades: await database.GetPlayerUpgradeLevelsAsync(user.Id, cancellationToken),
                    CreatedAt: user.CreatedAtUtc.ToString("yyyy-MM-ddTHH:mm:ss.fffZ"),
                    AvatarUrl: user.AvatarUrl ?? "/assets/images/avatars/default.png"
                )));
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Error during member login.");
            return StatusCode(500, new ProblemDetails
            {
                Title = "Backend Error",
                Detail = "Login failed."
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
    [Authorize(Roles = "Player")]
    [HttpPatch("me")]
    public async Task<ActionResult<PlayerResponse>> UpdateDisplayName(
        [FromBody] UpdateDisplayNameRequest request,
        CancellationToken cancellationToken)
    {
        if (request.DisplayName is null && request.Email is null && request.Pin is null && request.AvatarKey is null)
        {
            return ValidationProblem(new ValidationProblemDetails(ModelState)
            {
                Type = "https://tools.ietf.org/html/rfc7807",
                Title = "Bad Request",
                Status = StatusCodes.Status400BadRequest,
                Detail = "ต้องระบุชื่อร้าน อีเมล PIN หรือรูปโปรไฟล์อย่างน้อยหนึ่งรายการ"
            });
        }

        var subject = User.FindFirstValue(ClaimTypes.NameIdentifier) ?? User.FindFirstValue("sub");
        if (string.IsNullOrWhiteSpace(subject) || !Guid.TryParse(subject, out var userId))
        {
            return Unauthorized(new ProblemDetails
            {
                Type = "https://tools.ietf.org/html/rfc7807",
                Title = "Unauthorized",
                Status = StatusCodes.Status401Unauthorized,
                Detail = "Token is expired or invalid."
            });
        }

        logger.LogInformation("UpdateDisplayName request for {UserId}: DisplayName={DisplayName}, Email={Email}, PinProvided={PinProvided}", userId, request.DisplayName, request.Email, request.Pin != null);

        var user = await database.Users.SingleOrDefaultAsync(u => u.Id == userId, cancellationToken);
        if (user is null)
        {
            return Unauthorized(new ProblemDetails
            {
                Type = "https://tools.ietf.org/html/rfc7807",
                Title = "Unauthorized",
                Status = StatusCodes.Status401Unauthorized,
                Detail = "Player not found."
            });
        }

        if (user.IsSuspended)
        {
            return StatusCode(StatusCodes.Status403Forbidden, new ProblemDetails
            {
                Type = "https://tools.ietf.org/html/rfc7807",
                Title = "Forbidden",
                Status = StatusCodes.Status403Forbidden,
                Detail = "Account is suspended."
            });
        }

        bool changed = false;

        if (request.DisplayName is not null)
        {
            var trimmedName = request.DisplayName.Trim();
            if (trimmedName.Length < 2 || trimmedName.Length > 24)
            {
                return ValidationProblem(new ValidationProblemDetails(ModelState)
                {
                    Type = "https://tools.ietf.org/html/rfc7807",
                    Title = "Bad Request",
                    Status = StatusCodes.Status400BadRequest,
                    Detail = "ชื่อร้านต้องมีความยาว 2–24 ตัวอักษร"
                });
            }
            user.DisplayName = trimmedName;
            changed = true;
        }

        // รูปโปรไฟล์ที่ผู้เล่นเลือกเอง: รับเฉพาะ key ใน allowlist (ตรงกับรูปในโฟลเดอร์ profiles ฝั่ง frontend) — "default" = ล้างกลับรูปเริ่มต้น
        if (request.AvatarKey is not null)
        {
            var avatarKey = request.AvatarKey.Trim();
            if (string.Equals(avatarKey, "default", StringComparison.OrdinalIgnoreCase))
            {
                user.AvatarUrl = null;
                changed = true;
            }
            else if (AllowedAvatarKeys.Contains(avatarKey))
            {
                user.AvatarUrl = avatarKey.ToLowerInvariant();
                changed = true;
            }
            else
            {
                return ValidationProblem(new ValidationProblemDetails(ModelState)
                {
                    Type = "https://tools.ietf.org/html/rfc7807",
                    Title = "Bad Request",
                    Status = StatusCodes.Status400BadRequest,
                    Detail = "รูปโปรไฟล์ไม่ถูกต้อง"
                });
            }
        }

        if (!string.IsNullOrWhiteSpace(request.Email))
        {
            // Require policy acceptance before binding email
            if (user.PolicyAcceptedAt == null)
            {
                return BadRequest(new ProblemDetails
                {
                    Type = "https://tools.ietf.org/html/rfc7807",
                    Title = "Policy Acceptance Required",
                    Status = StatusCodes.Status400BadRequest,
                    Detail = "ต้องยอมรับข้อตกลงการใช้งานก่อนผูกอีเมล"
                });
            }
            var trimmedEmail = request.Email.Trim();
            if (!new EmailAddressAttribute().IsValid(trimmedEmail))
            {
                return ValidationProblem(new ValidationProblemDetails(ModelState)
                {
                    Type = "https://tools.ietf.org/html/rfc7807",
                    Title = "Bad Request",
                    Status = StatusCodes.Status400BadRequest,
                    Detail = "รูปแบบอีเมลไม่ถูกต้อง"
                });
            }
            
            // ตรวจสอบ Email ซ้ำ
            var emailTaken = await database.Users.AnyAsync(u => u.Id != userId && u.Email == trimmedEmail, cancellationToken);
            if (emailTaken)
            {
                return Conflict(new ProblemDetails
                {
                    Type = "https://tools.ietf.org/html/rfc7807",
                    Title = "Conflict",
                    Status = StatusCodes.Status409Conflict,
                    Detail = "อีเมลนี้ถูกใช้งานแล้ว"
                });
            }

                // อัปเดต UserName เฉพาะเมื่อ Email เปลี่ยนจริง และตรวจสอบ UserName uniqueness
                if (!string.Equals(user.Email, trimmedEmail, StringComparison.OrdinalIgnoreCase))
                {
                    var userNameTaken = await database.Users.AnyAsync(u => u.Id != userId && u.UserName == trimmedEmail, cancellationToken);
                    if (userNameTaken)
                    {
                        return Conflict(new ProblemDetails
                        {
                            Type = "https://tools.ietf.org/html/rfc7807",
                            Title = "Conflict",
                            Status = StatusCodes.Status409Conflict,
                            Detail = "ชื่อผู้ใช้นี้ถูกใช้งานแล้ว"
                        });
                    }
                    var wasNotMember = !user.IsMember;
                    logger.LogInformation("Updating user {UserId}: setting Email={Email}, UserName={UserName} (was {OldUserName})", userId, trimmedEmail, trimmedEmail, user.UserName);
                    user.Email = trimmedEmail;
                    user.UserName = trimmedEmail;
                    user.IsMember = true;
                    changed = true;
                    
                    // 🔔 Add member notifications when email is first bound
                    if (wasNotMember)
                    {
                        await AddDefaultNotificationsAsync(user.Id, new[] { "NOTIF_REWARD", "NOTIF_EVENT", "NOTIF_UPGRADE" }, cancellationToken);
                    }
                }
            else
            {
                logger.LogInformation("Email unchanged for user {UserId}, skipping UserName update", userId);
            }
        }

        if (request.Pin is not null)
        {
            if (!Regex.IsMatch(request.Pin, @"^\d{4,6}$"))
            {
                return ValidationProblem(new ValidationProblemDetails(ModelState)
                {
                    Type = "https://tools.ietf.org/html/rfc7807",
                    Title = "Bad Request",
                    Status = StatusCodes.Status400BadRequest,
                    Detail = "PIN ต้องเป็นตัวเลข 4–6 หลักเท่านั้น"
                });
            }
            var pinHasher = new PasswordHasher<ApplicationUser>();
            user.PinHash = pinHasher.HashPassword(user, request.Pin);
            changed = true;
        }

        if (!changed)
        {
            logger.LogInformation("No changes made for user {UserId}, returning current profile", userId);
            return Ok(await BuildPlayerResponseAsync(user, cancellationToken));
        }

        // ต้องใช้ userManager.UpdateAsync เฉพาะเมื่อมีการเปลี่ยน Email หรือ Pin (ต้องการ Identity validation)
        // สำหรับ DisplayName เท่านั้น ให้ใช้ EF Core SaveChangesAsync โดยตรงเพื่อหลีกเลี่ยง UserName uniqueness check
        bool needsIdentityUpdate = !string.IsNullOrWhiteSpace(request.Email) || !string.IsNullOrWhiteSpace(request.Pin);
        
        if (needsIdentityUpdate)
        {
            logger.LogInformation("Before userManager.UpdateAsync for {UserId}: UserName={UserName}, Email={Email}, IsMember={IsMember}", userId, user.UserName, user.Email, user.IsMember);

            var updateResult = await userManager.UpdateAsync(user);
            logger.LogInformation("userManager.UpdateAsync result for {UserId}: Succeeded={Succeeded}", userId, updateResult.Succeeded);
            if (!updateResult.Succeeded)
            {
                var errors = string.Join("; ", updateResult.Errors.Select(e => $"{e.Code}: {e.Description}"));
                logger.LogError("userManager.UpdateAsync failed for {UserId}: {Errors}", userId, errors);
                return StatusCode(StatusCodes.Status500InternalServerError, new ProblemDetails
                {
                    Type = "https://tools.ietf.org/html/rfc7807",
                    Title = "Internal Server Error",
                    Status = StatusCodes.Status500InternalServerError,
                    Detail = "Failed to update profile."
                });
            }
        }

        logger.LogInformation("Saving database changes for {UserId}", userId);
        await database.SaveChangesAsync(cancellationToken);
        logger.LogInformation("Database changes saved successfully for {UserId}", userId);

        logger.LogInformation("Building player response for {UserId}", userId);
        var response = await BuildPlayerResponseAsync(user, cancellationToken);
        logger.LogInformation("Player response built successfully for {UserId}", userId);
        
        return Ok(response);
    }

    private async Task<PlayerResponse> BuildPlayerResponseAsync(ApplicationUser user, CancellationToken cancellationToken)
    {
        return new PlayerResponse(
            Id: $"p_{user.Id:N}".Substring(0, 12),
            Username: user.UserName,
            DisplayName: user.DisplayName ?? user.UserName ?? "ผู้เล่นใหม่",
            Level: user.Level,
            Coins: user.Coins,
            Diamonds: user.Diamonds,
            BestScore: user.BestScore,
            TotalServed: user.TotalServed,
            Upgrades: await database.GetPlayerUpgradeLevelsAsync(user.Id, cancellationToken),
            CreatedAt: user.CreatedAtUtc.ToString("yyyy-MM-ddTHH:mm:ss.fffZ"),
            AvatarUrl: user.AvatarUrl ?? "/assets/images/avatars/default.png"
        );
    }

    // เพิ่ม Helper Methods สำหรับจัดการ Error 401 และ 403 ภายในคลาสนี้
    private ObjectResult ForbiddenProblem() => StatusCode(StatusCodes.Status403Forbidden, new ProblemDetails
    {
        Type = "https://tools.ietf.org/html/rfc7807",
        Title = "Forbidden",
        Status = StatusCodes.Status403Forbidden,
        Detail = "Account is suspended."
    });



    private static void EnsureSucceeded(IdentityResult result, string operation)
    {
        if (!result.Succeeded)
        {
            var errors = string.Join("; ", result.Errors.Select(error => error.Code));
            throw new InvalidOperationException($"Identity failed while {operation}: {errors}");
        }
    }

    /// <summary>
    /// เพิ่มการแจ้งเตือนเริ่มต้นให้ผู้เล่น (หลีกเลี่ยงซ้ำซ้อนด้วย Code)
    /// </summary>
    private async Task AddDefaultNotificationsAsync(Guid playerId, string[] notificationCodes, CancellationToken cancellationToken)
    {
        var now = DateTimeOffset.UtcNow;
        
        foreach (var code in notificationCodes)
        {
            // ตรวจสอบว่ามี notification นี้อยู่แล้วหรือไม่
            var exists = await database.Notifications
                .AnyAsync(n => n.PlayerPK == playerId && n.Code == code, cancellationToken);
            
            if (exists) continue;

            var (title, description, kind) = GetNotificationContent(code);
            
            var notification = new Notification
            {
                PK = Guid.NewGuid(),
                Code = code,
                Status = "ACTIVE",
                PlayerPK = playerId,
                Title = title,
                Description = description,
                Kind = kind,
                Read = false,
                CreatedDate = now,
                UpdatedDate = now
            };
            database.Notifications.Add(notification);
        }
        
        await database.SaveChangesAsync(cancellationToken);
    }

    private static (string Title, string Description, string Kind) GetNotificationContent(string code)
    {
        return code switch
        {
            "NOTIF_WELCOME" => ("ยินดีต้อนรับสู่ Somtumzing!", "ขอบคุณที่สมัครสมาชิก เริ่มต้นการผจญภัยทำส้มตำของคุณวันนี้เลย", "welcome"),
            "NOTIF_TIP" => ("เคล็ดลับสำหรับมือใหม่", "ลองอัปเกรดครกทองเหลือง (Brass Mortar) เพื่อโขลกได้เร็วขึ้น!", "tip"),
            "NOTIF_REWARD" => ("รางวัลพิเศษสำหรับสมาชิก", "ผูกอีเมลสำเร็จ! รับเหรียญและไดมอนด์ฟรีทุกวัน", "reward"),
            "NOTIF_EVENT" => ("อีเวนต์พิเศษสำหรับสมาชิก", "เข้าร่วมอีเวนต์รายสัปดาห์เพื่อรับรางวัลใหญ่", "event"),
            "NOTIF_UPGRADE" => ("แนะนำการอัปเกรด", "ลองอัปเกรด Turbo Wheels เพื่อเพิ่มความเร็วการโขลก", "upgrade"),
            _ => ("การแจ้งเตือน", "มีข้อความใหม่สำหรับคุณ", "info")
        };
    }

    public sealed record AuthSessionResponse(
       Guid PlayerId,
       string AccessToken,
       string RefreshToken,
       DateTimeOffset AccessTokenExpiresAtUtc,
       DateTimeOffset RefreshTokenExpiresAtUtc);

    public sealed record PlayerProfileResponse(
        Guid Id,
        string? Username,
        DateTimeOffset CreatedAtUtc,
        string AvatarUrl);
    public sealed record GuestLoginRequest(
        [Required]
        [StringLength(128, MinimumLength = 8)]
        string DeviceId,
        [Required]
        [RegularExpression("^(web|ios|android)$", ErrorMessage = "Platform must be 'web', 'ios', or 'android'.")]
        string Platform);

    public sealed record GuestAuthResponse(
       string Token,
       PlayerResponse Player,
       bool RequiresPolicyAcceptance);

    public sealed record PlayerResponse(
        string Id,
        string? Username,
        string DisplayName,
        int Level,
        int Coins,
        int Diamonds,
        int BestScore,
        int TotalServed,
        Dictionary<string, int> Upgrades,
        string CreatedAt,
        string AvatarUrl);

    public sealed record UpdateDisplayNameRequest(
        string? DisplayName = null,
        string? Email = null,
        string? Pin = null,
        string? AvatarKey = null);

    public sealed class RefreshRequest
    {
        [Required]
        [StringLength(128, MinimumLength = 64)]
        public string RefreshToken { get; init; } = string.Empty;
    }

    public sealed record ProfileResponse(
        string Id,
        string DisplayName,
        string? Email,
        int Coins,
        int BestScore,
        int TotalServed,
        Dictionary<string, int> Upgrades,
        string CreatedAt,
        int JoinedDays,
        int RunsPlayed,
        string AvatarUrl);

    public sealed record RegisterMemberRequest(
        [Required]
        [EmailAddress]
        string Email,
        [Required]
        [RegularExpression(@"^\d{4,6}$", ErrorMessage = "PIN must be 4-6 digits.")]
        string Pin,
        [Required]
        [StringLength(24, MinimumLength = 2, ErrorMessage = "Display name must be between 2 and 24 characters.")]
        string DisplayName);

    public sealed record MemberLoginRequest(
        [Required]
        [EmailAddress]
        string Email,
        [Required]
        [RegularExpression(@"^\d{4,6}$", ErrorMessage = "PIN must be 4-6 digits.")]
        string Pin,
        string? DeviceId = null);

    public sealed record MemberAuthResponse(
        string Token,
        string RefreshToken,
        PlayerResponse Player);
}