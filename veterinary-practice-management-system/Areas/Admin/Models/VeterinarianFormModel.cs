using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc.ModelBinding;
using VeterinaryPracticeManagementSystem.Models;

namespace VeterinaryPracticeManagementSystem.Areas.Admin.Models;

/// <summary>Hekim ekleme ve düzenleme formlarının ortak alanları.</summary>
public class VeterinarianFormModel
{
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

    [Required(ErrorMessage = "{0} seçiniz.")]
    [Display(Name = "Klinik")]
    public int? ClinicId { get; set; }

    [Display(Name = "Aktif")]
    public bool IsActive { get; set; } = true;

    /// <summary>İşaretlenen uzmanlık kutularının değerleri.</summary>
    public List<int> SpecialtyIds { get; set; } = [];

    /// <summary>İşaretlenen hizmet kutularının değerleri.</summary>
    public List<int> ServiceTypeIds { get; set; } = [];

    /// <summary>Formdaki seçenekler. Formdan gelmez, controller doldurur.</summary>
    [BindNever]
    public List<Clinic> Clinics { get; set; } = [];

    [BindNever]
    public List<Specialty> Specialties { get; set; } = [];

    [BindNever]
    public List<ServiceType> ServiceTypes { get; set; } = [];

    /// <summary>Yalnızca doğrulama başarılıysa çağrılır; ClinicId bu noktada doludur.</summary>
    public Veterinarian ToEntity(int id = 0) => new()
    {
        Id = id,
        FirstName = FirstName,
        LastName = LastName,
        Title = Title,
        Phone = Phone,
        Biography = Biography,
        ClinicId = ClinicId!.Value,
        IsActive = IsActive
    };
}

/// <summary>Yeni hekim formu: hekimin giriş yapacağı hesap da burada oluşturulur.</summary>
public class VeterinarianCreateModel : VeterinarianFormModel
{
    [Required(ErrorMessage = "{0} alanı zorunludur.")]
    [EmailAddress(ErrorMessage = "Geçerli bir e-posta adresi giriniz.")]
    [StringLength(100, ErrorMessage = "{0} en fazla {1} karakter olabilir.")]
    [Display(Name = "Giriş E-postası")]
    public string Email { get; set; } = string.Empty;

    [Required(ErrorMessage = "{0} alanı zorunludur.")]
    [StringLength(100, MinimumLength = 6, ErrorMessage = "{0} en az {2}, en fazla {1} karakter olmalıdır.")]
    [DataType(DataType.Password)]
    [Display(Name = "Şifre")]
    public string Password { get; set; } = string.Empty;

    [Required(ErrorMessage = "{0} alanı zorunludur.")]
    [DataType(DataType.Password)]
    [Compare(nameof(Password), ErrorMessage = "Şifreler eşleşmiyor.")]
    [Display(Name = "Şifre Tekrar")]
    public string ConfirmPassword { get; set; } = string.Empty;
}

/// <summary>Hekim düzenleme formu: e-posta değişmez, şifre isteğe bağlı olarak yenilenir.</summary>
public class VeterinarianEditModel : VeterinarianFormModel
{
    [BindNever]
    [Display(Name = "Giriş E-postası")]
    public string? AccountEmail { get; set; }

    [StringLength(100, MinimumLength = 6, ErrorMessage = "{0} en az {2}, en fazla {1} karakter olmalıdır.")]
    [DataType(DataType.Password)]
    [Display(Name = "Yeni Şifre")]
    public string? NewPassword { get; set; }

    [DataType(DataType.Password)]
    [Compare(nameof(NewPassword), ErrorMessage = "Şifreler eşleşmiyor.")]
    [Display(Name = "Yeni Şifre Tekrar")]
    public string? ConfirmNewPassword { get; set; }

    public static VeterinarianEditModel FromEntity(Veterinarian veterinarian) => new()
    {
        FirstName = veterinarian.FirstName,
        LastName = veterinarian.LastName,
        Title = veterinarian.Title,
        Phone = veterinarian.Phone,
        Biography = veterinarian.Biography,
        ClinicId = veterinarian.ClinicId,
        IsActive = veterinarian.IsActive,
        SpecialtyIds = veterinarian.Specialties.Select(s => s.Id).ToList(),
        ServiceTypeIds = veterinarian.ServiceTypes.Select(s => s.Id).ToList(),
        AccountEmail = veterinarian.User?.Email
    };
}
