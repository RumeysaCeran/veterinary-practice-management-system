using System.ComponentModel.DataAnnotations;

namespace VeterinaryPracticeManagementSystem.Models;

/// <summary>Evcil hayvana yapılan bir aşının kaydı.</summary>
public class Vaccination : IValidatableObject
{
    public int Id { get; set; }

    [Display(Name = "Evcil Hayvan")]
    public int PetId { get; set; }
    public Pet? Pet { get; set; }

    [Required(ErrorMessage = "{0} alanı zorunludur.")]
    [StringLength(100, ErrorMessage = "{0} en fazla {1} karakter olabilir.")]
    [Display(Name = "Aşı Adı")]
    public string VaccineName { get; set; } = string.Empty;

    [DataType(DataType.Date)]
    [Display(Name = "Yapıldığı Tarih")]
    public DateOnly AdministeredDate { get; set; }

    /// <summary>Bir sonraki doz tarihi. Tek dozluk aşılarda boş kalabilir.</summary>
    [DataType(DataType.Date)]
    [Display(Name = "Sonraki Doz Tarihi")]
    public DateOnly? NextDueDate { get; set; }

    /// <summary>Aşıyı yapan hekim (isteğe bağlı; başka klinikte yapılan aşılar da girilebilir).</summary>
    [Display(Name = "Hekim")]
    public int? VeterinarianId { get; set; }
    public Veterinarian? Veterinarian { get; set; }

    [StringLength(500, ErrorMessage = "{0} en fazla {1} karakter olabilir.")]
    [Display(Name = "Notlar")]
    public string? Notes { get; set; }

    public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
    {
        if (AdministeredDate > DateOnly.FromDateTime(DateTime.Today))
        {
            yield return new ValidationResult(
                "Aşının yapıldığı tarih bugünden sonra olamaz.",
                new[] { nameof(AdministeredDate) });
        }

        if (NextDueDate.HasValue && NextDueDate.Value <= AdministeredDate)
        {
            yield return new ValidationResult(
                "Sonraki doz tarihi, aşının yapıldığı tarihten sonra olmalıdır.",
                new[] { nameof(NextDueDate) });
        }
    }
}
