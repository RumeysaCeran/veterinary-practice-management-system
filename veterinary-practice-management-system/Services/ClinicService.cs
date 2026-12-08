using Microsoft.EntityFrameworkCore;
using VeterinaryPracticeManagementSystem.Data;
using VeterinaryPracticeManagementSystem.Infrastructure;
using VeterinaryPracticeManagementSystem.Models;

namespace VeterinaryPracticeManagementSystem.Services;

/// <summary>Klinik ve haftalık çalışma saatlerinin yönetimini sağlar.</summary>
public class ClinicService : IClinicService
{
    private readonly ApplicationDbContext _context;

    public ClinicService(ApplicationDbContext context)
    {
        _context = context;
    }

    public async Task<List<Clinic>> GetAllAsync(bool activeOnly = false)
    {
        var query = _context.Clinics
            .AsNoTracking()
            .Include(c => c.WorkingHours)
            .Include(c => c.ServiceTypes)
            .Include(c => c.Veterinarians)
            .AsQueryable();

        if (activeOnly)
        {
            query = query.Where(c => c.IsActive);
        }

        return await query.OrderBy(c => c.Name).ToListAsync();
    }

    public async Task<Clinic?> GetByIdAsync(int id)
    {
        return await _context.Clinics
            .AsNoTracking()
            .Include(c => c.WorkingHours)
            .Include(c => c.ServiceTypes)
            .Include(c => c.Veterinarians)
            .FirstOrDefaultAsync(c => c.Id == id);
    }

    public async Task<ServiceResult<Clinic>> CreateAsync(Clinic clinic, IEnumerable<ClinicWorkingHour>? workingHours = null)
    {
        var trimmedName = clinic.Name.Trim();
        if (await NameExistsAsync(trimmedName))
        {
            return ServiceResult<Clinic>.Conflict($"'{trimmedName}' adında bir klinik zaten mevcut.");
        }

        var hoursList = workingHours?.ToList() ?? BuildDefaultWorkingHours();
        var hoursValidation = ValidateWorkingHours(hoursList);
        if (!hoursValidation.Succeeded)
        {
            return ServiceResult<Clinic>.Fail(hoursValidation.ErrorMessage!, hoursValidation.ErrorType);
        }

        clinic.Name = trimmedName;
        clinic.Address = clinic.Address.Trim();
        clinic.Phone = clinic.Phone.Trim();
        clinic.Email = string.IsNullOrWhiteSpace(clinic.Email) ? null : clinic.Email.Trim();
        clinic.Description = string.IsNullOrWhiteSpace(clinic.Description) ? null : clinic.Description.Trim();
        clinic.WorkingHours = hoursList.Select(h => new ClinicWorkingHour
        {
            DayOfWeek = h.DayOfWeek,
            OpenTime = h.OpenTime,
            CloseTime = h.CloseTime,
            IsClosed = h.IsClosed
        }).ToList();

        _context.Clinics.Add(clinic);
        await _context.SaveChangesAsync();

        return ServiceResult<Clinic>.Ok(clinic);
    }

    public async Task<ServiceResult<Clinic>> UpdateAsync(Clinic clinic)
    {
        var existing = await _context.Clinics.FirstOrDefaultAsync(c => c.Id == clinic.Id);
        if (existing is null)
        {
            return ServiceResult<Clinic>.NotFound("Güncellenecek klinik bulunamadı.");
        }

        var trimmedName = clinic.Name.Trim();
        if (await NameExistsAsync(trimmedName, clinic.Id))
        {
            return ServiceResult<Clinic>.Conflict($"'{trimmedName}' adında başka bir klinik zaten mevcut.");
        }

        existing.Name = trimmedName;
        existing.Address = clinic.Address.Trim();
        existing.Phone = clinic.Phone.Trim();
        existing.Email = string.IsNullOrWhiteSpace(clinic.Email) ? null : clinic.Email.Trim();
        existing.Description = string.IsNullOrWhiteSpace(clinic.Description) ? null : clinic.Description.Trim();
        existing.IsActive = clinic.IsActive;

        await _context.SaveChangesAsync();
        return ServiceResult<Clinic>.Ok(existing);
    }

