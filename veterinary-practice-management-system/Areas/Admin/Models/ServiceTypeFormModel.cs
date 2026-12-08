using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc.ModelBinding;
using Microsoft.AspNetCore.Mvc.Rendering;
using VeterinaryPracticeManagementSystem.Models;

namespace VeterinaryPracticeManagementSystem.Areas.Admin.Models;

/// <summary>
/// Hizmet ekleme ve düzenleme formu. Sayı alanları nullable'dır;
/// böylece boş bırakılan alan 0 sayılmaz ve Türkçe "zorunludur" mesajı verilir.
/// </summary>
public class ServiceTypeFormModel
{
    [Required(ErrorMessage = "{0} alanı zorunludur.")]
    [StringLength(100, ErrorMessage = "{0} en fazla {1} karakter olabilir.")]
    [Display(Name = "Hizmet Adı")]
    public string Name { get; set; } = string.Empty;

    [StringLength(500, ErrorMessage = "{0} en fazla {1} karakter olabilir.")]
    [Display(Name = "Açıklama")]
    public string? Description { get; set; }

    [Required(ErrorMessage = "{0} alanı zorunludur.")]
    [Range(5, 480, ErrorMessage = "{0} {1} ile {2} dakika arasında olmalıdır.")]
    [Display(Name = "Süre (dk)")]
    public int? DurationMinutes { get; set; }

    [Required(ErrorMessage = "{0} alanı zorunludur.")]
    [Range(typeof(decimal), "0", "100000", ParseLimitsInInvariantCulture = true, ErrorMessage = "{0} {1} ile {2} arasında olmalıdır.")]
    [Display(Name = "Ücret (₺)")]
    public decimal? Price { get; set; }

    [Required(ErrorMessage = "{0} seçiniz.")]
    [Display(Name = "Klinik")]
    public int? ClinicId { get; set; }

    [Display(Name = "Aktif")]
    public bool IsActive { get; set; } = true;

    /// <summary>Açılır listedeki klinikler. Formdan gelmez, controller doldurur.</summary>
    [BindNever]
    public IEnumerable<SelectListItem> Clinics { get; set; } = [];

    public static ServiceTypeFormModel FromEntity(ServiceType service) => new()
    {
        Name = service.Name,
        Description = service.Description,
        DurationMinutes = service.DurationMinutes,
        Price = service.Price,
        ClinicId = service.ClinicId,
        IsActive = service.IsActive
    };

    /// <summary>Yalnızca doğrulama başarılıysa çağrılır; zorunlu alanlar bu noktada doludur.</summary>
    public ServiceType ToEntity(int id = 0) => new()
    {
        Id = id,
        Name = Name,
        Description = Description,
        DurationMinutes = DurationMinutes!.Value,
        Price = Price!.Value,
        ClinicId = ClinicId!.Value,
        IsActive = IsActive
    };
}
