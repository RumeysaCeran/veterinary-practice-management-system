using System.ComponentModel.DataAnnotations;
using VeterinaryPracticeManagementSystem.Models;

namespace VeterinaryPracticeManagementSystem.Areas.Admin.Models;

/// <summary>Uzmanlık alanı ekleme ve düzenleme formu.</summary>
public class SpecialtyFormModel
{
    [Required(ErrorMessage = "{0} alanı zorunludur.")]
    [StringLength(100, ErrorMessage = "{0} en fazla {1} karakter olabilir.")]
    [Display(Name = "Uzmanlık Alanı")]
    public string Name { get; set; } = string.Empty;

    [StringLength(500, ErrorMessage = "{0} en fazla {1} karakter olabilir.")]
    [Display(Name = "Açıklama")]
    public string? Description { get; set; }

    public static SpecialtyFormModel FromEntity(Specialty specialty) => new()
    {
        Name = specialty.Name,
        Description = specialty.Description
    };

    public Specialty ToEntity(int id = 0) => new()
    {
        Id = id,
        Name = Name,
        Description = Description
    };
}
