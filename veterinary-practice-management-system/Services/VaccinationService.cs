using Microsoft.EntityFrameworkCore;
using VeterinaryPracticeManagementSystem.Data;
using VeterinaryPracticeManagementSystem.Models;

namespace VeterinaryPracticeManagementSystem.Services;

/// <summary>Hayvan sahiplerinin aşı kayıtlarını yönetir.</summary>
public class VaccinationService : IVaccinationService
{
    private readonly ApplicationDbContext _context;

    public VaccinationService(ApplicationDbContext context)
    {
        _context = context;
    }

    private static DateOnly Today => DateOnly.FromDateTime(DateTime.Today);

    public async Task<List<VaccinationSchedule>> GetSchedulesForOwnerAsync(string ownerId)
    {
        var pets = await _context.Pets
            .AsNoTracking()
            .Include(p => p.Vaccinations)
            .Where(p => p.OwnerId == ownerId)
            .OrderBy(p => p.Name)
            .ToListAsync();

        return pets.Select(p => VaccinationSchedule.Build(p, Today)).ToList();
    }

    public async Task<VaccinationSchedule?> GetScheduleForPetAsync(int petId, string ownerId)
    {
        var pet = await _context.Pets
            .AsNoTracking()
            .Include(p => p.Vaccinations)
            .ThenInclude(v => v.Veterinarian)
            .FirstOrDefaultAsync(p => p.Id == petId && p.OwnerId == ownerId);

        return pet is null ? null : VaccinationSchedule.Build(pet, Today);
    }

    public async Task<Vaccination?> GetForOwnerAsync(int id, string ownerId)
    {
        // Aşının sahibi, bağlı olduğu hayvanın sahibidir: Pet.OwnerId üzerinden filtrelenir.
        return await _context.Vaccinations
            .AsNoTracking()
            .Include(v => v.Pet)
            .Include(v => v.Veterinarian)
            .FirstOrDefaultAsync(v => v.Id == id && v.Pet!.OwnerId == ownerId);
    }

    public async Task<ServiceResult<Vaccination>> CreateAsync(Vaccination vaccination, string ownerId)
    {
        var pet = await _context.Pets
            .AsNoTracking()
            .FirstOrDefaultAsync(p => p.Id == vaccination.PetId && p.OwnerId == ownerId);

        if (pet is null)
        {
            return ServiceResult<Vaccination>.NotFound("Evcil hayvan bulunamadı.");
        }

        Normalize(vaccination);
        var validation = Validate(vaccination, pet);
        if (!validation.Succeeded)
        {
            return ServiceResult<Vaccination>.Fail(validation.ErrorMessage!);
        }

        var entity = new Vaccination
        {
            PetId = pet.Id,
            VaccineName = vaccination.VaccineName,
            AdministeredDate = vaccination.AdministeredDate,
            NextDueDate = vaccination.NextDueDate,
            Notes = vaccination.Notes,
            // Üyenin girdiği kayıt hiçbir hekime bağlanmaz; hekim kaydını yalnızca hekim oluşturur.
            VeterinarianId = null
        };

        _context.Vaccinations.Add(entity);
        await _context.SaveChangesAsync();
        return ServiceResult<Vaccination>.Ok(entity);
    }

    public async Task<ServiceResult<Vaccination>> UpdateAsync(Vaccination vaccination, string ownerId)
    {
        var existing = await _context.Vaccinations
            .Include(v => v.Pet)
            .FirstOrDefaultAsync(v => v.Id == vaccination.Id && v.Pet!.OwnerId == ownerId);

        if (existing is null)
        {
            return ServiceResult<Vaccination>.NotFound("Aşı kaydı bulunamadı.");
        }

        if (existing.VeterinarianId is not null)
        {
            return ServiceResult<Vaccination>.Forbidden("Hekimin girdiği aşı kayıtları yalnızca hekim tarafından değiştirilebilir.");
        }

        Normalize(vaccination);
        var validation = Validate(vaccination, existing.Pet!);
        if (!validation.Succeeded)
        {
            return ServiceResult<Vaccination>.Fail(validation.ErrorMessage!);
        }

        // PetId kopyalanmaz: kayıt başka bir hayvana taşınamaz.
        existing.VaccineName = vaccination.VaccineName;
        existing.AdministeredDate = vaccination.AdministeredDate;
        existing.NextDueDate = vaccination.NextDueDate;
        existing.Notes = vaccination.Notes;

        await _context.SaveChangesAsync();
        return ServiceResult<Vaccination>.Ok(existing);
    }

    public async Task<ServiceResult<Vaccination>> DeleteAsync(int id, string ownerId)
    {
        var existing = await _context.Vaccinations
            .Include(v => v.Pet)
            .FirstOrDefaultAsync(v => v.Id == id && v.Pet!.OwnerId == ownerId);

        if (existing is null)
        {
            return ServiceResult<Vaccination>.NotFound("Aşı kaydı bulunamadı.");
        }

        if (existing.VeterinarianId is not null)
        {
            return ServiceResult<Vaccination>.Forbidden("Hekimin girdiği aşı kayıtları silinemez.");
        }

        _context.Vaccinations.Remove(existing);
        await _context.SaveChangesAsync();
        return ServiceResult<Vaccination>.Ok(existing);
    }

