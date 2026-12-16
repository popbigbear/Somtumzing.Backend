using System.ComponentModel.DataAnnotations;
using System.Security.Claims;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;
using Somtumzing.Backend.Api.Data;
using Somtumzing.Backend.Api.Models;
using Somtumzing.Backend.Api.Services;

namespace Somtumzing.Backend.Api.Pages.Admin;

public sealed class PoliciesModel(
    GameDbContext database,
    IAuditLogWriter auditLogWriter) : PageModel
{
    private static readonly string[] AllowedStatuses = ["DRAFT", "PUBLISHED", "RETIRED"];

    [BindProperty(SupportsGet = true)]
    public Guid? EditId { get; set; }

    [BindProperty]
    public PolicyInput Input { get; set; } = new();

    public IReadOnlyList<PolicyRow> Policies { get; private set; } = [];
    public bool IsEditing => Input.Id is { } id && id != Guid.Empty;

    public async Task OnGetAsync(CancellationToken cancellationToken)
    {
        await LoadPoliciesAsync(cancellationToken);

        if (EditId is { } editId && editId != Guid.Empty)
        {
            var policy = Policies.FirstOrDefault(row => row.Id == editId);
            if (policy is not null)
            {
                Input = new PolicyInput
                {
                    Id = policy.Id,
                    PolicyKey = policy.PolicyKey,
                    Title = policy.Title,
                    Version = policy.Version,
                    Content = policy.Content,
                    EffectiveFrom = policy.EffectiveFromUtc.UtcDateTime,
                    EffectiveTo = policy.EffectiveToUtc?.UtcDateTime,
                    SortOrder = policy.SortOrder,
                    Status = policy.Status
                };
            }
        }
    }

    public async Task<IActionResult> OnPostSaveAsync(CancellationToken cancellationToken)
    {
        Input.PolicyKey = Input.PolicyKey.Trim();
        Input.Title = Input.Title.Trim();
        Input.Version = Input.Version.Trim();
        Input.Content = Input.Content.Trim();

        if (Input.PolicyKey.Length == 0)
        {
            ModelState.AddModelError(nameof(Input.PolicyKey), "กรุณากรอกรหัสเอกสาร (Policy Key)");
        }

        if (Input.Title.Length == 0)
        {
            ModelState.AddModelError(nameof(Input.Title), "กรุณากรอกชื่อเอกสาร");
        }

        if (Input.Version.Length == 0)
        {
            ModelState.AddModelError(nameof(Input.Version), "กรุณากรอกเวอร์ชันเอกสาร");
        }

        if (Input.Content.Length == 0)
        {
            ModelState.AddModelError(nameof(Input.Content), "กรุณากรอกเนื้อความเอกสาร");
        }

        if (Input.EffectiveFrom is null)
        {
            ModelState.AddModelError(nameof(Input.EffectiveFrom), "กรุณากำหนดวันที่เริ่มแสดงผล");
        }

        if (!AllowedStatuses.Contains(Input.Status))
        {
            ModelState.AddModelError(nameof(Input.Status), "สถานะไม่ถูกต้อง");
        }

        DateTimeOffset? effectiveFromUtc = Input.EffectiveFrom is { } from
            ? new DateTimeOffset(DateTime.SpecifyKind(from, DateTimeKind.Utc))
            : null;
        DateTimeOffset? effectiveToUtc = Input.EffectiveTo is { } to
            ? new DateTimeOffset(DateTime.SpecifyKind(to, DateTimeKind.Utc))
            : null;

        if (effectiveFromUtc is { } fromUtc && effectiveToUtc is { } toUtc && toUtc < fromUtc)
        {
            ModelState.AddModelError(nameof(Input.EffectiveTo), "วันที่สิ้นสุดต้องไม่ก่อนวันที่เริ่มแสดงผล");
        }

        if (!ModelState.IsValid)
        {
            await LoadPoliciesAsync(cancellationToken);
            return Page();
        }

        if (!Guid.TryParse(User.FindFirstValue(ClaimTypes.NameIdentifier), out var adminId))
        {
            return Forbid();
        }

        var editingId = Input.Id is { } id && id != Guid.Empty ? id : (Guid?)null;

        var duplicate = await database.Policies.AnyAsync(
            policy => policy.PolicyKey == Input.PolicyKey
                && policy.Version == Input.Version
                && (editingId == null || policy.PK != editingId.Value),
            cancellationToken);
        if (duplicate)
        {
            ModelState.AddModelError(nameof(Input.Version), $"รหัสเอกสาร '{Input.PolicyKey}' เวอร์ชัน {Input.Version} มีอยู่แล้ว");
            await LoadPoliciesAsync(cancellationToken);
            return Page();
        }

        var now = DateTimeOffset.UtcNow;
        await using var transaction = await database.Database.BeginTransactionAsync(cancellationToken);

        PolicyDocument policy;
        string outcome;
        if (editingId is { } targetId)
        {
            var existing = await database.Policies.SingleOrDefaultAsync(p => p.PK == targetId, cancellationToken);
            if (existing is null)
            {
                await transaction.RollbackAsync(cancellationToken);
                TempData["StatusMessage"] = "ไม่พบเอกสารนโยบายที่ต้องการแก้ไข";
                return RedirectToPage("/Admin/Policies");
            }

            policy = existing;
            outcome = "PolicyUpdated";
        }
        else
        {
            policy = new PolicyDocument
            {
                PK = Guid.NewGuid(),
                Code = $"POL-{Guid.NewGuid():N}",
                CreatedBy = adminId,
                CreatedDate = now
            };
            database.Policies.Add(policy);
            outcome = "PolicyCreated";
        }

        policy.PolicyKey = Input.PolicyKey;
        policy.Title = Input.Title;
        policy.Version = Input.Version;
        policy.Content = Input.Content;
        policy.EffectiveFromUtc = effectiveFromUtc!.Value;
        policy.EffectiveToUtc = effectiveToUtc;
        policy.SortOrder = Input.SortOrder;
        policy.Status = Input.Status;
        policy.PublishedDate = Input.Status == "PUBLISHED"
            ? policy.PublishedDate ?? now
            : null;
        policy.UpdatedBy = adminId;
        policy.UpdatedDate = now;

        await database.SaveChangesAsync(cancellationToken);

        await auditLogWriter.WriteAsync(
            "AdminAction",
            "Information",
            outcome,
            cancellationToken,
            actorUserId: adminId,
            actorUsername: User.Identity?.Name,
            targetType: "Policy",
            targetId: policy.PK.ToString("D"),
            details: new
            {
                Action = outcome,
                policy.PolicyKey,
                policy.Title,
                policy.Version,
                policy.Status,
                EffectiveFromUtc = policy.EffectiveFromUtc,
                EffectiveToUtc = policy.EffectiveToUtc
            });
        await transaction.CommitAsync(cancellationToken);

        TempData["StatusMessage"] = editingId is null
            ? $"เพิ่มเอกสาร \"{policy.Title}\" เวอร์ชัน {policy.Version} แล้ว"
            : $"บันทึกเอกสาร \"{policy.Title}\" เวอร์ชัน {policy.Version} แล้ว";
        return RedirectToPage("/Admin/Policies");
    }

    public async Task<IActionResult> OnPostSetStatusAsync(Guid id, string status, CancellationToken cancellationToken)
    {
        if (!AllowedStatuses.Contains(status))
        {
            TempData["StatusMessage"] = "สถานะไม่ถูกต้อง";
            return RedirectToPage("/Admin/Policies");
        }

        if (!Guid.TryParse(User.FindFirstValue(ClaimTypes.NameIdentifier), out var adminId))
        {
            return Forbid();
        }

        await using var transaction = await database.Database.BeginTransactionAsync(cancellationToken);
        var policy = await database.Policies.SingleOrDefaultAsync(p => p.PK == id, cancellationToken);
        if (policy is null)
        {
            await transaction.RollbackAsync(cancellationToken);
            TempData["StatusMessage"] = "ไม่พบเอกสารนโยบาย";
            return RedirectToPage("/Admin/Policies");
        }

        var now = DateTimeOffset.UtcNow;
        policy.Status = status;
        policy.PublishedDate = status == "PUBLISHED" ? policy.PublishedDate ?? now : null;
        policy.UpdatedBy = adminId;
        policy.UpdatedDate = now;
        await database.SaveChangesAsync(cancellationToken);

        await auditLogWriter.WriteAsync(
            "AdminAction",
            "Information",
            "PolicyStatusChanged",
            cancellationToken,
            actorUserId: adminId,
            actorUsername: User.Identity?.Name,
            targetType: "Policy",
            targetId: policy.PK.ToString("D"),
            details: new { Action = "PolicyStatusChanged", policy.PolicyKey, policy.Version, NewStatus = status });
        await transaction.CommitAsync(cancellationToken);

        TempData["StatusMessage"] = $"เปลี่ยนสถานะเอกสาร \"{policy.Title}\" (เวอร์ชัน {policy.Version}) เป็น {status} แล้ว";
        return RedirectToPage("/Admin/Policies");
    }

    public async Task<IActionResult> OnPostDeleteAsync(Guid id, CancellationToken cancellationToken)
    {
        if (!Guid.TryParse(User.FindFirstValue(ClaimTypes.NameIdentifier), out var adminId))
        {
            return Forbid();
        }

        await using var transaction = await database.Database.BeginTransactionAsync(cancellationToken);
        var policy = await database.Policies.SingleOrDefaultAsync(p => p.PK == id, cancellationToken);
        if (policy is null)
        {
            await transaction.RollbackAsync(cancellationToken);
            TempData["StatusMessage"] = "ไม่พบเอกสารนโยบาย";
            return RedirectToPage("/Admin/Policies");
        }

        if (policy.Status != "DRAFT")
        {
            await transaction.RollbackAsync(cancellationToken);
            TempData["StatusMessage"] = "ลบได้เฉพาะเอกสารสถานะฉบับร่างเท่านั้น";
            return RedirectToPage("/Admin/Policies");
        }

        database.Policies.Remove(policy);
        await database.SaveChangesAsync(cancellationToken);

        await auditLogWriter.WriteAsync(
            "AdminAction",
            "Information",
            "PolicyDeleted",
            cancellationToken,
            actorUserId: adminId,
            actorUsername: User.Identity?.Name,
            targetType: "Policy",
            targetId: policy.PK.ToString("D"),
            details: new { Action = "PolicyDeleted", policy.PolicyKey, policy.Version });
        await transaction.CommitAsync(cancellationToken);

        TempData["StatusMessage"] = $"ลบเอกสาร \"{policy.Title}\" เวอร์ชัน {policy.Version} แล้ว";
        return RedirectToPage("/Admin/Policies");
    }

    private async Task LoadPoliciesAsync(CancellationToken cancellationToken)
    {
        var now = DateTimeOffset.UtcNow;
        var policies = await database.Policies
            .AsNoTracking()
            .OrderBy(policy => policy.PolicyKey)
            .ThenBy(policy => policy.SortOrder)
            .ThenByDescending(policy => policy.EffectiveFromUtc)
            .ToListAsync(cancellationToken);

        Policies = policies.Select(policy => new PolicyRow(
            policy.PK,
            policy.PolicyKey,
            policy.Title,
            policy.Version,
            policy.Content,
            policy.EffectiveFromUtc,
            policy.EffectiveToUtc,
            policy.PublishedDate,
            policy.SortOrder,
            policy.Status,
            policy.Status == "PUBLISHED"
                && policy.EffectiveFromUtc <= now
                && (policy.EffectiveToUtc == null || policy.EffectiveToUtc >= now)))
            .ToList();
    }

    public sealed record PolicyRow(
        Guid Id,
        string PolicyKey,
        string Title,
        string Version,
        string Content,
        DateTimeOffset EffectiveFromUtc,
        DateTimeOffset? EffectiveToUtc,
        DateTimeOffset? PublishedDate,
        int SortOrder,
        string Status,
        bool IsCurrentlyEffective);

    public sealed class PolicyInput
    {
        public Guid? Id { get; set; }

        [Required]
        [StringLength(64)]
        public string PolicyKey { get; set; } = string.Empty;

        [Required]
        [StringLength(256)]
        public string Title { get; set; } = string.Empty;

        [Required]
        [StringLength(32)]
        public string Version { get; set; } = string.Empty;

        [Required]
        public string Content { get; set; } = string.Empty;

        public DateTime? EffectiveFrom { get; set; }
        public DateTime? EffectiveTo { get; set; }
        public int SortOrder { get; set; }
        public string Status { get; set; } = "DRAFT";
    }
}
