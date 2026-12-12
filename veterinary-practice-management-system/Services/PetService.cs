using Microsoft.EntityFrameworkCore;
using VeterinaryPracticeManagementSystem.Data;
using VeterinaryPracticeManagementSystem.Infrastructure;
using VeterinaryPracticeManagementSystem.Models;

namespace VeterinaryPracticeManagementSystem.Services;

/// <summary>Hayvan sahiplerinin evcil hayvan kayıtlarını yönetir.</summary>
public class PetService : IPetService
{
    private readonly ApplicationDbContext _context;

    public PetService(ApplicationDbContext context)
    {
        _context = context;
    }

    public async Task<List<Pet>> GetByOwnerAsync(string ownerId)
    {
        return await _context.Pets
            .AsNoTracking()
            .Include(p => p.Vaccinations)
            .Where(p => p.OwnerId == ownerId)
            .OrderBy(p => p.Name)
            .ToListAsync();
    }

    public async Task<Pet?> GetForOwnerAsync(int id, string ownerId)
    {
        // Sahiplik koşulu sorgunun içindedir: başka üyenin hayvanı hiç yüklenmez.
        return await _context.Pets
            .AsNoTracking()
            .Include(p => p.Vaccinations)
            .ThenInclude(v => v.Veterinarian)
            .Include(p => p.Appointments)
            .ThenInclude(a => a.ServiceType)
            .Include(p => p.Appointments)
            .ThenInclude(a => a.Veterinarian)
            .AsSplitQuery()
            .FirstOrDefaultAsync(p => p.Id == id && p.OwnerId == ownerId);
    }

    public async Task<ServiceResult<Pet>> CreateAsync(Pet pet, string ownerId)
    {
        Normalize(pet);

        var validation = await ValidateAsync(pet, ownerId);
        if (!validation.Succeeded)
        {
            return ServiceResult<Pet>.Fail(validation.ErrorMessage!, validation.ErrorType);
        }

        pet.Id = 0;
        pet.OwnerId = ownerId;
        pet.CreatedAt = DateTime.UtcNow;

        _context.Pets.Add(pet);
        await _context.SaveChangesAsync();
        return ServiceResult<Pet>.Ok(pet);
    }

    public async Task<ServiceResult<Pet>> UpdateAsync(Pet pet, string ownerId)
    {
        var existing = await _context.Pets.FirstOrDefaultAsync(p => p.Id == pet.Id && p.OwnerId == ownerId);
        if (existing is null)
        {
            return ServiceResult<Pet>.NotFound("Evcil hayvan bulunamadı.");
        }

        Normalize(pet);

        var validation = await ValidateAsync(pet, ownerId, excludedId: existing.Id);
        if (!validation.Succeeded)
        {
            return ServiceResult<Pet>.Fail(validation.ErrorMessage!, validation.ErrorType);
        }

        // OwnerId ve CreatedAt bilerek kopyalanmaz: hayvan başka bir üyeye aktarılamaz.
        existing.Name = pet.Name;
        existing.Species = pet.Species;
        existing.Breed = pet.Breed;
        existing.Gender = pet.Gender;
        existing.BirthDate = pet.BirthDate;
        existing.Weight = pet.Weight;
        existing.Notes = pet.Notes;
        existing.PhotoPath = pet.PhotoPath;

        await _context.SaveChangesAsync();
        return ServiceResult<Pet>.Ok(existing);
    }

    public async Task<ServiceResult<Pet>> DeleteAsync(int id, string ownerId)
    {
        var existing = await _context.Pets.FirstOrDefaultAsync(p => p.Id == id && p.OwnerId == ownerId);
        if (existing is null)
        {
            return ServiceResult<Pet>.NotFound("Evcil hayvan bulunamadı.");
        }

        if (await _context.Appointments.AnyAsync(a => a.PetId == id))
        {
            return ServiceResult<Pet>.Conflict("Randevu geçmişi olan evcil hayvan silinemez; muayene kayıtları korunmalıdır.");
        }

        // Aşı kayıtları ilişki ayarı gereği (cascade) hayvanla birlikte silinir.
        _context.Pets.Remove(existing);
        await _context.SaveChangesAsync();
        return ServiceResult<Pet>.Ok(existing);
    }

    /// <summary>
    /// Model doğrulamasından bağımsız kurallar. API ve MCP de bu servisi kullanacağı için
    /// formda denetlenen temel kurallar burada da denetlenir.
    /// </summary>
    private async Task<ServiceResult> ValidateAsync(Pet pet, string ownerId, int? excludedId = null)
    {
        var today = DateOnly.FromDateTime(DateTime.Today);
        if (pet.BirthDate > today)
        {
            return ServiceResult.Fail("Doğum tarihi bugünden sonra olamaz.");
        }

        if (pet.BirthDate < today.AddYears(-60))
        {
            return ServiceResult.Fail("Doğum tarihi 60 yıldan eski olamaz.");
        }

        if (pet.Weight <= 0 || pet.Weight > 1000)
        {
            return ServiceResult.Fail("Kilo 0,01 ile 1000 kg arasında olmalıdır.");
        }

        // Yapay zekâ asistanı hayvanı adıyla bulacağı için ("Pamuk'un aşısı ne zaman?")
        // bir üyenin aynı adlı iki hayvanı olamaz.
        var names = await _context.Pets
            .Where(p => p.OwnerId == ownerId && p.Id != excludedId)
            .Select(p => p.Name)
            .ToListAsync();

        if (names.Any(n => TurkishText.EqualsIgnoreCase(n, pet.Name)))
        {
            return ServiceResult.Conflict($"'{pet.Name}' adında bir evcil hayvanınız zaten kayıtlı.");
        }

        return ServiceResult.Ok();
    }

    private static void Normalize(Pet pet)
    {
        pet.Name = pet.Name.Trim();
        pet.Breed = string.IsNullOrWhiteSpace(pet.Breed) ? null : pet.Breed.Trim();
        pet.Notes = string.IsNullOrWhiteSpace(pet.Notes) ? null : pet.Notes.Trim();
    }
}
