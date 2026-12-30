using System.Security.Claims;
using Clinova.Application.Common;
using Clinova.Application.DTOs;
using Clinova.Application.Interfaces;
using Clinova.Domain.Entities;
using Clinova.Domain.Enums;
using Microsoft.EntityFrameworkCore;

namespace Clinova.Application.Services;

// Patients review their visits; the public reads visible reviews.
public sealed class ReviewService(IClinovaDbContextFactory factory, TimeProvider clock)
{
    private const int PageSize = 20;

    public async Task<int> SubmitAsync(ClaimsPrincipal actor, int appointmentId, ReviewInput input,
        CancellationToken ct)
    {
        await using var db = await factory.CreateAsync(ct);
        var userId = await db.RequireRoleAsync(actor, "Patient", ct);
        // Another patient's appointment looks the same as a missing one.
        var appointment = await (from a in db.Appointments
            join p in db.Patients on a.PatientId equals p.Id
            where a.Id == appointmentId && p.UserId == userId
            select a).SingleOrDefaultAsync(ct) ?? throw new KeyNotFoundException();
        var review = new Review(appointment, input.Rating, input.Comment, clock.GetUtcNow());
        if (await db.Reviews.AnyAsync(r => r.AppointmentId == appointmentId, ct))
            throw new InvalidOperationException("This visit is already reviewed.");
        db.Reviews.Add(review);
        // The unique index rejects a simultaneous second review.
        await db.SaveChangesAsync(ct);
        return review.Id;
    }

    // A doctor reads the same visible reviews the public does, newest first.
    public async Task<PageResult<PublicReviewView>> OwnAsync(ClaimsPrincipal actor, CancellationToken ct)
    {
        await using var db = await factory.CreateAsync(ct);
        var userId = await db.RequireRoleAsync(actor, "Doctor", ct);
        var doctorId = await db.Doctors.Where(d => d.UserId == userId &&
                d.VerificationStatus == DoctorVerificationStatus.Approved)
            .Select(d => (int?)d.Id).SingleOrDefaultAsync(ct);
        return doctorId is null ? new([], 0, 1, PageSize) : await ForDoctorAsync(doctorId.Value, 1, ct);
    }

    public async Task<PageResult<PublicReviewView>> ForDoctorAsync(int doctorId, int page, CancellationToken ct)
    {
        if (page is < 1 or > 100000) throw new ArgumentException("Invalid page.");
        await using var db = await factory.CreateAsync(ct);
        if (!await db.Doctors.AnyAsync(d => d.Id == doctorId &&
            d.VerificationStatus == DoctorVerificationStatus.Approved, ct)) throw new KeyNotFoundException();
        var query = from review in db.Reviews.AsNoTracking()
            join a in db.Appointments on review.AppointmentId equals a.Id
            join s in db.WorkingSessions on a.WorkingSessionId equals s.Id
            where s.DoctorId == doctorId && review.IsVisible
            select review;
        var total = await query.CountAsync(ct);
        var items = await query.OrderByDescending(r => r.Id).Skip((page - 1) * PageSize).Take(PageSize)
            .Select(r => new PublicReviewView(r.Rating, r.Comment, r.CreatedAt)).ToListAsync(ct);
        return new(items, total, page, PageSize);
    }
}
