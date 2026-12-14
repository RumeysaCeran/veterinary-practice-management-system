using Microsoft.AspNetCore.Mvc;
using VeterinaryPracticeManagementSystem.DTOs;
using VeterinaryPracticeManagementSystem.Services;

namespace VeterinaryPracticeManagementSystem.Api;

/// <summary>Hekimler ve uygun hekimler. Herkese açıktır (giriş gerekmez).</summary>
[Route("api/veterinarians")]
public class VeterinariansApiController : ApiControllerBase
{
    private readonly IVeterinarianService _veterinarianService;
    private readonly IAppointmentService _appointmentService;

    public VeterinariansApiController(IVeterinarianService veterinarianService, IAppointmentService appointmentService)
    {
        _veterinarianService = veterinarianService;
        _appointmentService = appointmentService;
    }

    /// <summary>
    /// Aktif hekimler; isteğe bağlı filtreler LINQ ile veritabanında uygulanır.
    /// GET /api/veterinarians?clinicId=1&amp;specialtyId=2&amp;serviceTypeId=3
    /// </summary>
    [HttpGet]
    [ProducesResponseType<List<VeterinarianDto>>(StatusCodes.Status200OK)]
    public async Task<ActionResult<List<VeterinarianDto>>> GetAll(int? clinicId, int? specialtyId, int? serviceTypeId)
    {
        var vets = await _veterinarianService.SearchAsync(clinicId, specialtyId, serviceTypeId);
        return Ok(vets.Select(v => v.ToDto()).ToList());
    }

    /// <summary>GET /api/veterinarians/1</summary>
    [HttpGet("{id:int}")]
    [ProducesResponseType<VeterinarianDto>(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<VeterinarianDto>> GetById(int id)
    {
        var vet = await _veterinarianService.GetByIdAsync(id);
        if (vet is null || !vet.IsActive)
        {
            return Problem(detail: "Hekim bulunamadı.", statusCode: StatusCodes.Status404NotFound);
        }

        return Ok(vet.ToDto());
    }

    /// <summary>
    /// Belirli bir tarihte, seçilen hizmet için uygun hekimler ve boş başlangıç saatleri.
    /// GET /api/veterinarians/available?serviceTypeId=1&amp;date=2026-12-15
    /// </summary>
    [HttpGet("available")]
    [ProducesResponseType<AvailableVeterinariansDto>(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<AvailableVeterinariansDto>> GetAvailable([FromQuery] int? serviceTypeId, [FromQuery] DateOnly? date)
    {
        if (serviceTypeId is null || date is null)
        {
            return Problem(detail: "serviceTypeId ve date (yyyy-MM-dd) parametreleri zorunludur.", statusCode: StatusCodes.Status400BadRequest);
        }

        var result = await _appointmentService.GetAvailableSlotsAsync(serviceTypeId.Value, date.Value);
        return result.Succeeded ? Ok(result.Data!.ToDto()) : ToProblem(result);
    }
}