    public async Task<VaccinationSchedule?> GetScheduleForVeterinarianAsync(int petId, int veterinarianId)
    {
        if (!await IsPatientAsync(petId, veterinarianId))
        {
            return null;
        }

        var pet = await _context.Pets
            .AsNoTracking()
            .Include(p => p.Vaccinations)
            .ThenInclude(v => v.Veterinarian)
            .FirstOrDefaultAsync(p => p.Id == petId);

        return pet is null ? null : VaccinationSchedule.Build(pet, Today);
    }

    public async Task<Vaccination?> GetForVeterinarianAsync(int id, int veterinarianId)
    {
        return await _context.Vaccinations
            .AsNoTracking()
            .Include(v => v.Pet)
            .FirstOrDefaultAsync(v => v.Id == id && v.VeterinarianId == veterinarianId);
    }

    public async Task<ServiceResult<Vaccination>> CreateByVeterinarianAsync(Vaccination vaccination, int veterinarianId)
    {
        if (!await IsActiveVeterinarianAsync(veterinarianId))
        {
            return ServiceResult<Vaccination>.Forbidden("Hekim hesabınız pasif olduğu için işlem yapamazsınız.");
        }

        var pet = await _context.Pets.AsNoTracking().FirstOrDefaultAsync(p => p.Id == vaccination.PetId);
        if (pet is null || !await IsPatientAsync(pet.Id, veterinarianId))
        {
            return ServiceResult<Vaccination>.NotFound("Evcil hayvan bulunamadı.");
        }

        Normalize(vaccination);
        var validation = Validate(vaccination, pet);
        if (!validation.Succeeded)
        {
            return ServiceResult<Vaccination>.Fail(validation.ErrorMessage!);
        }

        var entity = new Vaccination
        {
            PetId = pet.Id,
            VaccineName = vaccination.VaccineName,
            AdministeredDate = vaccination.AdministeredDate,
            NextDueDate = vaccination.NextDueDate,
            Notes = vaccination.Notes,
            VeterinarianId = veterinarianId
        };

        _context.Vaccinations.Add(entity);
        await _context.SaveChangesAsync();
        return ServiceResult<Vaccination>.Ok(entity);
    }

    public async Task<ServiceResult<Vaccination>> UpdateByVeterinarianAsync(Vaccination vaccination, int veterinarianId)
    {
        if (!await IsActiveVeterinarianAsync(veterinarianId))
        {
            return ServiceResult<Vaccination>.Forbidden("Hekim hesabınız pasif olduğu için işlem yapamazsınız.");
        }

        var existing = await _context.Vaccinations
            .Include(v => v.Pet)
            .FirstOrDefaultAsync(v => v.Id == vaccination.Id && v.VeterinarianId == veterinarianId);

        if (existing is null)
        {
            return ServiceResult<Vaccination>.NotFound("Aşı kaydı bulunamadı.");
        }

        Normalize(vaccination);
        var validation = Validate(vaccination, existing.Pet!);
        if (!validation.Succeeded)
        {
            return ServiceResult<Vaccination>.Fail(validation.ErrorMessage!);
        }

        existing.VaccineName = vaccination.VaccineName;
        existing.AdministeredDate = vaccination.AdministeredDate;
        existing.NextDueDate = vaccination.NextDueDate;
        existing.Notes = vaccination.Notes;

        await _context.SaveChangesAsync();
        return ServiceResult<Vaccination>.Ok(existing);
    }

    public async Task<ServiceResult<Vaccination>> DeleteByVeterinarianAsync(int id, int veterinarianId)
    {
        if (!await IsActiveVeterinarianAsync(veterinarianId))
        {
            return ServiceResult<Vaccination>.Forbidden("Hekim hesabınız pasif olduğu için işlem yapamazsınız.");
        }

        var existing = await _context.Vaccinations
            .FirstOrDefaultAsync(v => v.Id == id && v.VeterinarianId == veterinarianId);

        if (existing is null)
        {
            return ServiceResult<Vaccination>.NotFound("Aşı kaydı bulunamadı.");
        }

        _context.Vaccinations.Remove(existing);
        await _context.SaveChangesAsync();
        return ServiceResult<Vaccination>.Ok(existing);
    }

    public async Task<Vaccination?> GetByIdAsync(int id)
    {
        return await _context.Vaccinations
            .AsNoTracking()
            .Include(v => v.Pet)
            .Include(v => v.Veterinarian)
            .FirstOrDefaultAsync(v => v.Id == id);
    }

