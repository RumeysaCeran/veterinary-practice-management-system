using Microsoft.EntityFrameworkCore;
using VeterinaryPracticeManagementSystem.Data;
using VeterinaryPracticeManagementSystem.Infrastructure;
using VeterinaryPracticeManagementSystem.Models;

namespace VeterinaryPracticeManagementSystem.Services;

/// <summary>
/// Hekim müsaitlik aralıklarının yönetimini sağlar.
/// Aralıklar kliniğin o günkü çalışma saatleri içinde olmalı ve birbiriyle çakışmamalıdır.
/// </summary>
public class AvailabilityService : IAvailabilityService
{
    private readonly ApplicationDbContext _context;

    public AvailabilityService(ApplicationDbContext context)
    {
        _context = context;
    }

    public async Task<List<VeterinarianAvailability>> GetByVeterinarianAsync(int veterinarianId)
    {
        var items = await _context.VeterinarianAvailabilities
            .AsNoTracking()
            .Where(a => a.VeterinarianId == veterinarianId)
            .ToListAsync();

        // Haftanın pazartesiden başlaması için sıralama uygulama tarafında yapılır.
        return items
            .OrderBy(a => a.DayOfWeek.MondayFirstOrder())
            .ThenBy(a => a.StartTime)
            .ToList();
    }

    public async Task<VeterinarianAvailability?> GetByIdAsync(int id)
    {
        return await _context.VeterinarianAvailabilities
            .AsNoTracking()
            .Include(a => a.Veterinarian)
            .FirstOrDefaultAsync(a => a.Id == id);
    }

    public async Task<ServiceResult<VeterinarianAvailability>> CreateAsync(VeterinarianAvailability availability)
    {
        var validation = await ValidateAsync(availability);
        if (!validation.Succeeded)
        {
            return ServiceResult<VeterinarianAvailability>.Fail(validation.ErrorMessage!, validation.ErrorType);
        }

        var entity = new VeterinarianAvailability
        {
            VeterinarianId = availability.VeterinarianId,
            DayOfWeek = availability.DayOfWeek,
            StartTime = availability.StartTime,
            EndTime = availability.EndTime
        };

        _context.VeterinarianAvailabilities.Add(entity);
        await _context.SaveChangesAsync();
        return ServiceResult<VeterinarianAvailability>.Ok(entity);
    }

    public async Task<ServiceResult<VeterinarianAvailability>> UpdateAsync(VeterinarianAvailability availability)
    {
        var existing = await _context.VeterinarianAvailabilities.FirstOrDefaultAsync(a => a.Id == availability.Id);
        if (existing is null)
        {
            return ServiceResult<VeterinarianAvailability>.NotFound("Güncellenecek müsaitlik aralığı bulunamadı.");
        }

        // Aralık başka bir hekime taşınamaz; hekim bilgisi kayıttan alınır.
        availability.VeterinarianId = existing.VeterinarianId;

        var validation = await ValidateAsync(availability, excludedId: existing.Id);
        if (!validation.Succeeded)
        {
            return ServiceResult<VeterinarianAvailability>.Fail(validation.ErrorMessage!, validation.ErrorType);
        }

        existing.DayOfWeek = availability.DayOfWeek;
        existing.StartTime = availability.StartTime;
        existing.EndTime = availability.EndTime;

        await _context.SaveChangesAsync();
        return ServiceResult<VeterinarianAvailability>.Ok(existing);
    }

    public async Task<ServiceResult> DeleteAsync(int id)
    {
        var existing = await _context.VeterinarianAvailabilities.FirstOrDefaultAsync(a => a.Id == id);
        if (existing is null)
        {
            return ServiceResult.NotFound("Silinecek müsaitlik aralığı bulunamadı.");
        }

        // Alınmış randevular silinmez; yalnızca bu aralığa yeni randevu alınamaz.
        _context.VeterinarianAvailabilities.Remove(existing);
        await _context.SaveChangesAsync();
        return ServiceResult.Ok();
    }

    private async Task<ServiceResult> ValidateAsync(VeterinarianAvailability availability, int? excludedId = null)
    {
        if (availability.EndTime <= availability.StartTime)
        {
            return ServiceResult.Fail("Bitiş saati başlangıç saatinden sonra olmalıdır.");
        }

        var veterinarian = await _context.Veterinarians
            .AsNoTracking()
            .Include(v => v.Clinic)
            .ThenInclude(c => c!.WorkingHours)
            .FirstOrDefaultAsync(v => v.Id == availability.VeterinarianId);

        if (veterinarian is null)
        {
            return ServiceResult.NotFound("Hekim bulunamadı.");
        }

        var dayName = availability.DayOfWeek.ToTurkishName();
        var clinicHours = veterinarian.Clinic!.WorkingHours.FirstOrDefault(w => w.DayOfWeek == availability.DayOfWeek);

        if (clinicHours is null || clinicHours.IsClosed)
        {
            return ServiceResult.Fail($"Klinik {dayName} günü kapalı olduğu için bu güne müsaitlik eklenemez.");
        }

        if (availability.StartTime < clinicHours.OpenTime || availability.EndTime > clinicHours.CloseTime)
        {
            return ServiceResult.Fail(
                $"Müsaitlik, kliniğin {dayName} çalışma saatleri ({clinicHours.OpenTime:HH\\:mm} - {clinicHours.CloseTime:HH\\:mm}) içinde olmalıdır.");
        }

        // İki aralık, biri diğeri bitmeden başlıyorsa çakışır. Uç uca eklenen aralıklar (12:00 bitiş, 12:00 başlangıç) çakışmaz.
        var overlapping = await _context.VeterinarianAvailabilities
            .AsNoTracking()
            .Where(a => a.VeterinarianId == availability.VeterinarianId
                        && a.DayOfWeek == availability.DayOfWeek
                        && a.Id != excludedId
                        && a.StartTime < availability.EndTime
                        && availability.StartTime < a.EndTime)
            .FirstOrDefaultAsync();

        if (overlapping is not null)
        {
            return ServiceResult.Conflict(
                $"Bu aralık, aynı gündeki {overlapping.StartTime:HH\\:mm} - {overlapping.EndTime:HH\\:mm} aralığıyla çakışıyor.");
        }

        return ServiceResult.Ok();
    }
}
