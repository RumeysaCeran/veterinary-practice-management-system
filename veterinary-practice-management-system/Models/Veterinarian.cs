using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace VeterinaryPracticeManagementSystem.Models;

/// <summary>
/// Klinikte görev yapan veteriner hekim.
/// Hekimin sisteme giriş yapabilmesi için bir kullanıcı hesabına (ApplicationUser) bağlanır.
/// </summary>
public class Veterinarian
{
    public int Id { get; set; }

    [Required(ErrorMessage = "{0} alanı zorunludur.")]
    [StringLength(50, ErrorMessage = "{0} en fazla {1} karakter olabilir.")]
    [Display(Name = "Ad")]
    public string FirstName { get; set; } = string.Empty;

    [Required(ErrorMessage = "{0} alanı zorunludur.")]
    [StringLength(50, ErrorMessage = "{0} en fazla {1} karakter olabilir.")]
    [Display(Name = "Soyad")]
    public string LastName { get; set; } = string.Empty;

    [StringLength(50, ErrorMessage = "{0} en fazla {1} karakter olabilir.")]
    [Display(Name = "Unvan")]
    public string? Title { get; set; } = "Vet. Hek.";

    [Phone(ErrorMessage = "Geçerli bir telefon numarası giriniz.")]
    [StringLength(20, ErrorMessage = "{0} en fazla {1} karakter olabilir.")]
    [Display(Name = "Telefon")]
    public string? Phone { get; set; }

    [StringLength(1000, ErrorMessage = "{0} en fazla {1} karakter olabilir.")]
    [Display(Name = "Özgeçmiş")]
    public string? Biography { get; set; }

    [Display(Name = "Aktif")]
    public bool IsActive { get; set; } = true;

    [Display(Name = "Klinik")]
    public int ClinicId { get; set; }
    public Clinic? Clinic { get; set; }

    /// <summary>Hekimin giriş yaptığı kullanıcı hesabı (Veteriner rolünde).</summary>
    public string? UserId { get; set; }
    public ApplicationUser? User { get; set; }

    [NotMapped]
    [Display(Name = "Hekim")]
    public string FullName => string.IsNullOrWhiteSpace(Title)
        ? $"{FirstName} {LastName}"
        : $"{Title} {FirstName} {LastName}";

    /// <summary>Uzmanlık alanları (çoka çok).</summary>
    public ICollection<Specialty> Specialties { get; set; } = new List<Specialty>();

    /// <summary>Verebildiği hizmetler (çoka çok).</summary>
    public ICollection<ServiceType> ServiceTypes { get; set; } = new List<ServiceType>();

    public ICollection<VeterinarianAvailability> Availabilities { get; set; } = new List<VeterinarianAvailability>();
    public ICollection<Appointment> Appointments { get; set; } = new List<Appointment>();
}
