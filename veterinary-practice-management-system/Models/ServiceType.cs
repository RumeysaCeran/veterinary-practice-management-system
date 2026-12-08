using System.ComponentModel.DataAnnotations;

namespace VeterinaryPracticeManagementSystem.Models;

/// <summary>
/// Kliniğin sunduğu hizmet (muayene, aşı, kısırlaştırma, diş temizliği, tıraş ve bakım vb.).
/// Süre, randevu çakışma hesabında; ücret, randevu ve ciro raporunda kullanılır.
/// </summary>
public class ServiceType
{
    public int Id { get; set; }

    [Required(ErrorMessage = "{0} alanı zorunludur.")]
    [StringLength(100, ErrorMessage = "{0} en fazla {1} karakter olabilir.")]
    [Display(Name = "Hizmet Adı")]
    public string Name { get; set; } = string.Empty;

    [StringLength(500, ErrorMessage = "{0} en fazla {1} karakter olabilir.")]
    [Display(Name = "Açıklama")]
    public string? Description { get; set; }

    [Range(5, 480, ErrorMessage = "{0} {1} ile {2} dakika arasında olmalıdır.")]
    [Display(Name = "Süre (dk)")]
    public int DurationMinutes { get; set; }

    [Range(typeof(decimal), "0", "100000", ParseLimitsInInvariantCulture = true, ErrorMessage = "{0} {1} ile {2} arasında olmalıdır.")]
    [DataType(DataType.Currency)]
    [Display(Name = "Ücret (₺)")]
    public decimal Price { get; set; }

    [Display(Name = "Klinik")]
    public int ClinicId { get; set; }
    public Clinic? Clinic { get; set; }

    [Display(Name = "Aktif")]
    public bool IsActive { get; set; } = true;

    /// <summary>Bu hizmeti verebilen hekimler (çoka çok).</summary>
    public ICollection<Veterinarian> Veterinarians { get; set; } = new List<Veterinarian>();

    public ICollection<Appointment> Appointments { get; set; } = new List<Appointment>();
}
