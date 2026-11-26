using System.ComponentModel.DataAnnotations;

namespace VeterinaryPracticeManagementSystem.Models;

/// <summary>Randevunun yaşam döngüsündeki durumu.</summary>
public enum AppointmentStatus
{
    [Display(Name = "Bekliyor")]
    Pending = 0,

    [Display(Name = "Onaylandı")]
    Approved = 1,

    [Display(Name = "Reddedildi")]
    Rejected = 2,

    [Display(Name = "Tamamlandı")]
    Completed = 3,

    [Display(Name = "İptal Edildi")]
    Cancelled = 4
}

/// <summary>Evcil hayvanın türü.</summary>
public enum Species
{
    [Display(Name = "Kedi")]
    Cat = 0,

    [Display(Name = "Köpek")]
    Dog = 1,

    [Display(Name = "Kuş")]
    Bird = 2,

    [Display(Name = "Tavşan")]
    Rabbit = 3,

    [Display(Name = "Kemirgen")]
    Rodent = 4,

    [Display(Name = "Sürüngen")]
    Reptile = 5,

    [Display(Name = "Balık")]
    Fish = 6,

    [Display(Name = "Diğer")]
    Other = 99
}

/// <summary>Evcil hayvanın cinsiyeti.</summary>
public enum PetGender
{
    [Display(Name = "Bilinmiyor")]
    Unknown = 0,

    [Display(Name = "Erkek")]
    Male = 1,

    [Display(Name = "Dişi")]
    Female = 2
}
