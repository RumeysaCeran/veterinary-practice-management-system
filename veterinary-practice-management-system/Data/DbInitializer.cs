using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using VeterinaryPracticeManagementSystem.Infrastructure;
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
            await SeedDemoActivityAsync(context, userManager, configuration);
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
        var adminEmail = configuration["Seed:AdminEmail"] ?? "b241210370@sakarya.edu.tr";
        var adminPassword = configuration["Seed:AdminPassword"] ?? "sau";

        await EnsureAdminAsync(userManager, adminEmail, adminPassword);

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

    /// <summary>
    /// Proje teslimi için istenen yönetici hesabını hazırlar.
    /// İstenen "sau" parolası, üyelere uygulanan parola kurallarını (en az 6 karakter, rakam, büyük harf)
    /// karşılamadığı için parola doğrulayıcılar atlanarak yalnızca bu hesapta doğrudan özetlenip kaydedilir.
    /// Üye kaydı ve parola değiştirme işlemlerinde kurallar aynen geçerlidir.
    /// Daha önceki sürümde oluşturulan admin@vetklinik.com hesabı varsa yeni e-postaya taşınır,
    /// böylece mevcut veritabanında ikinci bir yönetici oluşmaz.
    /// </summary>
    private static async Task EnsureAdminAsync(
        UserManager<ApplicationUser> userManager,
        string email,
        string password)
    {
        const string legacyAdminEmail = "admin@vetklinik.com";

        var user = await userManager.FindByEmailAsync(email);
        if (user is null)
        {
            user = await userManager.FindByEmailAsync(legacyAdminEmail);
            if (user is not null)
            {
                user.Email = email;
                user.UserName = email;
                user.PasswordHash = userManager.PasswordHasher.HashPassword(user, password);
                user.LockoutEnd = null;
                user.AccessFailedCount = 0;
                ThrowIfFailed(await userManager.UpdateAsync(user), email);
                await userManager.UpdateSecurityStampAsync(user);
            }
            else
            {
                user = new ApplicationUser
                {
                    UserName = email,
                    Email = email,
                    FirstName = "Sistem",
                    LastName = "Yöneticisi",
                    EmailConfirmed = true
                };
                user.PasswordHash = userManager.PasswordHasher.HashPassword(user, password);
                ThrowIfFailed(await userManager.CreateAsync(user), email);
            }
        }

        if (!await userManager.IsInRoleAsync(user, RoleNames.Admin))
        {
            await userManager.AddToRoleAsync(user, RoleNames.Admin);
        }
    }

    private static void ThrowIfFailed(IdentityResult result, string email)
    {
        if (!result.Succeeded)
        {
            var errors = string.Join(", ", result.Errors.Select(e => e.Description));
            throw new InvalidOperationException($"Yönetici hesabı hazırlanamadı ({email}): {errors}");
        }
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
            Notes = "Sakin mizaçlı, iç mekan kedisi.",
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

    /// <summary>
    /// Sunum için örnek hareket verisi: ikinci bir üye ve hayvanları, farklı durumlarda randevular
    /// (tamamlanmış + muayene notlu, reddedilmiş, iptal edilmiş, onaylı ve bekleyen), gecikmiş bir aşı.
    /// Böylece panolar, ciro raporu, aşı takvimi ve MCP araçları ilk açılışta boş görünmez.
    /// Veritabanında hiç randevu yoksa çalışır; kullanıcının kendi girdiği randevular varsa dokunmaz.
    /// Tarihler bugüne göre hesaplanır: geçmiş randevular önceki haftalarda, gelecekler sonraki haftada.
    /// </summary>
    private static async Task SeedDemoActivityAsync(
        ApplicationDbContext context,
        UserManager<ApplicationUser> userManager,
        IConfiguration configuration)
    {
        if (await context.Appointments.AnyAsync())
        {
            return;
        }

        var vet1 = await context.Veterinarians.FirstOrDefaultAsync(v => v.User!.Email == "ayse.yilmaz@vetklinik.com");
        var vet2 = await context.Veterinarians.FirstOrDefaultAsync(v => v.User!.Email == "mehmet.kaya@vetklinik.com");
        var services = await context.ServiceTypes.ToDictionaryAsync(s => s.Name);
        var zeynep = await userManager.FindByEmailAsync("zeynep.demir@ornek.com");

        // Temel seed verisi kullanıcı tarafından değiştirildiyse örnek veri eklenmez.
        string[] serviceNames = ["Genel Muayene", "Aşı Uygulaması", "Kısırlaştırma", "Diş Temizliği", "Tıraş ve Bakım"];
        if (vet1 is null || vet2 is null || zeynep is null || serviceNames.Any(n => !services.ContainsKey(n)))
        {
            return;
        }

        var pamuk = await context.Pets.FirstOrDefaultAsync(p => p.OwnerId == zeynep.Id && p.Name == "Pamuk");
        var karabas = await context.Pets.FirstOrDefaultAsync(p => p.OwnerId == zeynep.Id && p.Name == "Karabaş");
        if (pamuk is null || karabas is null)
        {
            return;
        }

        var can = await EnsureUserAsync(
            userManager,
            "can.ozturk@ornek.com",
            configuration["Seed:DefaultMemberPassword"] ?? "Uye123!",
            "Can",
            "Öztürk",
            RoleNames.Member);

        var today = DateOnly.FromDateTime(DateTime.Today);

        var boncuk = new Pet
        {
            Name = "Boncuk",
            Species = Species.Rabbit,
            Breed = "Hollanda Lop",
            Gender = PetGender.Female,
            BirthDate = today.AddYears(-2).AddMonths(-3),
            Weight = 1.80m,
            Notes = "Saman ağırlıklı besleniyor.",
            OwnerId = can.Id
        };
        var limon = new Pet
        {
            Name = "Limon",
            Species = Species.Bird,
            Breed = "Muhabbet Kuşu",
            Gender = PetGender.Male,
            BirthDate = today.AddYears(-1),
            Weight = 0.04m,
            OwnerId = can.Id
        };
        context.Pets.AddRange(boncuk, limon);
        await context.SaveChangesAsync();

        // weekOffset: 0 = bu hafta, -1 = geçen hafta, 1 = gelecek hafta. Hafta pazartesi başlar.
        var monday = today.AddDays(-TurkishText.MondayFirstOrder(today.DayOfWeek));
        DateTime At(int weekOffset, DayOfWeek day, int hour, int minute = 0) =>
            monday.AddDays(7 * weekOffset + TurkishText.MondayFirstOrder(day)).ToDateTime(new TimeOnly(hour, minute));

        Appointment Make(Pet pet, Veterinarian vet, string serviceName, DateTime start, AppointmentStatus status, string? ownerNote = null)
        {
            var service = services[serviceName];
            return new Appointment
            {
                PetId = pet.Id,
                VeterinarianId = vet.Id,
                ServiceTypeId = service.Id,
                StartTime = start,
                EndTime = start.AddMinutes(service.DurationMinutes),
                DurationMinutes = service.DurationMinutes,
                Price = service.Price,
                Status = status,
                OwnerNote = ownerNote,
                // Randevu, başlangıcından birkaç gün önce alınmış gibi görünsün.
                CreatedAt = DateTime.SpecifyKind(start.AddDays(-4), DateTimeKind.Local).ToUniversalTime(),
                StatusChangedAt = status == AppointmentStatus.Pending
                    ? null
                    : DateTime.SpecifyKind(start.AddDays(status == AppointmentStatus.Completed ? 0 : -2), DateTimeKind.Local).ToUniversalTime()
            };
        }

        // Saatler hekimlerin müsaitlik aralıklarına uyar ve birbiriyle çakışmaz.
        var pamukCheckup = Make(pamuk, vet1, "Genel Muayene", At(-3, DayOfWeek.Tuesday, 10, 0), AppointmentStatus.Completed, "Son günlerde iştahı azaldı.");
        var karabasVaccine = Make(karabas, vet1, "Aşı Uygulaması", At(-2, DayOfWeek.Wednesday, 14, 0), AppointmentStatus.Completed);
        var boncukCheckup = Make(boncuk, vet2, "Genel Muayene", At(-2, DayOfWeek.Thursday, 11, 0), AppointmentStatus.Completed);
        var karabasDental = Make(karabas, vet2, "Diş Temizliği", At(-1, DayOfWeek.Monday, 15, 0), AppointmentStatus.Completed);
        var pamukNeuter = Make(pamuk, vet1, "Kısırlaştırma", At(-2, DayOfWeek.Friday, 13, 0), AppointmentStatus.Rejected);
        pamukNeuter.RejectionReason = "Operasyon öncesi kan tahlili gerekiyor. Lütfen önce genel muayene randevusu alın.";
        var limonGrooming = Make(limon, vet2, "Tıraş ve Bakım", At(-1, DayOfWeek.Friday, 10, 0), AppointmentStatus.Cancelled);

        var pamukVaccine = Make(pamuk, vet1, "Aşı Uygulaması", At(1, DayOfWeek.Tuesday, 9, 30), AppointmentStatus.Approved);
        var karabasCheckup = Make(karabas, vet1, "Genel Muayene", At(1, DayOfWeek.Wednesday, 13, 30), AppointmentStatus.Pending, "Sol arka bacağını zaman zaman aksatıyor.");
        var boncukDental = Make(boncuk, vet2, "Diş Temizliği", At(1, DayOfWeek.Thursday, 10, 30), AppointmentStatus.Pending, "Dişleri uzamış olabilir.");
        var limonCheckup = Make(limon, vet2, "Genel Muayene", At(1, DayOfWeek.Friday, 14, 0), AppointmentStatus.Approved);

        context.Appointments.AddRange(
            pamukCheckup, karabasVaccine, boncukCheckup, karabasDental, pamukNeuter, limonGrooming,
            pamukVaccine, karabasCheckup, boncukDental, limonCheckup);
        await context.SaveChangesAsync();

        context.ExaminationNotes.AddRange(
            new ExaminationNote
            {
                AppointmentId = pamukCheckup.Id,
                Findings = "Genel durum iyi. Ağız içinde hafif diş eti kızarıklığı.",
                Diagnosis = "Hafif gingivit",
                Treatment = "Ağız içi antiseptik jel uygulandı.",
                Recommendations = "Islak mama oranı artırılsın; 3 ay sonra diş kontrolü.",
                MeasuredWeight = 4.20m
            },
            new ExaminationNote
            {
                AppointmentId = karabasVaccine.Id,
                Findings = "Aşı öncesi muayene normal, ateş yok.",
                Treatment = "Kuduz aşısı uygulandı.",
                MeasuredWeight = 29.10m
            },
            new ExaminationNote
            {
                AppointmentId = boncukCheckup.Id,
                Findings = "Kesici dişlerde hafif uzama, tüyler parlak.",
                Diagnosis = "Diş uzaması (başlangıç)",
                Recommendations = "Saman miktarı artırılsın; diş kontrolü için randevu alınsın.",
                MeasuredWeight = 1.80m
            },
            new ExaminationNote
            {
                AppointmentId = karabasDental.Id,
                Findings = "Azı dişlerinde orta düzey diş taşı.",
                Treatment = "Ultrasonik diş taşı temizliği yapıldı.",
                Recommendations = "Diş temizleme ödül maması verilebilir.",
                MeasuredWeight = 29.40m
            });

        // Karabaş'ın karma aşısı gecikmiş görünsün (aşı takviminde "Gecikmiş" olarak listelenir).
        context.Vaccinations.AddRange(
            new Vaccination
            {
                PetId = karabas.Id,
                VaccineName = "Karma Aşı (DHPPi)",
                AdministeredDate = today.AddMonths(-13),
                NextDueDate = today.AddMonths(-1),
                VeterinarianId = vet1.Id
            },
            new Vaccination
            {
                PetId = boncuk.Id,
                VaccineName = "RHD (Tavşan Kanamalı Hastalık)",
                AdministeredDate = today.AddMonths(-5),
                NextDueDate = today.AddMonths(7),
                VeterinarianId = vet2.Id
            });

        await context.SaveChangesAsync();
    }
}