    public async Task<ServiceResult<Vaccination>> CreateByAdminAsync(Vaccination vaccination)
    {
        var pet = await _context.Pets.AsNoTracking().FirstOrDefaultAsync(p => p.Id == vaccination.PetId);
        if (pet is null)
        {
            return ServiceResult<Vaccination>.NotFound("Evcil hayvan bulunamadı.");
        }

        var check = await ValidateForAdminAsync(vaccination, pet);
        if (!check.Succeeded)
        {
            return ServiceResult<Vaccination>.Fail(check.ErrorMessage!, check.ErrorType);
        }

        var entity = new Vaccination
        {
            PetId = pet.Id,
            VaccineName = vaccination.VaccineName,
            AdministeredDate = vaccination.AdministeredDate,
            NextDueDate = vaccination.NextDueDate,
            Notes = vaccination.Notes,
            VeterinarianId = vaccination.VeterinarianId
        };

        _context.Vaccinations.Add(entity);
        await _context.SaveChangesAsync();
        return ServiceResult<Vaccination>.Ok(entity);
    }

    public async Task<ServiceResult<Vaccination>> UpdateByAdminAsync(Vaccination vaccination)
    {
        var existing = await _context.Vaccinations
            .Include(v => v.Pet)
            .FirstOrDefaultAsync(v => v.Id == vaccination.Id);

        if (existing is null)
        {
            return ServiceResult<Vaccination>.NotFound("Aşı kaydı bulunamadı.");
        }

        var check = await ValidateForAdminAsync(vaccination, existing.Pet!);
        if (!check.Succeeded)
        {
            return ServiceResult<Vaccination>.Fail(check.ErrorMessage!, check.ErrorType);
        }

        existing.VaccineName = vaccination.VaccineName;
        existing.AdministeredDate = vaccination.AdministeredDate;
        existing.NextDueDate = vaccination.NextDueDate;
        existing.Notes = vaccination.Notes;
        existing.VeterinarianId = vaccination.VeterinarianId;

        await _context.SaveChangesAsync();
        return ServiceResult<Vaccination>.Ok(existing);
    }

    public async Task<ServiceResult<Vaccination>> DeleteByAdminAsync(int id)
    {
        var existing = await _context.Vaccinations.FirstOrDefaultAsync(v => v.Id == id);
        if (existing is null)
        {
            return ServiceResult<Vaccination>.NotFound("Aşı kaydı bulunamadı.");
        }

        _context.Vaccinations.Remove(existing);
        await _context.SaveChangesAsync();
        return ServiceResult<Vaccination>.Ok(existing);
    }

    /// <summary>Admin kaydında tarih kuralları ve seçilen hekimin varlığı denetlenir.</summary>
    private async Task<ServiceResult> ValidateForAdminAsync(Vaccination vaccination, Pet pet)
    {
        Normalize(vaccination);
        var validation = Validate(vaccination, pet);
        if (!validation.Succeeded)
        {
            return validation;
        }

        if (vaccination.VeterinarianId.HasValue &&
            !await _context.Veterinarians.AnyAsync(v => v.Id == vaccination.VeterinarianId.Value))
        {
            return ServiceResult.NotFound("Seçilen hekim bulunamadı.");
        }

        return ServiceResult.Ok();
    }

    /// <summary>Hayvan bu hekimin hastası mı? (Reddedilmemiş ve iptal edilmemiş bir randevusu var mı?)</summary>
    private Task<bool> IsPatientAsync(int petId, int veterinarianId) =>
        _context.Appointments.AnyAsync(a =>
            a.PetId == petId
            && a.VeterinarianId == veterinarianId
            && (a.Status == AppointmentStatus.Pending
                || a.Status == AppointmentStatus.Approved
                || a.Status == AppointmentStatus.Completed));

    private Task<bool> IsActiveVeterinarianAsync(int veterinarianId) =>
        _context.Veterinarians.AnyAsync(v => v.Id == veterinarianId && v.IsActive);

    /// <summary>Tarih kuralları. Formdaki doğrulamaya ek olarak API ve MCP için de burada denetlenir.</summary>
    private static ServiceResult Validate(Vaccination vaccination, Pet pet)
    {
        if (vaccination.AdministeredDate > Today)
        {
            return ServiceResult.Fail("Aşının yapıldığı tarih bugünden sonra olamaz.");
        }

        if (vaccination.AdministeredDate < pet.BirthDate)
        {
            return ServiceResult.Fail($"Aşı tarihi, {pet.Name} adlı hayvanın doğum tarihinden ({pet.BirthDate:dd.MM.yyyy}) önce olamaz.");
        }

        if (vaccination.NextDueDate.HasValue)
        {
            if (vaccination.NextDueDate.Value <= vaccination.AdministeredDate)
            {
                return ServiceResult.Fail("Sonraki doz tarihi, aşının yapıldığı tarihten sonra olmalıdır.");
            }

            if (vaccination.NextDueDate.Value > vaccination.AdministeredDate.AddYears(5))
            {
                return ServiceResult.Fail("Sonraki doz tarihi en fazla 5 yıl sonrası olabilir.");
            }
        }

        return ServiceResult.Ok();
    }

    private static void Normalize(Vaccination vaccination)
    {
        vaccination.VaccineName = vaccination.VaccineName.Trim();
        vaccination.Notes = string.IsNullOrWhiteSpace(vaccination.Notes) ? null : vaccination.Notes.Trim();
    }
}
