using VeterinaryPracticeManagementSystem.Models;
using VeterinaryPracticeManagementSystem.Services;

namespace VeterinaryPracticeManagementSystem.Infrastructure;

/// <summary>Evcil hayvan bilgilerini sayfalarda göstermek için yardımcılar.</summary>
public static class PetDisplay
{
    /// <summary>Yaşı "3 yaş 2 ay" veya "5 aylık" biçiminde verir.</summary>
    public static string AgeText(this Pet pet, DateOnly today)
    {
        var months = (today.Year - pet.BirthDate.Year) * 12 + today.Month - pet.BirthDate.Month;
        if (today.Day < pet.BirthDate.Day)
        {
            months--;
        }

        months = Math.Max(months, 0);
        if (months < 12)
        {
            return months == 0 ? "1 aydan küçük" : $"{months} aylık";
        }

        var years = months / 12;
        var remainder = months % 12;
        return remainder == 0 ? $"{years} yaş" : $"{years} yaş {remainder} ay";
    }

    /// <summary>
    /// Bugünden itibaren ilk yapılması gereken aşı (yoksa null).
    /// Aşı karnesiyle aynı hesabı kullanır: tekrarlanmış aşının eski dozu sayılmaz.
    /// </summary>
    public static Vaccination? NextVaccination(this Pet pet, DateOnly today)
    {
        return VaccinationSchedule.Build(pet, today).Upcoming.FirstOrDefault();
    }

    /// <summary>Sonraki doz tarihi geçmiş aşı sayısı.</summary>
    public static int OverdueVaccinationCount(this Pet pet, DateOnly today)
    {
        return VaccinationSchedule.Build(pet, today).Overdue.Count;
    }
}
