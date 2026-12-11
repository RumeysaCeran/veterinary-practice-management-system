using VeterinaryPracticeManagementSystem.Infrastructure;
using VeterinaryPracticeManagementSystem.Models;

namespace VeterinaryPracticeManagementSystem.Services;

/// <summary>
/// Bir evcil hayvanın aşı karnesi: tüm geçmiş, yaklaşan dozlar ve geciken dozlar.
/// Yalnızca hesaplama yapar, veritabanına erişmez; sayfalar, API ve MCP aynı hesabı kullanır.
/// </summary>
public class VaccinationSchedule
{
    public required Pet Pet { get; init; }

    /// <summary>Yapılmış tüm aşılar, en yeniden eskiye.</summary>
    public required List<Vaccination> History { get; init; }

    /// <summary>Sonraki dozu bugün veya ileride olan aşılar, en yakından uzağa.</summary>
    public required List<Vaccination> Upcoming { get; init; }

    /// <summary>Sonraki doz tarihi geçmiş ve henüz yapılmamış aşılar.</summary>
    public required List<Vaccination> Overdue { get; init; }

    /// <param name="pet">Aşı kayıtları (Vaccinations) yüklenmiş hayvan.</param>
    public static VaccinationSchedule Build(Pet pet, DateOnly today)
    {
        // Aynı aşı tekrar yapıldığında eski kaydın "sonraki doz" tarihi artık geçerli değildir.
        // Bu yüzden her aşı adı için yalnızca en son yapılan kayda bakılır.
        var latestPerVaccine = pet.Vaccinations
            .GroupBy(v => TurkishText.ToComparisonKey(v.VaccineName))
            .Select(g => g.OrderByDescending(v => v.AdministeredDate).ThenByDescending(v => v.Id).First())
            .Where(v => v.NextDueDate.HasValue)
            .ToList();

        return new VaccinationSchedule
        {
            Pet = pet,
            History = pet.Vaccinations
                .OrderByDescending(v => v.AdministeredDate)
                .ThenByDescending(v => v.Id)
                .ToList(),
            Upcoming = latestPerVaccine
                .Where(v => v.NextDueDate!.Value >= today)
                .OrderBy(v => v.NextDueDate)
                .ToList(),
            Overdue = latestPerVaccine
                .Where(v => v.NextDueDate!.Value < today)
                .OrderBy(v => v.NextDueDate)
                .ToList()
        };
    }
}
