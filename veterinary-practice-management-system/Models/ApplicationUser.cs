using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Microsoft.AspNetCore.Identity;

namespace VeterinaryPracticeManagementSystem.Models;

/// <summary>
/// Sisteme giriş yapan her kullanıcı (Admin, Veteriner, Üye).
/// IdentityUser'dan gelen e-posta, şifre özeti, telefon gibi alanlara ad ve soyad eklenir.
/// </summary>
public class ApplicationUser : IdentityUser
{
    [Required(ErrorMessage = "{0} alanı zorunludur.")]
    [StringLength(50, ErrorMessage = "{0} en fazla {1} karakter olabilir.")]
    [Display(Name = "Ad")]
    public string FirstName { get; set; } = string.Empty;

    [Required(ErrorMessage = "{0} alanı zorunludur.")]
    [StringLength(50, ErrorMessage = "{0} en fazla {1} karakter olabilir.")]
    [Display(Name = "Soyad")]
    public string LastName { get; set; } = string.Empty;

    [Display(Name = "Kayıt Tarihi")]
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    [NotMapped]
    [Display(Name = "Ad Soyad")]
    public string FullName => $"{FirstName} {LastName}";

    /// <summary>Kullanıcı hayvan sahibiyse sahip olduğu evcil hayvanlar.</summary>
    public ICollection<Pet> Pets { get; set; } = new List<Pet>();
}
