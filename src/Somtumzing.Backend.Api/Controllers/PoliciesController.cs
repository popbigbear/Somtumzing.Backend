using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Somtumzing.Backend.Api.Data;
using Somtumzing.Backend.Api.Models;

namespace Somtumzing.Backend.Api.Controllers;

[ApiController]
[Route("api/v1/policies")]
[Authorize]
public sealed class PoliciesController(
    GameDbContext database,
    ILogger<PoliciesController> logger) : ControllerBase
{
    private Guid? GetCurrentUserId()
    {
        var subject = User.FindFirstValue(ClaimTypes.NameIdentifier) ?? User.FindFirstValue("sub");
        return Guid.TryParse(subject, out var userId) ? userId : null;
    }

    // GET /api/v1/policies — เอกสารนโยบายที่เผยแพร่และมีผลใช้งานอยู่ตอนนี้ทั้งหมด
    [HttpGet]
    [ProducesResponseType(typeof(PoliciesResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    public async Task<IActionResult> GetPolicies(CancellationToken cancellationToken)
    {
        if (GetCurrentUserId() == null)
        {
            return Unauthorized(new { message = "Invalid authentication token." });
        }

        try
        {
            var now = DateTimeOffset.UtcNow;
            var policies = await database.Policies
                .AsNoTracking()
                .Where(p => p.Status == "PUBLISHED"
                    && p.EffectiveFromUtc <= now
                    && (p.EffectiveToUtc == null || p.EffectiveToUtc >= now))
                .OrderBy(p => p.PolicyKey)
                .ThenBy(p => p.SortOrder)
                .ThenByDescending(p => p.EffectiveFromUtc)
                .ToListAsync(cancellationToken);

            return Ok(new PoliciesResponse(policies.Select(ToResponse).ToList()));
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Error occurred while fetching policies.");
            return StatusCode(StatusCodes.Status500InternalServerError, new { message = "An internal error occurred." });
        }
    }

    // GET /api/v1/policies/{policyKey} — เวอร์ชันล่าสุดที่มีผลใช้งานของนโยบายนั้น
    [HttpGet("{policyKey}")]
    [ProducesResponseType(typeof(PolicyDocumentResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> GetPolicy(string policyKey, CancellationToken cancellationToken)
    {
        if (GetCurrentUserId() == null)
        {
            return Unauthorized(new { message = "Invalid authentication token." });
        }

        try
        {
            var now = DateTimeOffset.UtcNow;
            var policy = await database.Policies
                .AsNoTracking()
                .Where(p => p.PolicyKey == policyKey
                    && p.Status == "PUBLISHED"
                    && p.EffectiveFromUtc <= now
                    && (p.EffectiveToUtc == null || p.EffectiveToUtc >= now))
                .OrderByDescending(p => p.EffectiveFromUtc)
                .ThenByDescending(p => p.UpdatedDate)
                .FirstOrDefaultAsync(cancellationToken);

            if (policy is null)
            {
                return NotFound(new ProblemDetails
                {
                    Title = "Policy Not Found",
                    Status = StatusCodes.Status404NotFound,
                    Detail = $"ไม่พบนโยบาย '{policyKey}' ที่เผยแพร่และมีผลใช้งานในขณะนี้."
                });
            }

            return Ok(ToResponse(policy));
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Error occurred while fetching policy {PolicyKey}.", policyKey);
            return StatusCode(StatusCodes.Status500InternalServerError, new { message = "An internal error occurred." });
        }
    }

    private static PolicyDocumentResponse ToResponse(PolicyDocument policy) => new(
        PolicyKey: policy.PolicyKey,
        Title: policy.Title,
        Version: policy.Version,
        Content: policy.Content,
        EffectiveFromUtc: policy.EffectiveFromUtc,
        EffectiveToUtc: policy.EffectiveToUtc,
        PublishedDate: policy.PublishedDate,
        SortOrder: policy.SortOrder,
        Status: policy.Status,
        UpdatedDate: policy.UpdatedDate);

    public sealed record PolicyDocumentResponse(
        string PolicyKey,
        string Title,
        string Version,
        string Content,
        DateTimeOffset EffectiveFromUtc,
        DateTimeOffset? EffectiveToUtc,
        DateTimeOffset? PublishedDate,
        int SortOrder,
        string Status,
        DateTimeOffset UpdatedDate);

    public sealed record PoliciesResponse(List<PolicyDocumentResponse> Policies);
}
