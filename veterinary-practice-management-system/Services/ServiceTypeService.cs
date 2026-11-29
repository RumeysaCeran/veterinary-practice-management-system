using Microsoft.EntityFrameworkCore;
using VeterinaryPracticeManagementSystem.Data;
using VeterinaryPracticeManagementSystem.Models;

namespace VeterinaryPracticeManagementSystem.Services;

/// <summary>Hizmet türlerinin (muayene, aşı, cerrahi vb.) yönetimini sağlar.</summary>
public class ServiceTypeService : IServiceTypeService
{
    private readonly ApplicationDbContext _context;

    public ServiceTypeService(ApplicationDbContext context)
    {
        _context = context;
    }

    public async Task<List<ServiceType>> GetAllAsync(int? clinicId = null, bool activeOnly = false)
    {
        var query = _context.ServiceTypes
            .AsNoTracking()
            .Include(s => s.Clinic)
            .Include(s => s.Veterinarians)
            .AsQueryable();

        if (clinicId.HasValue)
        {
            query = query.Where(s => s.ClinicId == clinicId.Value);
        }

        if (activeOnly)
        {
            query = query.Where(s => s.IsActive);
        }

        return await query
            .OrderBy(s => s.Clinic!.Name)
            .ThenBy(s => s.Name)
            .ToListAsync();
    }

    public async Task<ServiceType?> GetByIdAsync(int id)
    {
        return await _context.ServiceTypes
            .AsNoTracking()
            .Include(s => s.Clinic)
            .Include(s => s.Veterinarians)
            .FirstOrDefaultAsync(s => s.Id == id);
    }

    public async Task<ServiceResult<ServiceType>> CreateAsync(ServiceType serviceType)
    {
        var clinicExists = await _context.Clinics.AnyAsync(c => c.Id == serviceType.ClinicId);
        if (!clinicExists)
        {
            return ServiceResult<ServiceType>.NotFound("Seçilen klinik bulunamadı.");
        }

        var trimmedName = serviceType.Name.Trim();
        var duplicate = await _context.ServiceTypes.AnyAsync(s =>
            s.ClinicId == serviceType.ClinicId &&
            s.Name.ToLower() == trimmedName.ToLower());

        if (duplicate)
        {
            return ServiceResult<ServiceType>.Conflict($"Bu klinikte '{trimmedName}' adlı hizmet zaten tanımlı.");
        }

        serviceType.Name = trimmedName;
        serviceType.Description = string.IsNullOrWhiteSpace(serviceType.Description)
            ? null
            : serviceType.Description.Trim();

        _context.ServiceTypes.Add(serviceType);
        await _context.SaveChangesAsync();

        return ServiceResult<ServiceType>.Ok(serviceType);
    }

    public async Task<ServiceResult<ServiceType>> UpdateAsync(ServiceType serviceType)
    {
        var existing = await _context.ServiceTypes.FirstOrDefaultAsync(s => s.Id == serviceType.Id);
        if (existing is null)
        {
            return ServiceResult<ServiceType>.NotFound("Güncellenecek hizmet türü bulunamadı.");
        }

        var clinicExists = await _context.Clinics.AnyAsync(c => c.Id == serviceType.ClinicId);
        if (!clinicExists)
        {
            return ServiceResult<ServiceType>.NotFound("Seçilen klinik bulunamadı.");
        }

        var trimmedName = serviceType.Name.Trim();
        var duplicate = await _context.ServiceTypes.AnyAsync(s =>
            s.Id != serviceType.Id &&
            s.ClinicId == serviceType.ClinicId &&
            s.Name.ToLower() == trimmedName.ToLower());

        if (duplicate)
        {
            return ServiceResult<ServiceType>.Conflict($"Bu klinikte '{trimmedName}' adlı başka bir hizmet zaten tanımlı.");
        }

        existing.Name = trimmedName;
        existing.Description = string.IsNullOrWhiteSpace(serviceType.Description)
            ? null
            : serviceType.Description.Trim();
        existing.DurationMinutes = serviceType.DurationMinutes;
        existing.Price = serviceType.Price;
        existing.ClinicId = serviceType.ClinicId;
        existing.IsActive = serviceType.IsActive;

        await _context.SaveChangesAsync();
        return ServiceResult<ServiceType>.Ok(existing);
    }

    public async Task<ServiceResult> DeleteAsync(int id)
    {
        var existing = await _context.ServiceTypes
            .Include(s => s.Veterinarians)
            .FirstOrDefaultAsync(s => s.Id == id);

        if (existing is null)
        {
            return ServiceResult.NotFound("Silinecek hizmet türü bulunamadı.");
        }

        var hasAppointments = await _context.Appointments.AnyAsync(a => a.ServiceTypeId == id);
        if (hasAppointments)
        {
            return ServiceResult.Conflict("Bu hizmete ait randevu kayıtları bulunduğu için silinemez. Hizmeti pasif hale getirebilirsiniz.");
        }

        existing.Veterinarians.Clear();
        _context.ServiceTypes.Remove(existing);
        await _context.SaveChangesAsync();
        return ServiceResult.Ok();
    }
}
