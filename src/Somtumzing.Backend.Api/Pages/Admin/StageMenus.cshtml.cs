using System.Security.Claims;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;
using Somtumzing.Backend.Api.Data;
using Somtumzing.Backend.Api.Models;
using Somtumzing.Backend.Api.Services;

namespace Somtumzing.Backend.Api.Pages.Admin;

public sealed class StageMenusModel(
    GameDbContext database,
    IAuditLogWriter auditLogWriter) : PageModel
{
    [BindProperty(SupportsGet = true)]
    public Guid? StageFilter { get; set; }

    [BindProperty]
    public StageMenuInput Input { get; set; } = new();

    public IReadOnlyList<StageRow> Stages { get; private set; } = [];
    public IReadOnlyList<MenuRecipeRow> MenuRecipes { get; private set; } = [];
    public IReadOnlyList<StageMenuRow> Links { get; private set; } = [];

    public async Task OnGetAsync(CancellationToken cancellationToken)
    {
        await LoadDataAsync(cancellationToken);
    }

    public async Task<IActionResult> OnPostSaveAsync(CancellationToken cancellationToken)
    {
        if (Input.StagePK == Guid.Empty)
        {
            ModelState.AddModelError(nameof(Input.StagePK), "กรุณาเลือกด่าน");
        }

        if (Input.MenuRecipePK == Guid.Empty)
        {
            ModelState.AddModelError(nameof(Input.MenuRecipePK), "กรุณาเลือกสูตรอาหาร");
        }

        if (Input.SortOrder < 0)
        {
            ModelState.AddModelError(nameof(Input.SortOrder), "ลำดับต้องไม่น้อยกว่า 0");
        }

        if (!ModelState.IsValid)
        {
            await LoadDataAsync(cancellationToken);
            return Page();
        }

        if (!Guid.TryParse(User.FindFirstValue(ClaimTypes.NameIdentifier), out var adminId))
        {
            return Forbid();
        }

        var now = DateTimeOffset.UtcNow;
        await using var transaction = await database.Database.BeginTransactionAsync(cancellationToken);

        // ป้องกันการผูกซ้ำ (unique index StagePK + MenuRecipePK จะคอยกันไว้ที่ DB ด้วย)
        var exists = await database.StageMenuRecipes
            .AnyAsync(sm => sm.StagePK == Input.StagePK && sm.MenuRecipePK == Input.MenuRecipePK, cancellationToken);
        if (exists)
        {
            ModelState.AddModelError(string.Empty, "สูตรอาหารนี้ถูกผูกกับด่านนี้แล้ว");
            await LoadDataAsync(cancellationToken);
            return Page();
        }

        var link = new StageMenuRecipe
        {
            PK = Guid.NewGuid(),
            Code = $"STM_{Guid.NewGuid():N}".Substring(0, 16),
            StagePK = Input.StagePK,
            MenuRecipePK = Input.MenuRecipePK,
            SortOrder = Input.SortOrder,
            IsActive = true,
            Status = "ACTIVE",
            CreatedBy = adminId,
            UpdatedBy = adminId,
            CreatedDate = now,
            UpdatedDate = now
        };
        database.StageMenuRecipes.Add(link);
        await database.SaveChangesAsync(cancellationToken);

        await auditLogWriter.WriteAsync(
            "AdminAction",
            "Information",
            "StageMenuCreated",
            cancellationToken,
            actorUserId: adminId,
            actorUsername: User.Identity?.Name,
            targetType: "StageMenuRecipe",
            targetId: link.PK.ToString("D"),
            details: new { Action = "StageMenuCreated", StagePK = Input.StagePK, MenuRecipePK = Input.MenuRecipePK, SortOrder = Input.SortOrder });
        await transaction.CommitAsync(cancellationToken);

        TempData["StatusMessage"] = $"ผูกสูตรอาหารกับด่านเรียบร้อยแล้ว";
        return RedirectToPage("/Admin/StageMenus", new { StageFilter = Input.StagePK });
    }

    public async Task<IActionResult> OnPostDeleteAsync(Guid id, CancellationToken cancellationToken)
    {
        if (!Guid.TryParse(User.FindFirstValue(ClaimTypes.NameIdentifier), out var adminId))
        {
            return Forbid();
        }

        await using var transaction = await database.Database.BeginTransactionAsync(cancellationToken);
        var link = await database.StageMenuRecipes.SingleOrDefaultAsync(sm => sm.PK == id, cancellationToken);
        if (link is null)
        {
            await transaction.RollbackAsync(cancellationToken);
            TempData["StatusMessage"] = "ไม่พบรายการที่ต้องการลบ";
            return RedirectToPage("/Admin/StageMenus");
        }

        var stagePk = link.StagePK;
        database.StageMenuRecipes.Remove(link);
        await database.SaveChangesAsync(cancellationToken);

        await auditLogWriter.WriteAsync(
            "AdminAction",
            "Information",
            "StageMenuDeleted",
            cancellationToken,
            actorUserId: adminId,
            actorUsername: User.Identity?.Name,
            targetType: "StageMenuRecipe",
            targetId: id.ToString("D"),
            details: new { Action = "StageMenuDeleted", StagePK = stagePk, MenuRecipePK = link.MenuRecipePK });
        await transaction.CommitAsync(cancellationToken);

        TempData["StatusMessage"] = "ยกเลิกการผูกสูตรอาหารกับด่านแล้ว";
        return RedirectToPage("/Admin/StageMenus", new { StageFilter = stagePk });
    }

    private async Task LoadDataAsync(CancellationToken cancellationToken)
    {
        // ดึงด่านทั้งหมด (สำหรับ dropdown เลือกด่าน และกรองรายการ)
        Stages = await database.Stages
            .AsNoTracking()
            .Where(s => s.Status == "PUBLISHED")
            .OrderBy(s => s.SortOrder)
            .Select(s => new StageRow(s.PK, s.StageKey, s.DisplayName, s.SortOrder))
            .ToListAsync(cancellationToken);

        // ดึงสูตรอาหารทั้งหมด (สำหรับ dropdown เลือกเมนู)
        MenuRecipes = await database.MenuRecipes
            .AsNoTracking()
            .Where(r => r.Status == "ACTIVE" && r.IsActive)
            .OrderBy(r => r.SortOrder)
            .Select(r => new MenuRecipeRow(r.PK, r.MenuKey, r.DisplayName, r.SortOrder))
            .ToListAsync(cancellationToken);

        // ดึงรายการผูกเมนูกับด่าน (ถ้าระบุ StageFilter จะกรองเฉพาะด่านนั้น)
        var query = database.StageMenuRecipes
            .AsNoTracking()
            .Where(sm => sm.Status == "ACTIVE");
        if (StageFilter is { } filter && filter != Guid.Empty)
        {
            query = query.Where(sm => sm.StagePK == filter);
        }

        Links = await query
            .OrderBy(sm => sm.StagePK)
            .ThenBy(sm => sm.SortOrder)
            .Select(sm => new StageMenuRow(
                sm.PK,
                sm.StagePK,
                sm.MenuRecipePK,
                sm.SortOrder,
                sm.IsActive,
                sm.Status,
                sm.CreatedDate))
            .ToListAsync(cancellationToken);
    }

    public sealed record StageRow(Guid PK, string StageKey, string DisplayName, int SortOrder);
    public sealed record MenuRecipeRow(Guid PK, string MenuKey, string DisplayName, int SortOrder);
    public sealed record StageMenuRow(
        Guid PK,
        Guid StagePK,
        Guid MenuRecipePK,
        int SortOrder,
        bool IsActive,
        string Status,
        DateTimeOffset CreatedDate);

    public sealed class StageMenuInput
    {
        public Guid StagePK { get; set; }
        public Guid MenuRecipePK { get; set; }
        public int SortOrder { get; set; }
    }
}
