using Microsoft.EntityFrameworkCore;
using VeterinaryPracticeManagementSystem.Data;
using VeterinaryPracticeManagementSystem.Infrastructure;
using VeterinaryPracticeManagementSystem.Models;

namespace VeterinaryPracticeManagementSystem.Services;

/// <summary>Uzmanlık alanlarının yönetimini sağlar.</summary>
public class SpecialtyService : ISpecialtyService
{
    private readonly ApplicationDbContext _context;

    public SpecialtyService(ApplicationDbContext context)
    {
        _context = context;
    }

    public async Task<List<Specialty>> GetAllAsync()
    {
        return await _context.Specialties
            .AsNoTracking()
            .Include(s => s.Veterinarians)
            .OrderBy(s => s.Name)
            .ToListAsync();
    }

    public async Task<Specialty?> GetByIdAsync(int id)
    {
        return await _context.Specialties
            .AsNoTracking()
            .Include(s => s.Veterinarians)
            .FirstOrDefaultAsync(s => s.Id == id);
    }

    public async Task<ServiceResult<Specialty>> CreateAsync(Specialty specialty)
    {
        var trimmedName = specialty.Name.Trim();
        if (await NameExistsAsync(trimmedName))
        {
            return ServiceResult<Specialty>.Conflict($"'{trimmedName}' uzmanlık alanı zaten mevcut.");
        }

        specialty.Name = trimmedName;
        specialty.Description = string.IsNullOrWhiteSpace(specialty.Description)
            ? null
            : specialty.Description.Trim();

        _context.Specialties.Add(specialty);
        await _context.SaveChangesAsync();

        return ServiceResult<Specialty>.Ok(specialty);
    }

    public async Task<ServiceResult<Specialty>> UpdateAsync(Specialty specialty)
    {
        var existing = await _context.Specialties.FirstOrDefaultAsync(s => s.Id == specialty.Id);
        if (existing is null)
        {
            return ServiceResult<Specialty>.NotFound("Güncellenecek uzmanlık alanı bulunamadı.");
        }

        var trimmedName = specialty.Name.Trim();
        if (await NameExistsAsync(trimmedName, specialty.Id))
        {
            return ServiceResult<Specialty>.Conflict($"'{trimmedName}' adında başka bir uzmanlık alanı zaten mevcut.");
        }

        existing.Name = trimmedName;
        existing.Description = string.IsNullOrWhiteSpace(specialty.Description)
            ? null
            : specialty.Description.Trim();

        await _context.SaveChangesAsync();
        return ServiceResult<Specialty>.Ok(existing);
    }

    public async Task<ServiceResult> DeleteAsync(int id)
    {
        var existing = await _context.Specialties
            .Include(s => s.Veterinarians)
            .FirstOrDefaultAsync(s => s.Id == id);

        if (existing is null)
        {
            return ServiceResult.NotFound("Silinecek uzmanlık alanı bulunamadı.");
        }

        if (existing.Veterinarians.Count > 0)
        {
            return ServiceResult.Conflict("Bu uzmanlık alanına bağlı veteriner hekimler bulunduğu için silinemez.");
        }

        _context.Specialties.Remove(existing);
        await _context.SaveChangesAsync();
        return ServiceResult.Ok();
    }

    /// <summary>Ad karşılaştırması Türkçe harf kurallarıyla (İ/i, I/ı) uygulama tarafında yapılır.</summary>
    private async Task<bool> NameExistsAsync(string name, int? excludedId = null)
    {
        var names = await _context.Specialties
            .Where(x => x.Id != excludedId)
            .Select(x => x.Name)
            .ToListAsync();

        return names.Any(n => TurkishText.EqualsIgnoreCase(n, name));
    }
}
