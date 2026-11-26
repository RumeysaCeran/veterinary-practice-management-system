using System.ComponentModel.DataAnnotations;

namespace VeterinaryPracticeManagementSystem.Models;

/// <summary>Hekim uzmanlık alanı (küçük hayvan, egzotik hayvan, cerrahi, dermatoloji vb.).</summary>
public class Specialty
{
    public int Id { get; set; }

    [Required(ErrorMessage = "{0} alanı zorunludur.")]
    [StringLength(100, ErrorMessage = "{0} en fazla {1} karakter olabilir.")]
    [Display(Name = "Uzmanlık Alanı")]
    public string Name { get; set; } = string.Empty;

    [StringLength(500, ErrorMessage = "{0} en fazla {1} karakter olabilir.")]
    [Display(Name = "Açıklama")]
    public string? Description { get; set; }

    /// <summary>Bu uzmanlığa sahip hekimler (çoka çok).</summary>
    public ICollection<Veterinarian> Veterinarians { get; set; } = new List<Veterinarian>();
}
