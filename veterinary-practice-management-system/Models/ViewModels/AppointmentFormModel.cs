using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc.ModelBinding;
using VeterinaryPracticeManagementSystem.Services;

namespace VeterinaryPracticeManagementSystem.Models.ViewModels;

/// <summary>Üyenin randevu alma ve randevu değiştirme formu.</summary>
public class AppointmentFormModel
{
    [Required(ErrorMessage = "{0} seçiniz.")]
    [Display(Name = "Evcil Hayvan")]
    public int? PetId { get; set; }

    [Required(ErrorMessage = "{0} seçiniz.")]
    [Display(Name = "Hizmet")]
    public int? ServiceTypeId { get; set; }

    [Required(ErrorMessage = "{0} seçiniz.")]
    [DataType(DataType.Date)]
    [Display(Name = "Tarih")]
    public DateOnly? Date { get; set; }

    [Required(ErrorMessage = "{0} seçiniz.")]
    [Display(Name = "Hekim")]
    public int? VeterinarianId { get; set; }

    [Required(ErrorMessage = "{0} seçiniz.")]
    [Display(Name = "Saat")]
    public TimeOnly? Time { get; set; }

    [StringLength(500, ErrorMessage = "{0} en fazla {1} karakter olabilir.")]
    [Display(Name = "Hekime notunuz")]
    public string? OwnerNote { get; set; }

    /// <summary>Formdaki seçenekler ve tarih sınırları. Formdan gelmez, controller doldurur.</summary>
    [BindNever]
    public List<Pet> Pets { get; set; } = [];

    [BindNever]
    public List<ServiceType> Services { get; set; } = [];

    [BindNever]
    public DateOnly MinDate { get; set; }

    [BindNever]
    public DateOnly MaxDate { get; set; }

    /// <summary>Değiştirilen randevunun Id'si; uygun saatlerde kendi saati boş görünsün diye.</summary>
    [BindNever]
    public int? AppointmentId { get; set; }

    public static AppointmentFormModel FromEntity(Appointment appointment) => new()
    {
        PetId = appointment.PetId,
        ServiceTypeId = appointment.ServiceTypeId,
        Date = DateOnly.FromDateTime(appointment.StartTime),
        VeterinarianId = appointment.VeterinarianId,
        Time = TimeOnly.FromDateTime(appointment.StartTime),
        OwnerNote = appointment.OwnerNote,
        AppointmentId = appointment.Id
    };

    /// <summary>Yalnızca doğrulama başarılıysa çağrılır; zorunlu alanlar bu noktada doludur.</summary>
    public AppointmentRequest ToRequest() => new(
        PetId!.Value,
        VeterinarianId!.Value,
        ServiceTypeId!.Value,
        Date!.Value.ToDateTime(Time!.Value),
        OwnerNote);
}

/// <summary>Randevu formunun saat listesini dolduran JSON yanıtı.</summary>
public record SlotOptionsResponse(string? Message, List<SlotOptionsVeterinarian> Veterinarians);

public record SlotOptionsVeterinarian(int Id, string Name, List<string> Times);
