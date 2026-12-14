using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using VeterinaryPracticeManagementSystem.Data;
using VeterinaryPracticeManagementSystem.DTOs;
using VeterinaryPracticeManagementSystem.Models;
using VeterinaryPracticeManagementSystem.Services;

namespace VeterinaryPracticeManagementSystem.Api;

/// <summary>
/// Randevular. Giriş gerekir. Tüm kurallar (uygun saat, çakışma, durum geçişleri, erişim)
/// MVC sayfalarının da kullandığı IAppointmentService'tedir.
/// </summary>
[Route("api/appointments")]
[Authorize]
public class AppointmentsApiController : ApiControllerBase
{
    private readonly IAppointmentService _appointmentService;

    public AppointmentsApiController(IAppointmentService appointmentService)
    {
        _appointmentService = appointmentService;
    }

    /// <summary>
    /// Üye: kendi randevuları; hekim: kendi randevuları; Admin: tümü.
    /// GET /api/appointments?status=Pending&amp;from=2026-12-14&amp;to=2026-12-20
    /// </summary>
    [HttpGet]
    [ProducesResponseType<List<AppointmentDto>>(StatusCodes.Status200OK)]
    public async Task<ActionResult<List<AppointmentDto>>> GetAll(AppointmentStatus? status, DateOnly? from, DateOnly? to)
    {
        var actor = await GetActorAsync();
        List<Appointment> appointments;

        if (actor.IsAdmin)
        {
            appointments = await _appointmentService.GetAllAsync(new AppointmentFilter(status, From: from, To: to));
        }
        else if (actor.VeterinarianId is { } vetId)
        {
            appointments = await _appointmentService.GetForVeterinarianAsync(vetId, status, from, to);
        }
        else
        {
            // Üyenin randevuları az olduğu için filtreler bellekte, LINQ to Objects ile uygulanır.
            var fromTime = from?.ToDateTime(TimeOnly.MinValue);
            var toTime = to?.AddDays(1).ToDateTime(TimeOnly.MinValue);
            appointments = (await _appointmentService.GetForOwnerAsync(actor.UserId))
                .Where(a => status is null || a.Status == status)
                .Where(a => fromTime is null || a.StartTime >= fromTime)
                .Where(a => toTime is null || a.StartTime < toTime)
                .ToList();
        }

        return Ok(appointments.Select(a => a.ToDto()).ToList());
    }

    /// <summary>GET /api/appointments/5</summary>
    [HttpGet("{id:int}")]
    [ProducesResponseType<AppointmentDto>(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<AppointmentDto>> GetById(int id)
    {
        var appointment = await _appointmentService.GetByIdAsync(id, await GetActorAsync());
        return appointment is null
            ? Problem(detail: "Randevu bulunamadı.", statusCode: StatusCodes.Status404NotFound)
            : Ok(appointment.ToDto());
    }

    /// <summary>
    /// Randevu oluşturur ("Bekliyor"). Yalnızca Üye.
    /// 201 Created + Location başlığı; uygun değilse 400/409 ve nedeni; hayvan başkasınınsa 404.
    /// </summary>
    [HttpPost]
    [Authorize(Roles = RoleNames.Member)]
    [ProducesResponseType<AppointmentDto>(StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public async Task<ActionResult<AppointmentDto>> Create(CreateAppointmentDto dto)
    {
        var actor = await GetActorAsync();
        var request = new AppointmentRequest(dto.PetId!.Value, dto.VeterinarianId!.Value, dto.ServiceTypeId!.Value, dto.StartTime!.Value, dto.OwnerNote);

        var result = await _appointmentService.CreateAsync(request, actor.UserId);
        if (!result.Succeeded)
        {
            return ToProblem(result);
        }

        // Yanıtta hayvan, hekim ve hizmet adları da olsun diye kayıt ilişkileriyle yeniden okunur.
        var created = await _appointmentService.GetByIdAsync(result.Data!.Id, actor);
        return CreatedAtAction(nameof(GetById), new { id = created!.Id }, created.ToDto());
    }

    /// <summary>
    /// Durum değiştirir: Approved, Rejected (gerekçe zorunlu), Completed, Cancelled.
    /// Kimin hangi geçişi yapabileceği serviste denetlenir (hekim onaylar, sahip iptal eder ...).
    /// POST /api/appointments/5/status  { "status": "Approved" }
    /// </summary>
    [HttpPost("{id:int}/status")]
    [ProducesResponseType<AppointmentDto>(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<AppointmentDto>> ChangeStatus(int id, ChangeAppointmentStatusDto dto)
    {
        var actor = await GetActorAsync();
        var result = await _appointmentService.ChangeStatusAsync(id, dto.Status!.Value, actor, dto.Reason);
        if (!result.Succeeded)
        {
            return ToProblem(result);
        }

        var updated = await _appointmentService.GetByIdAsync(id, actor);
        return Ok(updated!.ToDto());
    }
}
