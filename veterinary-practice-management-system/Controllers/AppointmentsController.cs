using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using VeterinaryPracticeManagementSystem.Data;
using VeterinaryPracticeManagementSystem.Models;
using VeterinaryPracticeManagementSystem.Models.ViewModels;
using VeterinaryPracticeManagementSystem.Services;

namespace VeterinaryPracticeManagementSystem.Controllers;

/// <summary>
/// Üyenin randevuları: alma, listeleme, görüntüleme, değiştirme ve iptal.
/// Tüm kurallar IAppointmentService'tedir; controller yalnızca formu servise taşır.
/// </summary>
[Authorize(Roles = RoleNames.Member)]
public class AppointmentsController : Controller
{
    private readonly IAppointmentService _appointmentService;
    private readonly IPetService _petService;
    private readonly IServiceTypeService _serviceTypeService;
    private readonly UserManager<ApplicationUser> _userManager;
    private readonly TimeProvider _timeProvider;

    public AppointmentsController(
        IAppointmentService appointmentService,
        IPetService petService,
        IServiceTypeService serviceTypeService,
        UserManager<ApplicationUser> userManager,
        TimeProvider timeProvider)
    {
        _appointmentService = appointmentService;
        _petService = petService;
        _serviceTypeService = serviceTypeService;
        _userManager = userManager;
        _timeProvider = timeProvider;
    }

    private string CurrentUserId => _userManager.GetUserId(User)!;
    private AppointmentActor CurrentActor => AppointmentActor.Owner(CurrentUserId);
    private DateTime Now => _timeProvider.GetLocalNow().DateTime;

    public async Task<IActionResult> Index()
    {
        return View(await _appointmentService.GetForOwnerAsync(CurrentUserId));
    }

    public async Task<IActionResult> Details(int id)
    {
        var appointment = await _appointmentService.GetByIdAsync(id, CurrentActor);
        return appointment is null ? NotFound() : View(appointment);
    }

