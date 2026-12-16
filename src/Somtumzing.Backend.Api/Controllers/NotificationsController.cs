using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Somtumzing.Backend.Api.Data;
using Somtumzing.Backend.Api.Models;

namespace Somtumzing.Backend.Api.Controllers;

[ApiController]
[Route("api/v1/notifications")]
[Authorize]
public sealed class NotificationsController(
    GameDbContext database,
    ILogger<NotificationsController> logger) : ControllerBase
{
    private Guid? GetCurrentUserId()
    {
        var subject = User.FindFirstValue(ClaimTypes.NameIdentifier) ?? User.FindFirstValue("sub");
        return Guid.TryParse(subject, out var userId) ? userId : null;
    }

    [HttpGet]
    [ProducesResponseType(typeof(NotificationsResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    public async Task<IActionResult> GetNotifications(CancellationToken cancellationToken)
    {
        try
        {
            var userId = GetCurrentUserId();
            if (userId == null)
            {
                logger.LogWarning("Unauthorized access attempt to notifications: UserId/sub claim is missing.");
                return Unauthorized(new { message = "Invalid authentication token." });
            }

            var now = DateTimeOffset.UtcNow;
            var notifications = await database.Notifications
                .AsNoTracking()
                .Where(n => n.PlayerPK == userId.Value
                    && (n.ScheduledAtUtc == null || n.ScheduledAtUtc <= now))
                .OrderByDescending(n => n.CreatedDate)
                .ToListAsync(cancellationToken);

            var unreadCount = notifications.Count(n => !n.Read);

            var response = new NotificationsResponse
            {
                Notifications = notifications.Select(n => new AppNotification
                {
                    Id = n.PK.ToString(),
                    Title = n.Title,
                    Description = n.Description,
                    Kind = n.Kind,
                    Read = n.Read,
                    CreatedAt = n.CreatedDate.UtcDateTime,
                    ScheduledAt = n.ScheduledAtUtc?.UtcDateTime
                }).ToList(),
                UnreadCount = unreadCount
            };

            return Ok(response);
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Error occurred while fetching notifications.");
            return StatusCode(StatusCodes.Status500InternalServerError, new { message = "An internal error occurred." });
        }
    }

    [HttpPost("{id}/read")]
    [ProducesResponseType(typeof(NotificationActionResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    public async Task<IActionResult> MarkAsRead(string id, CancellationToken cancellationToken)
    {
        try
        {
            var userId = GetCurrentUserId();
            if (userId == null)
            {
                return Unauthorized(new { message = "Invalid authentication token." });
            }

            if (!Guid.TryParse(id, out var notificationId))
            {
                return NotFound(new { message = "Notification not found." });
            }

            var notification = await database.Notifications
                .FirstOrDefaultAsync(n => n.PK == notificationId && n.PlayerPK == userId.Value, cancellationToken);
            if (notification is null)
            {
                return NotFound(new { message = "Notification not found." });
            }

            notification.Read = true;
            notification.UpdatedDate = DateTimeOffset.UtcNow;

            await database.SaveChangesAsync(cancellationToken);

            return Ok(new NotificationActionResponse { Success = true });
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Error occurred while marking notification {NotificationId} as read.", id);
            return StatusCode(StatusCodes.Status500InternalServerError, new { message = "An internal error occurred." });
        }
    }

    [HttpPost("read-all")]
    [ProducesResponseType(typeof(NotificationActionResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    public async Task<IActionResult> MarkAllAsRead(CancellationToken cancellationToken)
    {
        try
        {
            var userId = GetCurrentUserId();
            if (userId == null)
            {
                return Unauthorized(new { message = "Invalid authentication token." });
            }

            var unreadNotifications = await database.Notifications
                .Where(n => n.PlayerPK == userId.Value && !n.Read)
                .ToListAsync(cancellationToken);

            if (unreadNotifications.Count > 0)
            {
                var now = DateTimeOffset.UtcNow;
                foreach (var notification in unreadNotifications)
                {
                    notification.Read = true;
                    notification.UpdatedDate = now;
                }
                await database.SaveChangesAsync(cancellationToken);
            }

            return Ok(new NotificationActionResponse { Success = true });
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Error occurred while marking all notifications as read.");
            return StatusCode(StatusCodes.Status500InternalServerError, new { message = "An internal error occurred." });
        }
    }
}