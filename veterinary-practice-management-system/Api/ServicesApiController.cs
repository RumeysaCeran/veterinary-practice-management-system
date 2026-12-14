using Microsoft.AspNetCore.Mvc;
using VeterinaryPracticeManagementSystem.DTOs;
using VeterinaryPracticeManagementSystem.Services;

namespace VeterinaryPracticeManagementSystem.Api;

/// <summary>Kliniklerin aktif hizmetleri (süre ve ücret). Herkese açıktır.</summary>
[Route("api/services")]
public class ServicesApiController : ApiControllerBase
{
    private readonly IServiceTypeService _serviceTypeService;

    public ServicesApiController(IServiceTypeService serviceTypeService)
    {
        _serviceTypeService = serviceTypeService;
    }

    /// <summary>GET /api/services?clinicId=1</summary>
    [HttpGet]
    [ProducesResponseType<List<ServiceTypeDto>>(StatusCodes.Status200OK)]
    public async Task<ActionResult<List<ServiceTypeDto>>> GetAll(int? clinicId)
    {
        var services = await _serviceTypeService.GetAllAsync(clinicId, activeOnly: true);
        return Ok(services.Where(s => s.Clinic?.IsActive == true).Select(s => s.ToDto()).ToList());
    }
}
