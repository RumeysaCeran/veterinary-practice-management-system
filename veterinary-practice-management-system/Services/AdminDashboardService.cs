using Microsoft.EntityFrameworkCore;
using VeterinaryPracticeManagementSystem.Data;
using VeterinaryPracticeManagementSystem.Models;

namespace VeterinaryPracticeManagementSystem.Services;

/// <summary>Admin özet ekranı için sayıları LINQ sorgularıyla hesaplar.</summary>
public class AdminDashboardService : IAdminDashboardService
{
    private readonly ApplicationDbContext _context;
    private readonly TimeProvider _timeProvider;

    public AdminDashboardService(ApplicationDbContext context, TimeProvider timeProvider)
    {
        _context = context;
        _timeProvider = timeProvider;
    }

    public async Task<AdminDashboardSummary> GetSummaryAsync()
    {
        var now = _timeProvider.GetLocalNow().DateTime;
        var todayStart = now.Date;
        var tomorrowStart = todayStart.AddDays(1);
        var monthStart = new DateTime(now.Year, now.Month, 1);
        var today = DateOnly.FromDateTime(now);

        // Üye sayısı: "Üye" rolündeki kullanıcılar (Identity'nin rol tablosu üzerinden).
        var memberCount = await (
            from userRole in _context.UserRoles
            join role in _context.Roles on userRole.RoleId equals role.Id
            where role.Name == RoleNames.Member
            select userRole.UserId).CountAsync();

        // Geciken aşılar 6. adımdaki aşı karnesi hesabıyla bulunur (aynı aşının yeni dozu varsa sayılmaz).
        var petsWithVaccinations = await _context.Pets
            .AsNoTracking()
            .Include(p => p.Vaccinations)
            .Where(p => p.Vaccinations.Any(v => v.NextDueDate < today))
            .ToListAsync();
        var overdueCount = petsWithVaccinations.Sum(p => VaccinationSchedule.Build(p, today).Overdue.Count);

        var todays = await AppointmentsWithDetails()
            .Where(a => a.StartTime >= todayStart && a.StartTime < tomorrowStart
                        && a.Status != AppointmentStatus.Cancelled && a.Status != AppointmentStatus.Rejected)
            .OrderBy(a => a.StartTime)
            .ToListAsync();

        var pending = await AppointmentsWithDetails()
            .Where(a => a.Status == AppointmentStatus.Pending && a.StartTime > now)
            .OrderBy(a => a.StartTime)
            .Take(10)
            .ToListAsync();

        return new AdminDashboardSummary(
            ClinicCount: await _context.Clinics.CountAsync(),
            ActiveVeterinarianCount: await _context.Veterinarians.CountAsync(v => v.IsActive),
            ServiceTypeCount: await _context.ServiceTypes.CountAsync(s => s.IsActive),
            SpecialtyCount: await _context.Specialties.CountAsync(),
            MemberCount: memberCount,
            PetCount: await _context.Pets.CountAsync(),
            PendingAppointmentCount: await _context.Appointments.CountAsync(a => a.Status == AppointmentStatus.Pending && a.StartTime > now),
            TodayAppointmentCount: todays.Count,
            CompletedThisMonthCount: await _context.Appointments.CountAsync(a =>
                a.Status == AppointmentStatus.Completed && a.StartTime >= monthStart && a.StartTime < tomorrowStart),
            OverdueVaccinationCount: overdueCount,
            TodaysAppointments: todays,
            PendingAppointments: pending);
    }

    private IQueryable<Appointment> AppointmentsWithDetails() => _context.Appointments
        .AsNoTracking()
        .Include(a => a.Pet!.Owner)
        .Include(a => a.Veterinarian)
        .Include(a => a.ServiceType);
}
