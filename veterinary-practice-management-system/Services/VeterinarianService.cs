using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using VeterinaryPracticeManagementSystem.Data;
using VeterinaryPracticeManagementSystem.Models;

namespace VeterinaryPracticeManagementSystem.Services;

/// <summary>Veteriner hekimlerin ve hekimlere ait giriş hesaplarının yönetimini sağlar.</summary>
public class VeterinarianService : IVeterinarianService
{
    private readonly ApplicationDbContext _context;
    private readonly UserManager<ApplicationUser> _userManager;

    public VeterinarianService(ApplicationDbContext context, UserManager<ApplicationUser> userManager)
    {
        _context = context;
        _userManager = userManager;
    }

    public async Task<List<Veterinarian>> GetAllAsync(int? clinicId = null, bool activeOnly = false)
    {
        var query = _context.Veterinarians
            .AsNoTracking()
            .Include(v => v.Clinic)
            .Include(v => v.User)
            .Include(v => v.Specialties)
            .Include(v => v.ServiceTypes)
            .Include(v => v.Availabilities)
            .AsQueryable();

        if (clinicId.HasValue)
        {
            query = query.Where(v => v.ClinicId == clinicId.Value);
        }

        if (activeOnly)
        {
            query = query.Where(v => v.IsActive);
        }

        return await query
            .OrderBy(v => v.FirstName)
            .ThenBy(v => v.LastName)
            .AsSplitQuery()
            .ToListAsync();
    }

    public async Task<Veterinarian?> GetByIdAsync(int id)
    {
        return await _context.Veterinarians
            .AsNoTracking()
            .Include(v => v.Clinic)
            .Include(v => v.User)
            .Include(v => v.Specialties)
            .Include(v => v.ServiceTypes)
            .Include(v => v.Availabilities)
            .AsSplitQuery()
            .FirstOrDefaultAsync(v => v.Id == id);
    }

    public async Task<List<Veterinarian>> SearchAsync(int? clinicId, int? specialtyId, int? serviceTypeId)
    {
        var query = _context.Veterinarians
            .AsNoTracking()
            .Include(v => v.Clinic)
            .Include(v => v.Specialties)
            .Include(v => v.ServiceTypes)
            .Include(v => v.Availabilities)
            .Where(v => v.IsActive && v.Clinic!.IsActive);

        if (clinicId.HasValue)
        {
            query = query.Where(v => v.ClinicId == clinicId.Value);
        }

        // Çoka çok ilişkide filtre: "uzmanlıklarından biri bu olan hekimler".
        if (specialtyId.HasValue)
        {
            query = query.Where(v => v.Specialties.Any(s => s.Id == specialtyId.Value));
        }

        if (serviceTypeId.HasValue)
        {
            query = query.Where(v => v.ServiceTypes.Any(s => s.Id == serviceTypeId.Value && s.IsActive));
        }

        return await query
            .OrderBy(v => v.FirstName)
            .ThenBy(v => v.LastName)
            .AsSplitQuery()
            .ToListAsync();
    }

    public async Task<Veterinarian?> GetByUserIdAsync(string userId)
    {
        return await _context.Veterinarians
            .AsNoTracking()
            .Include(v => v.Clinic)
            .FirstOrDefaultAsync(v => v.UserId == userId);
    }

