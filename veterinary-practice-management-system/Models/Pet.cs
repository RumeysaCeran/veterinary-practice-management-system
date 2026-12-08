using System.ComponentModel.DataAnnotations;

namespace VeterinaryPracticeManagementSystem.Models;

/// <summary>Hayvan sahibine (Üye) ait evcil hayvan.</summary>
public class Pet : IValidatableObject
{
    public int Id { get; set; }

    [Required(ErrorMessage = "{0} alanı zorunludur.")]
    [StringLength(50, ErrorMessage = "{0} en fazla {1} karakter olabilir.")]
    [Display(Name = "Adı")]
    public string Name { get; set; } = string.Empty;

    [Display(Name = "Tür")]
    public Species Species { get; set; }

    [StringLength(50, ErrorMessage = "{0} en fazla {1} karakter olabilir.")]
    [Display(Name = "Irk")]
    public string? Breed { get; set; }

    [Display(Name = "Cinsiyet")]
    public PetGender Gender { get; set; }

    [DataType(DataType.Date)]
    [Display(Name = "Doğum Tarihi")]
    public DateOnly BirthDate { get; set; }

    [Range(typeof(decimal), "0.01", "1000", ParseLimitsInInvariantCulture = true, ErrorMessage = "{0} {1} ile {2} kg arasında olmalıdır.")]
    [Display(Name = "Kilo (kg)")]
    public decimal Weight { get; set; }

    /// <summary>wwwroot/uploads altındaki fotoğrafın yolu (isteğe bağlı).</summary>
    [StringLength(255)]
    [Display(Name = "Fotoğraf")]
    public string? PhotoPath { get; set; }

    [StringLength(1000, ErrorMessage = "{0} en fazla {1} karakter olabilir.")]
    [Display(Name = "Notlar")]
    public string? Notes { get; set; }

    /// <summary>Hayvanın sahibi. Yetki kontrolleri bu alan üzerinden yapılır.</summary>
    public string OwnerId { get; set; } = string.Empty;
    public ApplicationUser? Owner { get; set; }

    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    public ICollection<Vaccination> Vaccinations { get; set; } = new List<Vaccination>();
    public ICollection<Appointment> Appointments { get; set; } = new List<Appointment>();

    public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
    {
        if (BirthDate > DateOnly.FromDateTime(DateTime.Today))
        {
            yield return new ValidationResult(
                "Doğum tarihi bugünden sonra olamaz.",
                new[] { nameof(BirthDate) });
        }
    }
}
