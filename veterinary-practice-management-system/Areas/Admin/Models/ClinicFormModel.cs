using System.ComponentModel.DataAnnotations;
using VeterinaryPracticeManagementSystem.Models;

namespace VeterinaryPracticeManagementSystem.Areas.Admin.Models;

/// <summary>Klinik ekleme ve düzenleme formu.</summary>
public class ClinicFormModel
{
    [Required(ErrorMessage = "{0} alanı zorunludur.")]
    [StringLength(100, ErrorMessage = "{0} en fazla {1} karakter olabilir.")]
    [Display(Name = "Klinik Adı")]
    public string Name { get; set; } = string.Empty;

    [Required(ErrorMessage = "{0} alanı zorunludur.")]
    [StringLength(250, ErrorMessage = "{0} en fazla {1} karakter olabilir.")]
    [Display(Name = "Adres")]
    public string Address { get; set; } = string.Empty;

    [Required(ErrorMessage = "{0} alanı zorunludur.")]
    [Phone(ErrorMessage = "Geçerli bir telefon numarası giriniz.")]
    [StringLength(20, ErrorMessage = "{0} en fazla {1} karakter olabilir.")]
    [Display(Name = "Telefon")]
    public string Phone { get; set; } = string.Empty;

    [EmailAddress(ErrorMessage = "Geçerli bir e-posta adresi giriniz.")]
    [StringLength(100, ErrorMessage = "{0} en fazla {1} karakter olabilir.")]
    [Display(Name = "E-posta")]
    public string? Email { get; set; }

    [StringLength(1000, ErrorMessage = "{0} en fazla {1} karakter olabilir.")]
    [Display(Name = "Açıklama")]
    public string? Description { get; set; }

    [Display(Name = "Aktif")]
    public bool IsActive { get; set; } = true;

    public static ClinicFormModel FromEntity(Clinic clinic) => new()
    {
        Name = clinic.Name,
        Address = clinic.Address,
        Phone = clinic.Phone,
        Email = clinic.Email,
        Description = clinic.Description,
        IsActive = clinic.IsActive
    };

    public Clinic ToEntity(int id = 0) => new()
    {
        Id = id,
        Name = Name,
        Address = Address,
        Phone = Phone,
        Email = Email,
        Description = Description,
        IsActive = IsActive
    };
}