    public async Task<ServiceResult<Veterinarian>> CreateAsync(
        Veterinarian veterinarian,
        IEnumerable<int> specialtyIds,
        IEnumerable<int> serviceTypeIds,
        string email,
        string password)
    {
        var selection = await LoadSelectionAsync(veterinarian.ClinicId, specialtyIds, serviceTypeIds);
        if (!selection.Succeeded)
        {
            return ServiceResult<Veterinarian>.Fail(selection.ErrorMessage!, selection.ErrorType);
        }

        var normalizedEmail = email.Trim();
        if (await _userManager.FindByEmailAsync(normalizedEmail) is not null)
        {
            return ServiceResult<Veterinarian>.Conflict($"'{normalizedEmail}' adresiyle kayıtlı bir hesap zaten var.");
        }

        Normalize(veterinarian);

        // Hesap ve hekim kaydı birlikte oluşur: biri başarısız olursa diğeri de geri alınır.
        await using var transaction = await _context.Database.BeginTransactionAsync();

        var user = new ApplicationUser
        {
            UserName = normalizedEmail,
            Email = normalizedEmail,
            EmailConfirmed = true,
            FirstName = veterinarian.FirstName,
            LastName = veterinarian.LastName,
            PhoneNumber = veterinarian.Phone
        };

        var createResult = await _userManager.CreateAsync(user, password);
        if (!createResult.Succeeded)
        {
            return ServiceResult<Veterinarian>.Fail(JoinErrors(createResult));
        }

        var roleResult = await _userManager.AddToRoleAsync(user, RoleNames.Veterinarian);
        if (!roleResult.Succeeded)
        {
            return ServiceResult<Veterinarian>.Fail(JoinErrors(roleResult));
        }

        veterinarian.UserId = user.Id;
        veterinarian.Specialties = selection.Data!.Specialties;
        veterinarian.ServiceTypes = selection.Data.ServiceTypes;

        _context.Veterinarians.Add(veterinarian);
        await _context.SaveChangesAsync();
        await transaction.CommitAsync();

        return ServiceResult<Veterinarian>.Ok(veterinarian);
    }

    public async Task<ServiceResult<Veterinarian>> UpdateAsync(
        Veterinarian veterinarian,
        IEnumerable<int> specialtyIds,
        IEnumerable<int> serviceTypeIds,
        string? newPassword = null)
    {
        var existing = await _context.Veterinarians
            .Include(v => v.Specialties)
            .Include(v => v.ServiceTypes)
            .FirstOrDefaultAsync(v => v.Id == veterinarian.Id);

        if (existing is null)
        {
            return ServiceResult<Veterinarian>.NotFound("Güncellenecek hekim bulunamadı.");
        }

        if (existing.ClinicId != veterinarian.ClinicId &&
            await _context.Appointments.AnyAsync(a => a.VeterinarianId == existing.Id))
        {
            return ServiceResult<Veterinarian>.Conflict("Randevusu bulunan hekimin kliniği değiştirilemez.");
        }

        var selection = await LoadSelectionAsync(veterinarian.ClinicId, specialtyIds, serviceTypeIds);
        if (!selection.Succeeded)
        {
            return ServiceResult<Veterinarian>.Fail(selection.ErrorMessage!, selection.ErrorType);
        }

        Normalize(veterinarian);

        await using var transaction = await _context.Database.BeginTransactionAsync();

        existing.FirstName = veterinarian.FirstName;
        existing.LastName = veterinarian.LastName;
        existing.Title = veterinarian.Title;
        existing.Phone = veterinarian.Phone;
        existing.Biography = veterinarian.Biography;
        existing.IsActive = veterinarian.IsActive;
        existing.ClinicId = veterinarian.ClinicId;

        // Çoka çok ilişkiler: listeyi temizleyip yeniden doldurmak, EF Core'un ara tablodaki
        // satırları silip eklemesini sağlar.
        existing.Specialties.Clear();
        existing.ServiceTypes.Clear();
        foreach (var specialty in selection.Data!.Specialties)
        {
            existing.Specialties.Add(specialty);
        }

        foreach (var serviceType in selection.Data.ServiceTypes)
        {
            existing.ServiceTypes.Add(serviceType);
        }

        await _context.SaveChangesAsync();

        if (existing.UserId is not null)
        {
            var user = await _userManager.FindByIdAsync(existing.UserId);
            if (user is not null)
            {
                var accountResult = await UpdateAccountAsync(user, existing, newPassword);
                if (!accountResult.Succeeded)
                {
                    return ServiceResult<Veterinarian>.Fail(accountResult.ErrorMessage!);
                }
            }
        }

        await transaction.CommitAsync();
        return ServiceResult<Veterinarian>.Ok(existing);
    }

