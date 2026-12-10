using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc.ModelBinding;

namespace VeterinaryPracticeManagementSystem.Models.ViewModels;

/// <summary>
/// Evcil hayvan ekleme ve düzenleme formu. Sahip (OwnerId) bilinçli olarak formda yoktur;
/// her zaman giriş yapan kullanıcıdan alınır.
/// </summary>
public class PetFormModel : IValidatableObject
{
    [Required(ErrorMessage = "{0} alanı zorunludur.")]
    [StringLength(50, ErrorMessage = "{0} en fazla {1} karakter olabilir.")]
    [Display(Name = "Adı")]
    public string Name { get; set; } = string.Empty;

    [Required(ErrorMessage = "{0} seçiniz.")]
    [Display(Name = "Tür")]
    public Species? Species { get; set; }

    [StringLength(50, ErrorMessage = "{0} en fazla {1} karakter olabilir.")]
    [Display(Name = "Irk")]
    public string? Breed { get; set; }

    [Display(Name = "Cinsiyet")]
    public PetGender Gender { get; set; }

    [Required(ErrorMessage = "{0} alanı zorunludur.")]
    [DataType(DataType.Date)]
    [Display(Name = "Doğum Tarihi")]
    public DateOnly? BirthDate { get; set; }

    [Required(ErrorMessage = "{0} alanı zorunludur.")]
    [Range(typeof(decimal), "0.01", "1000", ParseLimitsInInvariantCulture = true, ErrorMessage = "{0} {1} ile {2} kg arasında olmalıdır.")]
    [Display(Name = "Kilo (kg)")]
    public decimal? Weight { get; set; }

    [StringLength(1000, ErrorMessage = "{0} en fazla {1} karakter olabilir.")]
    [Display(Name = "Notlar")]
    public string? Notes { get; set; }

    [Display(Name = "Fotoğraf")]
    public IFormFile? Photo { get; set; }

    [Display(Name = "Mevcut fotoğrafı kaldır")]
    public bool RemovePhoto { get; set; }

    /// <summary>Düzenleme sayfasında gösterilen mevcut fotoğraf. Formdan gelmez.</summary>
    [BindNever]
    public string? CurrentPhotoPath { get; set; }

    public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
    {
        if (BirthDate > DateOnly.FromDateTime(DateTime.Today))
        {
            yield return new ValidationResult("Doğum tarihi bugünden sonra olamaz.", [nameof(BirthDate)]);
        }
    }

    public static PetFormModel FromEntity(Pet pet) => new()
    {
        Name = pet.Name,
        Species = pet.Species,
        Breed = pet.Breed,
        Gender = pet.Gender,
        BirthDate = pet.BirthDate,
        Weight = pet.Weight,
        Notes = pet.Notes,
        CurrentPhotoPath = pet.PhotoPath
    };

    /// <summary>Yalnızca doğrulama başarılıysa çağrılır; zorunlu alanlar bu noktada doludur.</summary>
    public Pet ToEntity(int id, string? photoPath) => new()
    {
        Id = id,
        Name = Name,
        Species = Species!.Value,
        Breed = Breed,
        Gender = Gender,
        BirthDate = BirthDate!.Value,
        Weight = Weight!.Value,
        Notes = Notes,
        PhotoPath = photoPath
    };
}