    public async Task<ServiceResult> UpdateWorkingHoursAsync(int clinicId, IEnumerable<ClinicWorkingHour> workingHours)
    {
        var clinicExists = await _context.Clinics.AnyAsync(c => c.Id == clinicId);
        if (!clinicExists)
        {
            return ServiceResult.NotFound("Klinik bulunamadı.");
        }

        var hoursList = workingHours.ToList();
        var validation = ValidateWorkingHours(hoursList);
        if (!validation.Succeeded)
        {
            return validation;
        }

        var existingHours = await _context.ClinicWorkingHours
            .Where(w => w.ClinicId == clinicId)
            .ToListAsync();

        var existingByDay = existingHours.ToDictionary(w => w.DayOfWeek);

        foreach (var item in hoursList)
        {
            if (existingByDay.TryGetValue(item.DayOfWeek, out var current))
            {
                current.OpenTime = item.OpenTime;
                current.CloseTime = item.CloseTime;
                current.IsClosed = item.IsClosed;
            }
            else
            {
                _context.ClinicWorkingHours.Add(new ClinicWorkingHour
                {
                    ClinicId = clinicId,
                    DayOfWeek = item.DayOfWeek,
                    OpenTime = item.OpenTime,
                    CloseTime = item.CloseTime,
                    IsClosed = item.IsClosed
                });
            }
        }

        await _context.SaveChangesAsync();
        return ServiceResult.Ok();
    }

    public async Task<ServiceResult> DeleteAsync(int id)
    {
        var clinic = await _context.Clinics
            .Include(c => c.WorkingHours)
            .FirstOrDefaultAsync(c => c.Id == id);

        if (clinic is null)
        {
            return ServiceResult.NotFound("Silinecek klinik bulunamadı.");
        }

        var hasVets = await _context.Veterinarians.AnyAsync(v => v.ClinicId == id);
        if (hasVets)
        {
            return ServiceResult.Conflict("Bu kliniğe bağlı veteriner hekimler olduğu için silinemez. Kliniği pasif hale getirebilirsiniz.");
        }

        var hasServices = await _context.ServiceTypes.AnyAsync(s => s.ClinicId == id);
        if (hasServices)
        {
            return ServiceResult.Conflict("Bu kliniğe tanımlı hizmet türleri olduğu için silinemez. Kliniği pasif hale getirebilirsiniz.");
        }

        _context.Clinics.Remove(clinic);
        await _context.SaveChangesAsync();
        return ServiceResult.Ok();
    }

    private static ServiceResult ValidateWorkingHours(List<ClinicWorkingHour> hours)
    {
        if (hours.Count == 0)
        {
            return ServiceResult.Fail("Çalışma saatleri boş olamaz.");
        }

        if (hours.Select(h => h.DayOfWeek).Distinct().Count() != hours.Count)
        {
            return ServiceResult.Fail("Haftanın her günü için yalnızca bir çalışma saati kaydı girilebilir.");
        }

        foreach (var hour in hours)
        {
            if (!hour.IsClosed && hour.CloseTime <= hour.OpenTime)
            {
                return ServiceResult.Fail("Açık olan günlerde kapanış saati açılış saatinden sonra olmalıdır.");
            }
        }

        return ServiceResult.Ok();
    }

    private static List<ClinicWorkingHour> BuildDefaultWorkingHours()
    {
        var list = new List<ClinicWorkingHour>();
        foreach (DayOfWeek day in Enum.GetValues<DayOfWeek>())
        {
            var isSunday = day == DayOfWeek.Sunday;
            var isSaturday = day == DayOfWeek.Saturday;
            list.Add(new ClinicWorkingHour
            {
                DayOfWeek = day,
                OpenTime = isSaturday ? new TimeOnly(10, 0) : new TimeOnly(9, 0),
                CloseTime = isSaturday ? new TimeOnly(16, 0) : new TimeOnly(18, 0),
                IsClosed = isSunday
            });
        }
        return list;
    }

    /// <summary>Ad karşılaştırması Türkçe harf kurallarıyla (İ/i, I/ı) uygulama tarafında yapılır.</summary>
    private async Task<bool> NameExistsAsync(string name, int? excludedId = null)
    {
        var names = await _context.Clinics
            .Where(x => x.Id != excludedId)
            .Select(x => x.Name)
            .ToListAsync();

        return names.Any(n => TurkishText.EqualsIgnoreCase(n, name));
    }
}