    /// <summary>
    /// Uygun Saatler sayfasındaki bir saate tıklanınca seçimler önceden dolu gelir:
    /// /Appointments/Create?serviceTypeId=1&amp;date=2026-12-14&amp;veterinarianId=1&amp;time=10:00
    /// </summary>
    [HttpGet]
    public async Task<IActionResult> Create(int? serviceTypeId, DateOnly? date, int? veterinarianId, TimeOnly? time, int? petId)
    {
        var model = new AppointmentFormModel
        {
            ServiceTypeId = serviceTypeId,
            Date = date,
            VeterinarianId = veterinarianId,
            Time = time,
            PetId = petId
        };

        await FillOptionsAsync(model);

        // Tek hayvanı olan üye için hayvan önceden seçilir.
        if (model.PetId is null && model.Pets.Count == 1)
        {
            model.PetId = model.Pets[0].Id;
        }

        ModelState.Clear();
        return View(model);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(AppointmentFormModel model)
    {
        if (ModelState.IsValid)
        {
            var result = await _appointmentService.CreateAsync(model.ToRequest(), CurrentUserId);
            if (result.Succeeded)
            {
                TempData["SuccessMessage"] = "Randevu talebiniz alındı. Hekim onayladığında durumu \"Onaylandı\" olacak.";
                return RedirectToAction(nameof(Details), new { id = result.Data!.Id });
            }

            // Çakışma veya müsaitlik hatası: servisin açıkladığı neden formun üstünde gösterilir.
            ModelState.AddModelError(string.Empty, result.ErrorMessage!);
        }

        await FillOptionsAsync(model);
        return View(model);
    }

    [HttpGet]
    public async Task<IActionResult> Edit(int id)
    {
        var appointment = await _appointmentService.GetByIdAsync(id, CurrentActor);
        if (appointment is null)
        {
            return NotFound();
        }

        if (!CanChange(appointment))
        {
            TempData["ErrorMessage"] = "Bu randevu artık değiştirilemez.";
            return RedirectToAction(nameof(Details), new { id });
        }

        var model = AppointmentFormModel.FromEntity(appointment);
        await FillOptionsAsync(model);
        return View(model);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(int id, AppointmentFormModel model)
    {
        var appointment = await _appointmentService.GetByIdAsync(id, CurrentActor);
        if (appointment is null)
        {
            return NotFound();
        }

        model.AppointmentId = id;
        if (ModelState.IsValid)
        {
            var result = await _appointmentService.UpdateAsync(id, model.ToRequest(), CurrentUserId);
            if (result.Succeeded)
            {
                TempData["SuccessMessage"] = "Randevu değiştirildi ve yeniden hekim onayına gönderildi.";
                return RedirectToAction(nameof(Details), new { id });
            }

            ModelState.AddModelError(string.Empty, result.ErrorMessage!);
        }

        await FillOptionsAsync(model);
        return View(model);
    }

    [HttpGet]
    public async Task<IActionResult> Cancel(int id)
    {
        var appointment = await _appointmentService.GetByIdAsync(id, CurrentActor);
        if (appointment is null)
        {
            return NotFound();
        }

        if (!CanChange(appointment))
        {
            TempData["ErrorMessage"] = "Bu randevu artık iptal edilemez.";
            return RedirectToAction(nameof(Details), new { id });
        }

        return View(appointment);
    }

    [HttpPost, ActionName("Cancel")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> CancelConfirmed(int id)
    {
        var result = await _appointmentService.ChangeStatusAsync(id, AppointmentStatus.Cancelled, CurrentActor);
        if (result.ErrorType == ServiceErrorType.NotFound)
        {
            return NotFound();
        }

        if (result.Succeeded)
        {
            TempData["SuccessMessage"] = "Randevu iptal edildi.";
        }
        else
        {
            TempData["ErrorMessage"] = result.ErrorMessage;
        }

        return RedirectToAction(nameof(Details), new { id });
    }

    /// <summary>
    /// Randevu formundaki hekim ve saat listelerini dolduran JSON.
    /// /Appointments/AvailableSlots?serviceTypeId=1&amp;date=2026-12-14
    /// </summary>
    [HttpGet]
    public async Task<IActionResult> AvailableSlots(int serviceTypeId, DateOnly date, int? appointmentId)
    {
        // Yalnızca üyenin kendi randevusu hariç tutulabilir.
        int? excluded = null;
        if (appointmentId.HasValue && await _appointmentService.GetByIdAsync(appointmentId.Value, CurrentActor) is not null)
        {
            excluded = appointmentId;
        }

        var result = await _appointmentService.GetAvailableSlotsAsync(serviceTypeId, date, excludedAppointmentId: excluded);
        if (!result.Succeeded)
        {
            return Json(new SlotOptionsResponse(result.ErrorMessage, []));
        }

        var veterinarians = result.Data!.Veterinarians
            .Select(v => new SlotOptionsVeterinarian(
                v.VeterinarianId,
                v.VeterinarianName,
                v.StartTimes.Select(t => t.ToString("HH:mm")).ToList()))
            .ToList();

        return Json(new SlotOptionsResponse(result.Data.Message, veterinarians));
    }

    /// <summary>Bekleyen veya onaylı, saati gelmemiş randevu değiştirilebilir ve iptal edilebilir.</summary>
    private bool CanChange(Appointment appointment) =>
        appointment.Status is AppointmentStatus.Pending or AppointmentStatus.Approved
        && appointment.StartTime > Now;

    private async Task FillOptionsAsync(AppointmentFormModel model)
    {
        var today = DateOnly.FromDateTime(Now);
        model.Pets = await _petService.GetByOwnerAsync(CurrentUserId);
        model.Services = (await _serviceTypeService.GetAllAsync(activeOnly: true))
            .Where(s => s.Clinic?.IsActive == true)
            .ToList();
        model.MinDate = today;
        model.MaxDate = today.AddDays(IAppointmentService.MaxDaysAhead);
    }
}
