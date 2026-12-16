using System.ComponentModel.DataAnnotations;
using System.Security.Claims;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;
using Somtumzing.Backend.Api.Data;
using Somtumzing.Backend.Api.Models;
using Somtumzing.Backend.Api.Services;

namespace Somtumzing.Backend.Api.Pages.Admin;

public sealed class NotificationsModel(
    GameDbContext database,
    IAuditLogWriter auditLogWriter) : PageModel
{
    private static readonly string[] AllowedKinds = ["system", "announcement", "event", "reward", "update", "game"];
    private static readonly string[] AllowedAudiences = ["ALL", "GUEST", "MEMBER"];

    [BindProperty]
    public BroadcastInput Input { get; set; } = new();

    public int TotalPlayers { get; private set; }
    public int GuestPlayers { get; private set; }
    public int MemberPlayers { get; private set; }
    public IReadOnlyList<CampaignRow> Campaigns { get; private set; } = [];

    public async Task OnGetAsync(CancellationToken cancellationToken)
    {
        await LoadPageDataAsync(cancellationToken);
    }

    public async Task<IActionResult> OnPostSendAsync(CancellationToken cancellationToken)
    {
        Input.Title = Input.Title.Trim();
        Input.Description = Input.Description.Trim();

        if (Input.Title.Length == 0)
        {
            ModelState.AddModelError(nameof(Input.Title), "กรุณากรอกหัวข้อแจ้งเตือน");
        }
        else if (Input.Title.Length > 256)
        {
            ModelState.AddModelError(nameof(Input.Title), "หัวข้อต้องไม่เกิน 256 ตัวอักษร");
        }

        if (Input.Description.Length == 0)
        {
            ModelState.AddModelError(nameof(Input.Description), "กรุณากรอกเนื้อความแจ้งเตือน");
        }
        else if (Input.Description.Length > 1024)
        {
            ModelState.AddModelError(nameof(Input.Description), "เนื้อความต้องไม่เกิน 1024 ตัวอักษร");
        }

        if (!AllowedKinds.Contains(Input.Kind))
        {
            ModelState.AddModelError(nameof(Input.Kind), "ประเภทแจ้งเตือนไม่ถูกต้อง");
        }

        if (!AllowedAudiences.Contains(Input.Audience))
        {
            ModelState.AddModelError(nameof(Input.Audience), "กลุ่มผู้รับไม่ถูกต้อง");
        }

        if (Input.MinLevel is < 1 or > 10000)
        {
            ModelState.AddModelError(nameof(Input.MinLevel), "เลเวลต่ำสุดต้องไม่น้อยกว่า 1");
        }

        if (Input.MaxLevel is < 1 or > 10000)
        {
            ModelState.AddModelError(nameof(Input.MaxLevel), "เลเวลสูงสุดต้องไม่น้อยกว่า 1");
        }

        if (Input.MinLevel is { } min && Input.MaxLevel is { } max && max < min)
        {
            ModelState.AddModelError(nameof(Input.MaxLevel), "เลเวลสูงสุดต้องไม่น้อยกว่าเลเวลต่ำสุด");
        }

        DateTimeOffset? scheduledAtUtc = null;
        if (Input.ScheduleMode == "scheduled")
        {
            if (Input.ScheduledAt is null)
            {
                ModelState.AddModelError(nameof(Input.ScheduledAt), "กรุณากำหนดวันเวลาแจ้งเตือน");
            }
            else
            {
                // ช่อง datetime-local ถูกตีความเป็นเวลา UTC ตามป้ายกำกับในฟอร์ม
                scheduledAtUtc = new DateTimeOffset(DateTime.SpecifyKind(Input.ScheduledAt.Value, DateTimeKind.Utc));
                if (scheduledAtUtc.Value <= DateTimeOffset.UtcNow)
                {
                    ModelState.AddModelError(nameof(Input.ScheduledAt), "วันเวลาแจ้งเตือนต้องอยู่ในอนาคต (เวลา UTC)");
                }
            }
        }
        else if (Input.ScheduleMode != "now")
        {
            ModelState.AddModelError(nameof(Input.ScheduleMode), "รูปแบบการส่งไม่ถูกต้อง");
        }

        if (!ModelState.IsValid)
        {
            await LoadPageDataAsync(cancellationToken);
            return Page();
        }

        if (!Guid.TryParse(User.FindFirstValue(ClaimTypes.NameIdentifier), out var adminId))
        {
            return Forbid();
        }

        var playerRoleId = await database.Roles
            .Where(role => role.Name == "Player")
            .Select(role => (Guid?)role.Id)
            .SingleOrDefaultAsync(cancellationToken);
        if (playerRoleId is null)
        {
            throw new InvalidOperationException("The Player role has not been initialized.");
        }

        // เลเวลของผู้เล่นคำนวณจาก TotalServed (Level = TotalServed / 20 + 1, เป็น get-only ไม่ลง DB)
        // แปลงเงื่อนไขเลเวลเป็นช่วง TotalServed เพื่อให้ EF แปลเป็น SQL ได้:
        //   Level >= min  <=>  TotalServed >= (min - 1) * 20
        //   Level <= max  <=>  TotalServed <  max * 20
        var recipientQuery = database.Users
            .AsNoTracking()
            .Where(user => !user.IsSuspended
                && database.UserRoles.Any(userRole =>
                    userRole.UserId == user.Id && userRole.RoleId == playerRoleId.Value));

        if (Input.Audience == "GUEST")
        {
            recipientQuery = recipientQuery.Where(user => !user.IsMember);
        }
        else if (Input.Audience == "MEMBER")
        {
            recipientQuery = recipientQuery.Where(user => user.IsMember);
        }

        if (Input.MinLevel is { } minLevel)
        {
            var minServed = (minLevel - 1) * 20;
            recipientQuery = recipientQuery.Where(user => user.TotalServed >= minServed);
        }

        if (Input.MaxLevel is { } maxLevel)
        {
            var maxServedExclusive = maxLevel * 20;
            recipientQuery = recipientQuery.Where(user => user.TotalServed < maxServedExclusive);
        }

        var recipientIds = await recipientQuery
            .OrderBy(user => user.Id)
            .Select(user => user.Id)
            .ToListAsync(cancellationToken);

        if (recipientIds.Count == 0)
        {
            ModelState.AddModelError(nameof(Input.Audience), "ไม่พบผู้เล่นที่ตรงกับเงื่อนไขนี้ จึงยังส่งแจ้งเตือนไม่ได้");
            await LoadPageDataAsync(cancellationToken);
            return Page();
        }

        var now = DateTimeOffset.UtcNow;
        var campaignId = Guid.NewGuid();

        await using var transaction = await database.Database.BeginTransactionAsync(cancellationToken);

        foreach (var recipientId in recipientIds)
        {
            database.Notifications.Add(new Notification
            {
                PK = Guid.NewGuid(),
                Code = $"NTF-{Guid.NewGuid():N}",
                Status = "ACTIVE",
                PlayerPK = recipientId,
                Title = Input.Title,
                Description = Input.Description,
                Kind = Input.Kind,
                Read = false,
                ScheduledAtUtc = scheduledAtUtc,
                TargetAudience = Input.Audience,
                MinLevel = Input.MinLevel,
                MaxLevel = Input.MaxLevel,
                CampaignId = campaignId,
                CreatedBy = adminId,
                UpdatedBy = adminId,
                CreatedDate = now,
                UpdatedDate = now
            });
        }

        await database.SaveChangesAsync(cancellationToken);

        var outcome = scheduledAtUtc is null ? "NotificationBroadcastSent" : "NotificationBroadcastScheduled";
        await auditLogWriter.WriteAsync(
            "AdminAction",
            "Information",
            outcome,
            cancellationToken,
            actorUserId: adminId,
            actorUsername: User.Identity?.Name,
            targetType: "NotificationCampaign",
            targetId: campaignId.ToString("D"),
            details: new
            {
                Action = outcome,
                Input.Title,
                Input.Kind,
                Input.Audience,
                Input.MinLevel,
                Input.MaxLevel,
                RecipientCount = recipientIds.Count,
                ScheduledAtUtc = scheduledAtUtc
            });
        await transaction.CommitAsync(cancellationToken);

        TempData["StatusMessage"] = scheduledAtUtc is null
            ? $"ส่งแจ้งเตือน \"{Input.Title}\" ถึง {recipientIds.Count} ผู้เล่นแล้ว"
            : $"ตั้งเวลาแจ้งเตือน \"{Input.Title}\" ถึง {recipientIds.Count} ผู้เล่น ในวันที่ {scheduledAtUtc.Value:yyyy-MM-dd HH:mm} UTC";
        return RedirectToPage("/Admin/Notifications");
    }

    public async Task<IActionResult> OnPostCancelCampaignAsync(Guid campaignId, CancellationToken cancellationToken)
    {
        if (!Guid.TryParse(User.FindFirstValue(ClaimTypes.NameIdentifier), out var adminId))
        {
            return Forbid();
        }

        var now = DateTimeOffset.UtcNow;
        await using var transaction = await database.Database.BeginTransactionAsync(cancellationToken);

        var futureRows = await database.Notifications
            .Where(n => n.CampaignId == campaignId && n.ScheduledAtUtc != null && n.ScheduledAtUtc > now)
            .ToListAsync(cancellationToken);

        if (futureRows.Count == 0)
        {
            await transaction.RollbackAsync(cancellationToken);
            TempData["StatusMessage"] = "ไม่พบรายการแจ้งเตือนที่ตั้งเวลาในอนาคตของแคมเปญนี้ (อาจถูกส่งไปแล้ว)";
            return RedirectToPage("/Admin/Notifications");
        }

        database.Notifications.RemoveRange(futureRows);
        await database.SaveChangesAsync(cancellationToken);

        await auditLogWriter.WriteAsync(
            "AdminAction",
            "Information",
            "NotificationBroadcastCancelled",
            cancellationToken,
            actorUserId: adminId,
            actorUsername: User.Identity?.Name,
            targetType: "NotificationCampaign",
            targetId: campaignId.ToString("D"),
            details: new { Action = "NotificationBroadcastCancelled", CancelledCount = futureRows.Count });
        await transaction.CommitAsync(cancellationToken);

        TempData["StatusMessage"] = $"ยกเลิกแจ้งเตือนที่ตั้งเวลาไว้แล้ว จำนวน {futureRows.Count} รายการ";
        return RedirectToPage("/Admin/Notifications");
    }

    private async Task LoadPageDataAsync(CancellationToken cancellationToken)
    {
        var playerRoleId = await database.Roles
            .Where(role => role.Name == "Player")
            .Select(role => (Guid?)role.Id)
            .SingleOrDefaultAsync(cancellationToken);
        if (playerRoleId is null)
        {
            throw new InvalidOperationException("The Player role has not been initialized.");
        }

        var playerQuery = database.Users
            .AsNoTracking()
            .Where(user => !user.IsSuspended
                && database.UserRoles.Any(userRole =>
                    userRole.UserId == user.Id && userRole.RoleId == playerRoleId.Value));

        TotalPlayers = await playerQuery.CountAsync(cancellationToken);
        GuestPlayers = await playerQuery.CountAsync(user => !user.IsMember, cancellationToken);
        MemberPlayers = await playerQuery.CountAsync(user => user.IsMember, cancellationToken);

        // ประวัติแคมเปญ: ดึงแถวล่าสุดมาจัดกลุ่มในหน่วยความจำ (จำกัดปริมาณเพื่อความปลอดภัย)
        var recentRows = await database.Notifications
            .AsNoTracking()
            .Where(n => n.CampaignId != null)
            .OrderByDescending(n => n.CreatedDate)
            .Take(1000)
            .Select(n => new CampaignNotificationRow(
                n.CampaignId!.Value, n.Title, n.Kind, n.TargetAudience, n.MinLevel, n.MaxLevel,
                n.ScheduledAtUtc, n.CreatedDate, n.Read))
            .ToListAsync(cancellationToken);

        Campaigns = recentRows
            .GroupBy(row => row.CampaignId)
            .Select(group => new CampaignRow(
                group.Key,
                group.First().Title,
                group.First().Kind,
                group.First().TargetAudience,
                group.First().MinLevel,
                group.First().MaxLevel,
                group.First().ScheduledAtUtc,
                group.Min(row => row.CreatedDate),
                group.Count(),
                group.Count(row => row.Read)))
            .OrderByDescending(campaign => campaign.CreatedDate)
            .Take(20)
            .ToList();
    }

    public sealed record CampaignRow(
        Guid CampaignId,
        string Title,
        string Kind,
        string? TargetAudience,
        int? MinLevel,
        int? MaxLevel,
        DateTimeOffset? ScheduledAtUtc,
        DateTimeOffset CreatedDate,
        int RecipientCount,
        int ReadCount);

    private sealed record CampaignNotificationRow(
        Guid CampaignId,
        string Title,
        string Kind,
        string? TargetAudience,
        int? MinLevel,
        int? MaxLevel,
        DateTimeOffset? ScheduledAtUtc,
        DateTimeOffset CreatedDate,
        bool Read);

    public sealed class BroadcastInput
    {
        [Required]
        [StringLength(256)]
        public string Title { get; set; } = string.Empty;

        [Required]
        [StringLength(1024)]
        public string Description { get; set; } = string.Empty;

        public string Kind { get; set; } = "system";
        public string Audience { get; set; } = "ALL";
        public int? MinLevel { get; set; }
        public int? MaxLevel { get; set; }
        public string ScheduleMode { get; set; } = "now";
        public DateTime? ScheduledAt { get; set; }
    }
}