    public async Task<ServiceResult> DeleteAsync(int id)
    {
        var existing = await _context.Veterinarians.FirstOrDefaultAsync(v => v.Id == id);
        if (existing is null)
        {
            return ServiceResult.NotFound("Silinecek hekim bulunamadı.");
        }

        if (await _context.Appointments.AnyAsync(a => a.VeterinarianId == id))
        {
            return ServiceResult.Conflict("Randevu kaydı bulunan hekim silinemez. Hekimi pasif hale getirebilirsiniz.");
        }

        await using var transaction = await _context.Database.BeginTransactionAsync();

        // Uzmanlık, hizmet ve müsaitlik satırları ilişki ayarları gereği hekimle birlikte silinir.
        _context.Veterinarians.Remove(existing);
        await _context.SaveChangesAsync();

        if (existing.UserId is not null)
        {
            var user = await _userManager.FindByIdAsync(existing.UserId);
            if (user is not null)
            {
                var deleteResult = await _userManager.DeleteAsync(user);
                if (!deleteResult.Succeeded)
                {
                    return ServiceResult.Fail(JoinErrors(deleteResult));
                }
            }
        }

        await transaction.CommitAsync();
        return ServiceResult.Ok();
    }

    /// <summary>
    /// Formda seçilen uzmanlık ve hizmetleri veritabanından yükler.
    /// Hizmetlerin tamamı hekimin kliniğine ait olmalıdır.
    /// </summary>
    private async Task<ServiceResult<SelectedItems>> LoadSelectionAsync(
        int clinicId,
        IEnumerable<int> specialtyIds,
        IEnumerable<int> serviceTypeIds)
    {
        if (!await _context.Clinics.AnyAsync(c => c.Id == clinicId))
        {
            return ServiceResult<SelectedItems>.NotFound("Seçilen klinik bulunamadı.");
        }

        var specialtyIdList = specialtyIds.Distinct().ToList();
        var serviceTypeIdList = serviceTypeIds.Distinct().ToList();

        var specialties = await _context.Specialties
            .Where(s => specialtyIdList.Contains(s.Id))
            .ToListAsync();

        if (specialties.Count != specialtyIdList.Count)
        {
            return ServiceResult<SelectedItems>.Fail("Seçilen uzmanlık alanlarından biri bulunamadı.");
        }

        var serviceTypes = await _context.ServiceTypes
            .Where(s => serviceTypeIdList.Contains(s.Id))
            .ToListAsync();

        if (serviceTypes.Count != serviceTypeIdList.Count)
        {
            return ServiceResult<SelectedItems>.Fail("Seçilen hizmetlerden biri bulunamadı.");
        }

        if (serviceTypes.Any(s => s.ClinicId != clinicId))
        {
            return ServiceResult<SelectedItems>.Fail("Hekim yalnızca çalıştığı kliniğin hizmetlerini verebilir.");
        }

        return ServiceResult<SelectedItems>.Ok(new SelectedItems(specialties, serviceTypes));
    }

    private async Task<ServiceResult> UpdateAccountAsync(ApplicationUser user, Veterinarian veterinarian, string? newPassword)
    {
        user.FirstName = veterinarian.FirstName;
        user.LastName = veterinarian.LastName;
        user.PhoneNumber = veterinarian.Phone;

        var updateResult = await _userManager.UpdateAsync(user);
        if (!updateResult.Succeeded)
        {
            return ServiceResult.Fail(JoinErrors(updateResult));
        }

        if (!string.IsNullOrEmpty(newPassword))
        {
            // Admin hekimin eski şifresini bilmez; şifre, Identity'nin sıfırlama belirteciyle değiştirilir.
            var token = await _userManager.GeneratePasswordResetTokenAsync(user);
            var resetResult = await _userManager.ResetPasswordAsync(user, token, newPassword);
            if (!resetResult.Succeeded)
            {
                return ServiceResult.Fail(JoinErrors(resetResult));
            }
        }

        return ServiceResult.Ok();
    }

    private static void Normalize(Veterinarian veterinarian)
    {
        veterinarian.FirstName = veterinarian.FirstName.Trim();
        veterinarian.LastName = veterinarian.LastName.Trim();
        veterinarian.Title = string.IsNullOrWhiteSpace(veterinarian.Title) ? null : veterinarian.Title.Trim();
        veterinarian.Phone = string.IsNullOrWhiteSpace(veterinarian.Phone) ? null : veterinarian.Phone.Trim();
        veterinarian.Biography = string.IsNullOrWhiteSpace(veterinarian.Biography) ? null : veterinarian.Biography.Trim();
    }

    private static string JoinErrors(IdentityResult result) =>
        string.Join(" ", result.Errors.Select(e => e.Description));

    private sealed record SelectedItems(List<Specialty> Specialties, List<ServiceType> ServiceTypes);
}
