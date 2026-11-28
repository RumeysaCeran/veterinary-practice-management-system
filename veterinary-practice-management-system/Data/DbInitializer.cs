using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using VeterinaryPracticeManagementSystem.Models;

namespace VeterinaryPracticeManagementSystem.Data;

/// <summary>
/// Uygulama başlangıcında bekleyen migration'ları uygular ve temel rol, kullanıcı,
/// klinik, hizmet, hekim ve örnek hasta kayıtlarını (idempotent olarak) oluşturur.
/// </summary>
public static class DbInitializer
{
    public static async Task InitializeAsync(IServiceProvider serviceProvider)
    {
        using var scope = serviceProvider.CreateScope();
        var services = scope.ServiceProvider;

        var context = services.GetRequiredService<ApplicationDbContext>();
        var userManager = services.GetRequiredService<UserManager<ApplicationUser>>();
        var roleManager = services.GetRequiredService<RoleManager<IdentityRole>>();
        var configuration = services.GetRequiredService<IConfiguration>();
        var logger = services.GetRequiredService<ILoggerFactory>().CreateLogger("DbInitializer");

        try
        {
            await context.Database.MigrateAsync();

            await SeedRolesAsync(roleManager);
            var (vetUser1, vetUser2, memberUser) = await SeedUsersAsync(userManager, configuration);
            await SeedClinicDataAsync(context, vetUser1, vetUser2, memberUser);
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Veritabanı başlatma veya seed işlemi sırasında hata oluştu.");
            throw;
        }
    }

    private static async Task SeedRolesAsync(RoleManager<IdentityRole> roleManager)
    {
        foreach (var roleName in RoleNames.All)
        {
            if (!await roleManager.RoleExistsAsync(roleName))
            {
                await roleManager.CreateAsync(new IdentityRole(roleName));
            }
        }
    }

    private static async Task<(ApplicationUser Vet1, ApplicationUser Vet2, ApplicationUser Member)> SeedUsersAsync(
        UserManager<ApplicationUser> userManager,
        IConfiguration configuration)
    {
        var adminEmail = configuration["Seed:AdminEmail"] ?? "admin@vetklinik.com";
        var adminPassword = configuration["Seed:AdminPassword"] ?? "Admin123!";

        await EnsureUserAsync(
            userManager,
            adminEmail,
            adminPassword,
            "Sistem",
            "Yöneticisi",
            RoleNames.Admin);

        var vet1 = await EnsureUserAsync(
            userManager,
            "ayse.yilmaz@vetklinik.com",
            configuration["Seed:DefaultVetPassword"] ?? "Vet123!",
            "Ayşe",
            "Yılmaz",
            RoleNames.Veterinarian);

        var vet2 = await EnsureUserAsync(
            userManager,
            "mehmet.kaya@vetklinik.com",
            configuration["Seed:DefaultVetPassword"] ?? "Vet123!",
            "Mehmet",
            "Kaya",
            RoleNames.Veterinarian);

        var member = await EnsureUserAsync(
            userManager,
            "zeynep.demir@ornek.com",
            configuration["Seed:DefaultMemberPassword"] ?? "Uye123!",
            "Zeynep",
            "Demir",
            RoleNames.Member);

        return (vet1, vet2, member);
    }

    private static async Task<ApplicationUser> EnsureUserAsync(
        UserManager<ApplicationUser> userManager,
        string email,
        string password,
        string firstName,
        string lastName,
        string role)
    {
        var user = await userManager.FindByEmailAsync(email);
        if (user is null)
        {
            user = new ApplicationUser
            {
                UserName = email,
                Email = email,
                FirstName = firstName,
                LastName = lastName,
                EmailConfirmed = true
            };

            var createResult = await userManager.CreateAsync(user, password);
            if (!createResult.Succeeded)
            {
                var errors = string.Join(", ", createResult.Errors.Select(e => e.Description));
                throw new InvalidOperationException($"Seed kullanıcısı oluşturulamadı ({email}): {errors}");
            }
        }

        if (!await userManager.IsInRoleAsync(user, role))
        {
            await userManager.AddToRoleAsync(user, role);
        }

        return user;
    }

