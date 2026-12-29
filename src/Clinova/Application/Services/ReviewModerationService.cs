using System.Security.Claims;
using Clinova.Application.Common;
using Clinova.Application.DTOs;
using Clinova.Application.Interfaces;
using Clinova.Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace Clinova.Application.Services;

// Administrators hide and restore reviews.
public sealed class ReviewModerationService(IClinovaDbContextFactory factory, TimeProvider clock)
{
    private const int PageSize = 20;

    public async Task<PageResult<ModerationReviewView>> ListAsync(ClaimsPrincipal actor, int page,
        CancellationToken ct)
    {
        if (page is < 1 or > 100000) throw new ArgumentException("Invalid page.");
        await using var db = await factory.CreateAsync(ct);
        await db.RequireRoleAsync(actor, "Admin", ct);
        var total = await db.Reviews.CountAsync(ct);
        var items = await (from review in db.Reviews.AsNoTracking()
            join a in db.Appointments on review.AppointmentId equals a.Id
            join s in db.WorkingSessions on a.WorkingSessionId equals s.Id
            join d in db.Doctors on s.DoctorId equals d.Id
            join u in db.UserAccounts on d.UserId equals u.Id
            orderby review.Id descending
            select new ModerationReviewView(review.Id, d.Id, u.FirstName + " " + u.LastName, review.Rating,
                review.Comment, review.IsVisible, review.CreatedAt))
            .Skip((page - 1) * PageSize).Take(PageSize).ToListAsync(ct);
        return new(items, total, page, PageSize);
    }

    public async Task SetVisibilityAsync(ClaimsPrincipal actor, int reviewId, bool visible, CancellationToken ct)
    {
        await using var db = await factory.CreateAsync(ct);
        var adminId = await db.RequireRoleAsync(actor, "Admin", ct);
        var review = await db.Reviews.SingleOrDefaultAsync(r => r.Id == reviewId, ct)
            ?? throw new KeyNotFoundException();
        review.SetVisibility(visible, clock.GetUtcNow());
        db.Audit(adminId, visible ? "ReviewRestored" : "ReviewHidden", nameof(Review), review.Id, clock.GetUtcNow());
        await db.SaveChangesAsync(ct);
    }
}
