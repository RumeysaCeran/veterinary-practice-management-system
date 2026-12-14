using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using VeterinaryPracticeManagementSystem.Data;
using VeterinaryPracticeManagementSystem.DTOs;
using VeterinaryPracticeManagementSystem.Models;
using VeterinaryPracticeManagementSystem.Services;

namespace VeterinaryPracticeManagementSystem.Api;

/// <summary>
/// Evcil hayvanlar ve aşı karneleri. Giriş gerekir.
/// Üye yalnızca kendi hayvanlarını, hekim yalnızca hastalarını, Admin hepsini görür.
/// </summary>
[Route("api/pets")]
[Authorize]
public class PetsApiController : ApiControllerBase
{
    private readonly IPetService _petService;
    private readonly IVaccinationService _vaccinationService;
    private readonly UserManager<ApplicationUser> _userManager;
    private readonly TimeProvider _timeProvider;

    public PetsApiController(IPetService petService, IVaccinationService vaccinationService,
        UserManager<ApplicationUser> userManager, TimeProvider timeProvider)
    {
        _petService = petService;
        _vaccinationService = vaccinationService;
        _userManager = userManager;
        _timeProvider = timeProvider;
    }

    /// <summary>GET /api/pets — Üye: kendi hayvanları; Admin: tümü (?search= ile arama).</summary>
    [HttpGet]
    [Authorize(Roles = $"{RoleNames.Member},{RoleNames.Admin}")]
    [ProducesResponseType<List<PetDto>>(StatusCodes.Status200OK)]
    public async Task<ActionResult<List<PetDto>>> GetAll(string? search)
    {
        var pets = User.IsInRole(RoleNames.Admin)
            ? await _petService.GetAllAsync(search)
            : await _petService.GetByOwnerAsync(_userManager.GetUserId(User)!);

        return Ok(pets.Select(p => p.ToDto()).ToList());
    }

    /// <summary>
    /// Bir evcil hayvanın aşı geçmişi, yaklaşan ve geciken aşıları.
    /// GET /api/pets/1/vaccinations
    /// </summary>
    [HttpGet("{id:int}/vaccinations")]
    [ProducesResponseType<VaccinationScheduleDto>(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<VaccinationScheduleDto>> GetVaccinations(int id)
    {
        var actor = await GetActorAsync();
        VaccinationSchedule? schedule;

        if (actor.IsAdmin)
        {
            var pet = await _petService.GetByIdAsync(id);
            schedule = pet is null ? null : VaccinationSchedule.Build(pet, DateOnly.FromDateTime(_timeProvider.GetLocalNow().DateTime));
        }
        else if (actor.VeterinarianId is { } vetId)
        {
            schedule = await _vaccinationService.GetScheduleForVeterinarianAsync(id, vetId);
        }
        else
        {
            schedule = await _vaccinationService.GetScheduleForPetAsync(id, actor.UserId);
        }

        // Başka üyenin hayvanı "yok" sayılır: 403 yerine 404 (kaydın varlığı da sızmaz).
        return schedule is null
            ? Problem(detail: "Evcil hayvan bulunamadı.", statusCode: StatusCodes.Status404NotFound)
            : Ok(schedule.ToDto());
    }
}