    private static async Task SeedClinicDataAsync(
        ApplicationDbContext context,
        ApplicationUser vetUser1,
        ApplicationUser vetUser2,
        ApplicationUser memberUser)
    {
        if (await context.Clinics.AnyAsync())
        {
            return;
        }

        var clinic = new Clinic
        {
            Name = "Pati Dostu Veteriner Kliniği",
            Address = "Atatürk Mah. Çiçek Cad. No: 42, Kadıköy / İstanbul",
            Phone = "0216 555 01 01",
            Email = "info@vetklinik.com",
            Description = "Küçük ve egzotik hayvanlar için kapsamlı muayene, aşılama, cerrahi ve bakım hizmetleri.",
            IsActive = true
        };
        context.Clinics.Add(clinic);
        await context.SaveChangesAsync();

        var workingHours = new List<ClinicWorkingHour>
        {
            new() { ClinicId = clinic.Id, DayOfWeek = DayOfWeek.Monday, OpenTime = new TimeOnly(9, 0), CloseTime = new TimeOnly(19, 0) },
            new() { ClinicId = clinic.Id, DayOfWeek = DayOfWeek.Tuesday, OpenTime = new TimeOnly(9, 0), CloseTime = new TimeOnly(19, 0) },
            new() { ClinicId = clinic.Id, DayOfWeek = DayOfWeek.Wednesday, OpenTime = new TimeOnly(9, 0), CloseTime = new TimeOnly(19, 0) },
            new() { ClinicId = clinic.Id, DayOfWeek = DayOfWeek.Thursday, OpenTime = new TimeOnly(9, 0), CloseTime = new TimeOnly(19, 0) },
            new() { ClinicId = clinic.Id, DayOfWeek = DayOfWeek.Friday, OpenTime = new TimeOnly(9, 0), CloseTime = new TimeOnly(19, 0) },
            new() { ClinicId = clinic.Id, DayOfWeek = DayOfWeek.Saturday, OpenTime = new TimeOnly(10, 0), CloseTime = new TimeOnly(16, 0) },
            new() { ClinicId = clinic.Id, DayOfWeek = DayOfWeek.Sunday, OpenTime = new TimeOnly(9, 0), CloseTime = new TimeOnly(17, 0), IsClosed = true }
        };
        context.ClinicWorkingHours.AddRange(workingHours);

        var specSmallAnimal = new Specialty { Name = "Küçük Hayvan", Description = "Kedi ve köpek iç hastalıkları ile koruyucu hekimlik." };
        var specSurgery = new Specialty { Name = "Cerrahi", Description = "Yumuşak doku ve ortopedik cerrahi müdahaleler." };
        var specExotic = new Specialty { Name = "Egzotik Hayvan", Description = "Kuş, tavşan, kemirgen ve sürüngen sağlığı." };
        var specDermatology = new Specialty { Name = "Dermatoloji", Description = "Deri, tüy ve alerji hastalıkları." };
        var specDental = new Specialty { Name = "Diş Sağlığı", Description = "Ağız ve diş bakımı ile tartar temizliği." };
        context.Specialties.AddRange(specSmallAnimal, specSurgery, specExotic, specDermatology, specDental);

        var svcExam = new ServiceType
        {
            ClinicId = clinic.Id,
            Name = "Genel Muayene",
            Description = "Kapsamlı fiziksel muayene ve sağlık değerlendirmesi.",
            DurationMinutes = 30,
            Price = 650m,
            IsActive = true
        };
        var svcVaccine = new ServiceType
        {
            ClinicId = clinic.Id,
            Name = "Aşı Uygulaması",
            Description = "Periyodik koruyucu aşı uygulaması ve takip kaydı.",
            DurationMinutes = 20,
            Price = 500m,
            IsActive = true
        };
        var svcNeuter = new ServiceType
        {
            ClinicId = clinic.Id,
            Name = "Kısırlaştırma",
            Description = "Operasyon öncesi kontrol ve cerrahi kısırlaştırma işlemi.",
            DurationMinutes = 90,
            Price = 3500m,
            IsActive = true
        };
        var svcDental = new ServiceType
        {
            ClinicId = clinic.Id,
            Name = "Diş Temizliği",
            Description = "Ultrasonik diş taşı temizliği ve ağız bakımı.",
            DurationMinutes = 45,
            Price = 1800m,
            IsActive = true
        };
        var svcGrooming = new ServiceType
        {
            ClinicId = clinic.Id,
            Name = "Tıraş ve Bakım",
            Description = "Hijyenik tüy kesimi, banyo, kulak ve tırnak bakımı.",
            DurationMinutes = 60,
            Price = 900m,
            IsActive = true
        };
        context.ServiceTypes.AddRange(svcExam, svcVaccine, svcNeuter, svcDental, svcGrooming);
        await context.SaveChangesAsync();

        var vet1 = new Veterinarian
        {
            FirstName = "Ayşe",
            LastName = "Yılmaz",
            Title = "Vet. Hek.",
            Phone = "0532 100 01 01",
            Biography = "Küçük hayvan hastalıkları ve cerrahi alanında 8 yıllık klinik deneyime sahiptir.",
            ClinicId = clinic.Id,
            UserId = vetUser1.Id,
            IsActive = true,
            Specialties = new List<Specialty> { specSmallAnimal, specSurgery },
            ServiceTypes = new List<ServiceType> { svcExam, svcVaccine, svcNeuter }
        };

        var vet2 = new Veterinarian
        {
            FirstName = "Mehmet",
            LastName = "Kaya",
            Title = "Uzm. Vet. Hek.",
            Phone = "0532 100 02 02",
            Biography = "Egzotik hayvanlar, dermatoloji ve diş sağlığı alanlarında uzmanlaşmıştır.",
            ClinicId = clinic.Id,
            UserId = vetUser2.Id,
            IsActive = true,
            Specialties = new List<Specialty> { specExotic, specDermatology, specDental },
            ServiceTypes = new List<ServiceType> { svcExam, svcVaccine, svcDental, svcGrooming }
        };

        context.Veterinarians.AddRange(vet1, vet2);
        await context.SaveChangesAsync();

        var availabilities = new List<VeterinarianAvailability>();
        foreach (var day in new[] { DayOfWeek.Monday, DayOfWeek.Tuesday, DayOfWeek.Wednesday, DayOfWeek.Thursday, DayOfWeek.Friday })
        {
            availabilities.Add(new VeterinarianAvailability
            {
                VeterinarianId = vet1.Id,
                DayOfWeek = day,
                StartTime = new TimeOnly(9, 0),
                EndTime = new TimeOnly(12, 0)
            });
            availabilities.Add(new VeterinarianAvailability
            {
                VeterinarianId = vet1.Id,
                DayOfWeek = day,
                StartTime = new TimeOnly(13, 0),
                EndTime = new TimeOnly(18, 0)
            });

            availabilities.Add(new VeterinarianAvailability
            {
                VeterinarianId = vet2.Id,
                DayOfWeek = day,
                StartTime = new TimeOnly(10, 0),
                EndTime = new TimeOnly(13, 0)
            });
            availabilities.Add(new VeterinarianAvailability
            {
                VeterinarianId = vet2.Id,
                DayOfWeek = day,
                StartTime = new TimeOnly(14, 0),
                EndTime = new TimeOnly(18, 30)
            });
        }

        availabilities.Add(new VeterinarianAvailability
        {
            VeterinarianId = vet2.Id,
            DayOfWeek = DayOfWeek.Saturday,
            StartTime = new TimeOnly(10, 0),
            EndTime = new TimeOnly(15, 0)
        });

        context.VeterinarianAvailabilities.AddRange(availabilities);

        var today = DateOnly.FromDateTime(DateTime.Today);
        var pamuk = new Pet
        {
            Name = "Pamuk",
            Species = Species.Cat,
            Breed = "British Shorthair",
            Gender = PetGender.Female,
            BirthDate = today.AddYears(-3),
            Weight = 4.20m,
            Notes = "Sakin mizaçlı, iç mekân kedisi.",
            OwnerId = memberUser.Id
        };

        var karabas = new Pet
        {
            Name = "Karabaş",
            Species = Species.Dog,
            Breed = "Golden Retriever",
            Gender = PetGender.Male,
            BirthDate = today.AddYears(-4),
            Weight = 28.50m,
            Notes = "Düzenli yürüyüş yapıyor, tavuklu mamaya hassasiyeti var.",
            OwnerId = memberUser.Id
        };

        context.Pets.AddRange(pamuk, karabas);
        await context.SaveChangesAsync();

        context.Vaccinations.AddRange(
            new Vaccination
            {
                PetId = pamuk.Id,
                VaccineName = "Karma Aşı (FVRCP)",
                AdministeredDate = today.AddMonths(-11),
                NextDueDate = today.AddMonths(1),
                VeterinarianId = vet1.Id,
                Notes = "Yıllık rapel dozu planlandı."
            },
            new Vaccination
            {
                PetId = pamuk.Id,
                VaccineName = "Kuduz Aşısı",
                AdministeredDate = today.AddMonths(-6),
                NextDueDate = today.AddMonths(6),
                VeterinarianId = vet1.Id
            },
            new Vaccination
            {
                PetId = karabas.Id,
                VaccineName = "Kuduz Aşısı",
                AdministeredDate = today.AddMonths(-10),
                NextDueDate = today.AddMonths(2),
                VeterinarianId = vet2.Id
            });

        await context.SaveChangesAsync();
    }
}
