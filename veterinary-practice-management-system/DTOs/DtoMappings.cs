using VeterinaryPracticeManagementSystem.Infrastructure;
using VeterinaryPracticeManagementSystem.Models;
using VeterinaryPracticeManagementSystem.Services;

namespace VeterinaryPracticeManagementSystem.DTOs;

/// <summary>Entity'den DTO'ya dönüşümler. API ve MCP aynı dönüşümleri kullanır.</summary>
public static class DtoMappings
{
    public static ServiceTypeDto ToDto(this ServiceType service) => new(
        service.Id,
        service.Name,
        service.Description,
        service.DurationMinutes,
        service.Price,
        service.ClinicId,
        service.Clinic?.Name ?? string.Empty);

    public static VeterinarianDto ToDto(this Veterinarian vet) => new(
        vet.Id,
        vet.FullName,
        vet.Title,
        vet.Clinic?.Name ?? string.Empty,
        vet.IsActive,
        vet.Specialties.OrderBy(s => s.Name).Select(s => s.Name).ToList(),
        vet.ServiceTypes.Where(s => s.IsActive).OrderBy(s => s.Name).Select(s => new ReferenceDto(s.Id, s.Name)).ToList(),
        vet.Availabilities
            .OrderBy(a => a.DayOfWeek.MondayFirstOrder())
            .ThenBy(a => a.StartTime)
            .Select(a => new AvailabilityRangeDto(a.DayOfWeek.ToTurkishName(), a.StartTime.ToString("HH:mm"), a.EndTime.ToString("HH:mm")))
            .ToList());

    public static AvailableVeterinariansDto ToDto(this AvailableSlotsResult result) => new(
        result.ServiceType.ToDto(),
        result.Date,
        result.Message,
        result.Veterinarians
            .Select(v => new AvailableVeterinarianDto(v.VeterinarianId, v.VeterinarianName, v.StartTimes.Select(t => t.ToString("HH:mm")).ToList()))
            .ToList());

    public static PetDto ToDto(this Pet pet) => new(
        pet.Id,
        pet.Name,
        pet.Species.GetDisplayName(),
        pet.Breed,
        pet.Gender.GetDisplayName(),
        pet.BirthDate,
        pet.Weight,
        pet.Owner?.FullName ?? string.Empty);

    public static VaccinationDto ToDto(this Vaccination vaccination) => new(
        vaccination.Id,
        vaccination.VaccineName,
        vaccination.AdministeredDate,
        vaccination.NextDueDate,
        vaccination.Veterinarian?.FullName,
        vaccination.Notes);

    public static VaccinationScheduleDto ToDto(this VaccinationSchedule schedule) => new(
        schedule.Pet.Id,
        schedule.Pet.Name,
        schedule.Overdue.Select(v => v.ToDto()).ToList(),
        schedule.Upcoming.Select(v => v.ToDto()).ToList(),
        schedule.History.Select(v => v.ToDto()).ToList());

    public static AppointmentDto ToDto(this Appointment appointment) => new(
        appointment.Id,
        new ReferenceDto(appointment.PetId, appointment.Pet?.Name ?? string.Empty),
        new ReferenceDto(appointment.VeterinarianId, appointment.Veterinarian?.FullName ?? string.Empty),
        new ReferenceDto(appointment.ServiceTypeId, appointment.ServiceType?.Name ?? string.Empty),
        appointment.StartTime,
        appointment.EndTime,
        appointment.DurationMinutes,
        appointment.Price,
        appointment.Status.ToString(),
        appointment.Status.GetDisplayName(),
        appointment.OwnerNote,
        appointment.RejectionReason,
        appointment.ExaminationNote is { } note
            ? new ExaminationNoteDto(note.Findings, note.Diagnosis, note.Treatment, note.Recommendations, note.MeasuredWeight)
            : null);
}
