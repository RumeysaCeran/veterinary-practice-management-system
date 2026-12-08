using System.ComponentModel.DataAnnotations;

namespace VeterinaryPracticeManagementSystem.Models;

/// <summary>Tamamlanan bir randevu için hekimin girdiği muayene notu. Her randevunun en fazla bir notu olur.</summary>
public class ExaminationNote
{
    public int Id { get; set; }

    public int AppointmentId { get; set; }
    public Appointment? Appointment { get; set; }

    [Required(ErrorMessage = "{0} alanı zorunludur.")]
    [StringLength(2000, ErrorMessage = "{0} en fazla {1} karakter olabilir.")]
    [Display(Name = "Muayene Bulguları")]
    public string Findings { get; set; } = string.Empty;

    [StringLength(1000, ErrorMessage = "{0} en fazla {1} karakter olabilir.")]
    [Display(Name = "Teşhis")]
    public string? Diagnosis { get; set; }

    [StringLength(1000, ErrorMessage = "{0} en fazla {1} karakter olabilir.")]
    [Display(Name = "Uygulanan Tedavi")]
    public string? Treatment { get; set; }

    [StringLength(1000, ErrorMessage = "{0} en fazla {1} karakter olabilir.")]
    [Display(Name = "Öneriler")]
    public string? Recommendations { get; set; }

    /// <summary>Muayene sırasında ölçülen kilo (isteğe bağlı).</summary>
    [Range(typeof(decimal), "0.01", "1000", ParseLimitsInInvariantCulture = true, ErrorMessage = "{0} {1} ile {2} kg arasında olmalıdır.")]
    [Display(Name = "Ölçülen Kilo (kg)")]
    public decimal? MeasuredWeight { get; set; }

    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public DateTime? UpdatedAt { get; set; }
}
