using Microsoft.AspNetCore.Identity;

namespace Somtumzing.Backend.Api.Models;

public sealed class ApplicationUser : IdentityUser<Guid>
{
    public string? Code { get; set; }
    public DateTimeOffset CreatedAtUtc { get; set; } = DateTimeOffset.UtcNow;
    public DateTimeOffset CreatedDate { get; set; }
    public Guid? CreatedBy { get; set; }
    public DateTimeOffset UpdatedDate { get; set; }
    public Guid? UpdatedBy { get; set; }
    public string Status { get; set; } = "ACTIVE";
    public bool IsSuspended { get; set; }
    public DateTimeOffset? SuspendedAtUtc { get; set; }
    public Guid? SuspendedByAdminId { get; set; }
    public string? SuspensionReason { get; set; }
    
    // เพิ่มฟิลด์ DisplayName สำหรับแสดงผลในเกมโดยเฉพาะ (แยกจาก UserName)
    public string? DisplayName { get; set; }

    // เพิ่มฟิลด์ใหม่สำหรับเก็บข้อมูลจริงของผู้เล่น
    public int Coins { get; set; } = 100;
    public int Diamonds { get; set; } = 30;
    public int Energy { get; set; } = 10;
    public int BestScore { get; set; } = 0;
    public int TotalServed { get; set; } = 0;

    // Player level derived from total served customers: floor(totalServed / 20) + 1
    // (get-only, excluded from EF Core mapping by convention)
    public int Level => TotalServed / 20 + 1;

    public int RunsPlayed { get; set; } = 0;

    // Max energy สัมพันธ์กับ level: Level 1 = 10, Level 2 = 11, ...
    public int MaxEnergy => 10 + (Level - 1);

    // Member registration fields
    public string? PinHash { get; set; }
    public bool IsMember { get; set; } = false;

    public ICollection<RefreshToken> RefreshTokens { get; } = new List<RefreshToken>();

    // Avatar/Profile image URL
    public string? AvatarUrl { get; set; }

    // Energy recovery tracking
    public DateTimeOffset? LastEnergyRecoveryAt { get; set; }

    // Policy acceptance tracking
    public DateTimeOffset? PolicyAcceptedAt { get; set; }
    public string? PolicyVersion { get; set; }
    public string? DeviceId { get; set; }
}
