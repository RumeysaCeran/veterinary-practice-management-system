using System.Data;
using Microsoft.EntityFrameworkCore;
using Npgsql;
using VeterinaryPracticeManagementSystem.Data;
using VeterinaryPracticeManagementSystem.Infrastructure;
using VeterinaryPracticeManagementSystem.Models;

namespace VeterinaryPracticeManagementSystem.Services;

/// <summary>Randevu iş kurallarının tek yeri.</summary>
public class AppointmentService : IAppointmentService
{
    private const int Step = IAppointmentService.SlotStepMinutes;

    /// <summary>Saati dolduran durumlar. Reddedilen ve iptal edilen randevular saati boşaltır.</summary>
    private static readonly AppointmentStatus[] BlockingStatuses =
        [AppointmentStatus.Pending, AppointmentStatus.Approved, AppointmentStatus.Completed];

    private readonly ApplicationDbContext _context;
    private readonly TimeProvider _timeProvider;

    public AppointmentService(ApplicationDbContext context, TimeProvider timeProvider)
    {
        _context = context;
        _timeProvider = timeProvider;
    }

    /// <summary>Kliniğin yerel saati. Randevular saat dilimi olmadan, yerel saatle saklanır.</summary>
    private DateTime Now => DateTime.SpecifyKind(_timeProvider.GetLocalNow().DateTime, DateTimeKind.Unspecified);

    public async Task<ServiceResult<AvailableSlotsResult>> GetAvailableSlotsAsync(
        int serviceTypeId, DateOnly date, int? veterinarianId = null, int? excludedAppointmentId = null)
    {
        var today = DateOnly.FromDateTime(Now);
        if (date < today)
        {
            return ServiceResult<AvailableSlotsResult>.Fail("Geçmiş bir tarih için uygun saat aranamaz.");
        }

        if (date > today.AddDays(IAppointmentService.MaxDaysAhead))
        {
            return ServiceResult<AvailableSlotsResult>.Fail($"En fazla {IAppointmentService.MaxDaysAhead} gün sonrası için randevu alınabilir.");
        }

        var service = await _context.ServiceTypes
            .AsNoTracking()
            .Include(s => s.Clinic!.WorkingHours)
            .Include(s => s.Veterinarians)
            .ThenInclude(v => v.Availabilities)
            .AsSplitQuery()
            .FirstOrDefaultAsync(s => s.Id == serviceTypeId);

        if (service is null || !service.IsActive || !service.Clinic!.IsActive)
        {
            return ServiceResult<AvailableSlotsResult>.NotFound("Seçilen hizmet bulunamadı veya şu anda verilmiyor.");
        }

        var veterinarians = service.Veterinarians
            .Where(v => v.IsActive && (veterinarianId is null || v.Id == veterinarianId))
            .OrderBy(v => v.FirstName)
            .ToList();

        var clinicHours = service.Clinic.WorkingHours.FirstOrDefault(h => h.DayOfWeek == date.DayOfWeek);
        if (clinicHours is null || clinicHours.IsClosed)
        {
            return ServiceResult<AvailableSlotsResult>.Ok(new AvailableSlotsResult(
                service, date, [], $"Klinik {date.DayOfWeek.ToTurkishName()} günü kapalı."));
        }

        // O gün hekimleri meşgul eden randevular tek sorguda çekilir.
        var dayStart = date.ToDateTime(TimeOnly.MinValue);
        var dayEnd = dayStart.AddDays(1);
        var vetIds = veterinarians.Select(v => v.Id).ToList();
        var busy = await _context.Appointments
            .AsNoTracking()
            .Where(a => vetIds.Contains(a.VeterinarianId)
                        && a.Id != excludedAppointmentId
                        && BlockingStatuses.Contains(a.Status)
                        && a.StartTime < dayEnd
                        && a.EndTime > dayStart)
            .Select(a => new { a.VeterinarianId, a.StartTime, a.EndTime })
            .ToListAsync();

        var now = Now;
        var result = new List<VeterinarianSlots>();

        foreach (var vet in veterinarians)
        {
            var starts = new List<TimeOnly>();
            var ranges = vet.Availabilities.Where(a => a.DayOfWeek == date.DayOfWeek).OrderBy(a => a.StartTime);

            foreach (var range in ranges)
            {
                // Hekim müsaitliği ile klinik saatlerinin kesişimi; dakika cinsinden hesaplanır.
                var from = Math.Max(ToMinutes(range.StartTime), ToMinutes(clinicHours.OpenTime));
                var to = Math.Min(ToMinutes(range.EndTime), ToMinutes(clinicHours.CloseTime));
                var first = (from + Step - 1) / Step * Step; // 15 dakikalık ızgaraya yuvarla

                for (var minute = first; minute + service.DurationMinutes <= to; minute += Step)
                {
                    var start = dayStart.AddMinutes(minute);
                    var end = start.AddMinutes(service.DurationMinutes);

                    var isBusy = busy.Any(b => b.VeterinarianId == vet.Id && b.StartTime < end && start < b.EndTime);
                    if (start > now && !isBusy)
                    {
                        starts.Add(TimeOnly.FromDateTime(start));
                    }
                }
            }

            if (starts.Count > 0)
            {
                result.Add(new VeterinarianSlots(vet.Id, vet.FullName, starts));
            }
        }

        var message = result.Count == 0 ? "Bu tarihte uygun saat yok. Başka bir gün deneyin." : null;
        return ServiceResult<AvailableSlotsResult>.Ok(new AvailableSlotsResult(service, date, result, message));
    }

    public async Task<ServiceResult<Appointment>> CreateAsync(AppointmentRequest request, string ownerId)
    {
        var pet = await _context.Pets.AsNoTracking()
            .FirstOrDefaultAsync(p => p.Id == request.PetId && p.OwnerId == ownerId);

        if (pet is null)
        {
            return ServiceResult<Appointment>.NotFound("Evcil hayvan bulunamadı.");
        }

        var note = NormalizeNote(request.OwnerNote);
        if (note is { Length: > 500 })
        {
            return ServiceResult<Appointment>.Fail("Not en fazla 500 karakter olabilir.");
        }

        return await RunSerializableAsync(async () =>
        {
            var slot = await ValidateSlotAsync(request, pet, excludedAppointmentId: null);
            if (!slot.Succeeded)
            {
                return ServiceResult<Appointment>.Fail(slot.ErrorMessage!, slot.ErrorType);
            }

            var appointment = new Appointment
            {
                PetId = pet.Id,
                VeterinarianId = request.VeterinarianId,
                ServiceTypeId = request.ServiceTypeId,
                StartTime = slot.Data!.Start,
                EndTime = slot.Data.End,
                // Süre ve ücret randevu anındaki değerleriyle saklanır; hizmet sonradan değişse de korunur.
                DurationMinutes = slot.Data.Service.DurationMinutes,
                Price = slot.Data.Service.Price,
                Status = AppointmentStatus.Pending,
                OwnerNote = note,
                CreatedAt = DateTime.UtcNow
            };

            _context.Appointments.Add(appointment);
            await _context.SaveChangesAsync();
            return ServiceResult<Appointment>.Ok(appointment);
        });
    }

    public async Task<ServiceResult<Appointment>> UpdateAsync(int id, AppointmentRequest request, AppointmentActor actor)
    {
        var note = NormalizeNote(request.OwnerNote);
        if (note is { Length: > 500 })
        {
            return ServiceResult<Appointment>.Fail("Not en fazla 500 karakter olabilir.");
        }

        return await RunSerializableAsync(async () =>
        {
            var appointment = await _context.Appointments
                .Include(a => a.Pet)
                .FirstOrDefaultAsync(a => a.Id == id);

            if (appointment is null || !CanView(appointment, actor))
            {
                return ServiceResult<Appointment>.NotFound("Randevu bulunamadı.");
            }

            // Hekim randevuyu değiştirmez; onaylar ya da gerekçesiyle reddeder.
            var ownerId = appointment.Pet!.OwnerId;
            if (!actor.IsAdmin && actor.UserId != ownerId)
            {
                return ServiceResult<Appointment>.Forbidden("Bu işlemi yapma yetkiniz yok.");
            }

            if (appointment.Status is not (AppointmentStatus.Pending or AppointmentStatus.Approved))
            {
                return ServiceResult<Appointment>.Fail(
                    $"'{appointment.Status.GetDisplayName()}' durumundaki randevu değiştirilemez.");
            }

            if (appointment.StartTime <= Now)
            {
                return ServiceResult<Appointment>.Fail("Saati geçmiş randevu değiştirilemez.");
            }

            // Admin de randevuyu başka bir üyenin hayvanına aktaramaz: hayvan aynı sahibe ait olmalıdır.
            var pet = await _context.Pets.AsNoTracking()
                .FirstOrDefaultAsync(p => p.Id == request.PetId && p.OwnerId == ownerId);

            if (pet is null)
            {
                return ServiceResult<Appointment>.NotFound("Evcil hayvan bulunamadı.");
            }

            // Randevunun kendisi çakışma kontrolüne katılmaz; yoksa saatini korumak bile çakışma sayılırdı.
            var slot = await ValidateSlotAsync(request, pet, excludedAppointmentId: id);
            if (!slot.Succeeded)
            {
                return ServiceResult<Appointment>.Fail(slot.ErrorMessage!, slot.ErrorType);
            }

            appointment.PetId = pet.Id;
            appointment.VeterinarianId = request.VeterinarianId;
            appointment.ServiceTypeId = request.ServiceTypeId;
            appointment.StartTime = slot.Data!.Start;
            appointment.EndTime = slot.Data.End;
            appointment.DurationMinutes = slot.Data.Service.DurationMinutes;
            appointment.Price = slot.Data.Service.Price;
            appointment.OwnerNote = note;
            // Değişen randevuyu hekim yeniden onaylamalıdır.
            appointment.Status = AppointmentStatus.Pending;
            appointment.RejectionReason = null;
            appointment.StatusChangedAt = DateTime.UtcNow;

            await _context.SaveChangesAsync();
            return ServiceResult<Appointment>.Ok(appointment);
        });
    }

    public async Task<ServiceResult<Appointment>> ChangeStatusAsync(int id, AppointmentStatus newStatus, AppointmentActor actor, string? reason = null)
    {
        var appointment = await _context.Appointments
            .Include(a => a.Pet)
            .FirstOrDefaultAsync(a => a.Id == id);

        if (appointment is null || !CanView(appointment, actor))
        {
            return ServiceResult<Appointment>.NotFound("Randevu bulunamadı.");
        }

        if (!await IsActiveStaffAsync(actor))
        {
            return ServiceResult<Appointment>.Forbidden("Hekim hesabınız pasif olduğu için işlem yapamazsınız.");
        }

        var isOwner = appointment.Pet!.OwnerId == actor.UserId;
        var isStaff = actor.IsAdmin || actor.VeterinarianId == appointment.VeterinarianId;
        var current = appointment.Status;
        var now = Now;

        // Durum geçiş tablosu: hangi durumdan hangisine, kim tarafından geçilebilir.
        ServiceResult? error = newStatus switch
        {
            AppointmentStatus.Approved when current != AppointmentStatus.Pending => InvalidTransition(current, newStatus),
            AppointmentStatus.Approved when !isStaff => Forbidden(),
            AppointmentStatus.Approved when appointment.StartTime <= now => ServiceResult.Fail("Saati geçmiş randevu onaylanamaz."),

            AppointmentStatus.Rejected when current != AppointmentStatus.Pending => InvalidTransition(current, newStatus),
            AppointmentStatus.Rejected when !isStaff => Forbidden(),
            AppointmentStatus.Rejected when string.IsNullOrWhiteSpace(reason) => ServiceResult.Fail("Red gerekçesi yazılmalıdır."),
            AppointmentStatus.Rejected when reason!.Trim().Length > 500 => ServiceResult.Fail("Red gerekçesi en fazla 500 karakter olabilir."),

            AppointmentStatus.Completed when current != AppointmentStatus.Approved => InvalidTransition(current, newStatus),
            AppointmentStatus.Completed when !isStaff => Forbidden(),
            AppointmentStatus.Completed when appointment.StartTime > now => ServiceResult.Fail("Randevu saati gelmeden tamamlandı olarak işaretlenemez."),

            AppointmentStatus.Cancelled when current is not (AppointmentStatus.Pending or AppointmentStatus.Approved) => InvalidTransition(current, newStatus),
            // Hekim iptal etmez, gerekçesiyle reddeder. Sahip yalnızca saati gelmemiş randevuyu iptal edebilir.
            AppointmentStatus.Cancelled when !(actor.IsAdmin || isOwner) => Forbidden(),
            AppointmentStatus.Cancelled when !actor.IsAdmin && appointment.StartTime <= now => ServiceResult.Fail("Saati geçmiş randevu iptal edilemez."),

            AppointmentStatus.Pending => InvalidTransition(current, newStatus),
            _ => null
        };

        if (error is not null)
        {
            return ServiceResult<Appointment>.Fail(error.ErrorMessage!, error.ErrorType);
        }

        appointment.Status = newStatus;
        appointment.StatusChangedAt = DateTime.UtcNow;
        appointment.RejectionReason = newStatus == AppointmentStatus.Rejected ? reason!.Trim() : null;

        await _context.SaveChangesAsync();
        return ServiceResult<Appointment>.Ok(appointment);
    }

    public async Task<ServiceResult> DeleteAsync(int id, AppointmentActor actor)
    {
        if (!actor.IsAdmin)
        {
            return ServiceResult.Forbidden("Randevuyu yalnızca yönetici silebilir.");
        }

        var appointment = await _context.Appointments.FirstOrDefaultAsync(a => a.Id == id);
        if (appointment is null)
        {
            return ServiceResult.NotFound("Randevu bulunamadı.");
        }

        if (appointment.Status == AppointmentStatus.Completed)
        {
            return ServiceResult.Conflict("Tamamlanan randevu muayene kaydı olduğu için silinemez.");
        }

        _context.Appointments.Remove(appointment);
        await _context.SaveChangesAsync();
        return ServiceResult.Ok();
    }

    public async Task<List<Appointment>> GetAllAsync(AppointmentFilter filter)
    {
        var query = _context.Appointments
            .AsNoTracking()
            .Include(a => a.Pet!.Owner)
            .Include(a => a.Veterinarian)
            .Include(a => a.ServiceType)
            .AsQueryable();

        if (filter.Status.HasValue)
        {
            query = query.Where(a => a.Status == filter.Status.Value);
        }

        if (filter.VeterinarianId.HasValue)
        {
            query = query.Where(a => a.VeterinarianId == filter.VeterinarianId.Value);
        }

        if (filter.From.HasValue)
        {
            var start = filter.From.Value.ToDateTime(TimeOnly.MinValue);
            query = query.Where(a => a.StartTime >= start);
        }

        if (filter.To.HasValue)
        {
            var end = filter.To.Value.AddDays(1).ToDateTime(TimeOnly.MinValue);
            query = query.Where(a => a.StartTime < end);
        }

        if (!string.IsNullOrWhiteSpace(filter.Search))
        {
            // Hayvan adı, sahibin adı/soyadı veya e-postası içinde geçen metin (büyük/küçük harf duyarsız).
            var pattern = $"%{filter.Search.Trim()}%";
            query = query.Where(a =>
                EF.Functions.ILike(a.Pet!.Name, pattern)
                || EF.Functions.ILike(a.Pet.Owner!.FirstName + " " + a.Pet.Owner.LastName, pattern)
                || EF.Functions.ILike(a.Pet.Owner.Email!, pattern));
        }

        return await query.OrderByDescending(a => a.StartTime).ToListAsync();
    }

    public async Task<List<Appointment>> GetForOwnerAsync(string ownerId)
    {
        return await _context.Appointments
            .AsNoTracking()
            .Include(a => a.Pet)
            .Include(a => a.Veterinarian)
            .Include(a => a.ServiceType)
            .Where(a => a.Pet!.OwnerId == ownerId)
            .OrderByDescending(a => a.StartTime)
            .ToListAsync();
    }

    public async Task<List<Appointment>> GetForVeterinarianAsync(
        int veterinarianId, AppointmentStatus? status = null, DateOnly? from = null, DateOnly? to = null)
    {
        var query = _context.Appointments
            .AsNoTracking()
            .Include(a => a.Pet!.Owner)
            .Include(a => a.ServiceType)
            .Include(a => a.ExaminationNote)
            .Where(a => a.VeterinarianId == veterinarianId);

        if (status.HasValue)
        {
            query = query.Where(a => a.Status == status.Value);
        }

        if (from.HasValue)
        {
            var start = from.Value.ToDateTime(TimeOnly.MinValue);
            query = query.Where(a => a.StartTime >= start);
        }

        if (to.HasValue)
        {
            // "to" günü dahildir: ertesi günün başından önceki randevular.
            var end = to.Value.AddDays(1).ToDateTime(TimeOnly.MinValue);
            query = query.Where(a => a.StartTime < end);
        }

        return await query.OrderBy(a => a.StartTime).ToListAsync();
    }

    public async Task<ServiceResult<ExaminationNote>> SaveExaminationNoteAsync(int appointmentId, ExaminationNote note, AppointmentActor actor)
    {
        var appointment = await _context.Appointments
            .Include(a => a.Pet)
            .Include(a => a.ExaminationNote)
            .FirstOrDefaultAsync(a => a.Id == appointmentId);

        if (appointment is null || !CanView(appointment, actor))
        {
            return ServiceResult<ExaminationNote>.NotFound("Randevu bulunamadı.");
        }

        if (!(actor.IsAdmin || actor.VeterinarianId == appointment.VeterinarianId) || !await IsActiveStaffAsync(actor))
        {
            return ServiceResult<ExaminationNote>.Forbidden("Muayene notunu yalnızca randevunun hekimi girebilir.");
        }

        if (appointment.Status != AppointmentStatus.Completed)
        {
            return ServiceResult<ExaminationNote>.Fail("Muayene notu yalnızca tamamlanan randevular için girilebilir.");
        }

        var findings = note.Findings?.Trim();
        if (string.IsNullOrEmpty(findings))
        {
            return ServiceResult<ExaminationNote>.Fail("Muayene bulguları yazılmalıdır.");
        }

        if (note.MeasuredWeight is <= 0 or > 1000)
        {
            return ServiceResult<ExaminationNote>.Fail("Ölçülen kilo 0,01 ile 1000 kg arasında olmalıdır.");
        }

        // Randevu başına tek not: varsa güncellenir, yoksa eklenir.
        var entity = appointment.ExaminationNote;
        if (entity is null)
        {
            entity = new ExaminationNote { AppointmentId = appointment.Id, CreatedAt = DateTime.UtcNow };
            _context.ExaminationNotes.Add(entity);
        }
        else
        {
            entity.UpdatedAt = DateTime.UtcNow;
        }

        entity.Findings = findings;
        entity.Diagnosis = Clean(note.Diagnosis);
        entity.Treatment = Clean(note.Treatment);
        entity.Recommendations = Clean(note.Recommendations);
        entity.MeasuredWeight = note.MeasuredWeight;

        // Muayenede ölçülen kilo, hayvanın kayıtlı kilosunu da günceller.
        if (note.MeasuredWeight.HasValue)
        {
            appointment.Pet!.Weight = note.MeasuredWeight.Value;
        }

        await _context.SaveChangesAsync();
        return ServiceResult<ExaminationNote>.Ok(entity);
    }

    public async Task<Appointment?> GetByIdAsync(int id, AppointmentActor actor)
    {
        var appointment = await _context.Appointments
            .AsNoTracking()
            .Include(a => a.Pet!.Owner)
            .Include(a => a.Veterinarian)
            .Include(a => a.ServiceType!.Clinic)
            .Include(a => a.ExaminationNote)
            .FirstOrDefaultAsync(a => a.Id == id);

        return appointment is not null && CanView(appointment, actor) ? appointment : null;
    }

    /// <summary>
    /// Hekim olarak işlem yapılıyorsa hekim kaydı aktif olmalıdır. Sahip ve Admin için her zaman true.
    /// Kural serviste olduğu için API ve MCP de pasif hekimin işlem yapmasını engeller.
    /// </summary>
    private async Task<bool> IsActiveStaffAsync(AppointmentActor actor)
    {
        if (actor.IsAdmin || actor.VeterinarianId is null)
        {
            return true;
        }

        return await _context.Veterinarians.AnyAsync(v => v.Id == actor.VeterinarianId && v.IsActive);
    }

    private static string? Clean(string? text) => string.IsNullOrWhiteSpace(text) ? null : text.Trim();

    /// <summary>Sahip kendi hayvanının, hekim kendi randevusunu, admin hepsini görür.</summary>
    private static bool CanView(Appointment appointment, AppointmentActor actor) =>
        actor.IsAdmin
        || appointment.Pet!.OwnerId == actor.UserId
        || (actor.VeterinarianId is not null && actor.VeterinarianId == appointment.VeterinarianId);

    /// <summary>
    /// Bir saatin randevuya uygun olup olmadığını denetler. Kurallar sırasıyla:
    /// hizmet ve hekim geçerli mi, saat ızgarada mı, gelecekte mi, klinik açık mı,
    /// hekim müsait mi, hekimin ve hayvanın başka randevusuyla çakışıyor mu.
    /// Bitiş saati = başlangıç + hizmet süresi; çakışma bu aralığa göre hesaplanır.
    /// </summary>
    private async Task<ServiceResult<ValidSlot>> ValidateSlotAsync(AppointmentRequest request, Pet pet, int? excludedAppointmentId)
    {
        var service = await _context.ServiceTypes
            .AsNoTracking()
            .Include(s => s.Clinic!.WorkingHours)
            .FirstOrDefaultAsync(s => s.Id == request.ServiceTypeId);

        if (service is null || !service.IsActive || !service.Clinic!.IsActive)
        {
            return ServiceResult<ValidSlot>.NotFound("Seçilen hizmet bulunamadı veya şu anda verilmiyor.");
        }

        var vet = await _context.Veterinarians
            .AsNoTracking()
            .Include(v => v.Availabilities)
            .Include(v => v.ServiceTypes)
            .FirstOrDefaultAsync(v => v.Id == request.VeterinarianId);

        if (vet is null || !vet.IsActive)
        {
            return ServiceResult<ValidSlot>.NotFound("Seçilen hekim bulunamadı veya şu anda randevu kabul etmiyor.");
        }

        if (vet.ClinicId != service.ClinicId || vet.ServiceTypes.All(s => s.Id != service.Id))
        {
            return ServiceResult<ValidSlot>.Fail($"{vet.FullName} '{service.Name}' hizmetini vermiyor.");
        }

        var start = DateTime.SpecifyKind(request.StartTime, DateTimeKind.Unspecified);
        if (start.Second != 0 || start.Millisecond != 0 || start.Minute % Step != 0)
        {
            return ServiceResult<ValidSlot>.Fail($"Randevular {Step} dakikalık aralıklarla başlar (ör. 10:00, 10:15, 10:30).");
        }

        if (start <= Now)
        {
            return ServiceResult<ValidSlot>.Fail("Geçmiş bir saate randevu alınamaz.");
        }

        if (DateOnly.FromDateTime(start) > DateOnly.FromDateTime(Now).AddDays(IAppointmentService.MaxDaysAhead))
        {
            return ServiceResult<ValidSlot>.Fail($"En fazla {IAppointmentService.MaxDaysAhead} gün sonrası için randevu alınabilir.");
        }

        var end = start.AddMinutes(service.DurationMinutes);
        var day = start.DayOfWeek;
        var dayName = day.ToTurkishName();
        var startTime = TimeOnly.FromDateTime(start);
        var endTime = TimeOnly.FromDateTime(end);

        if (end.Date != start.Date)
        {
            return ServiceResult<ValidSlot>.Fail("Randevu gece yarısından sonraya taşamaz.");
        }

        var clinicHours = service.Clinic.WorkingHours.FirstOrDefault(h => h.DayOfWeek == day);
        if (clinicHours is null || clinicHours.IsClosed)
        {
            return ServiceResult<ValidSlot>.Fail($"Klinik {dayName} günü kapalı.");
        }

        if (startTime < clinicHours.OpenTime || endTime > clinicHours.CloseTime)
        {
            return ServiceResult<ValidSlot>.Fail(
                $"Randevu, kliniğin {dayName} çalışma saatleri ({clinicHours.OpenTime:HH\\:mm} - {clinicHours.CloseTime:HH\\:mm}) içinde olmalıdır. " +
                $"'{service.Name}' {service.DurationMinutes} dakika sürer.");
        }

        var ranges = vet.Availabilities.Where(a => a.DayOfWeek == day).OrderBy(a => a.StartTime).ToList();
        if (ranges.Count == 0)
        {
            return ServiceResult<ValidSlot>.Fail($"{vet.FullName} {dayName} günleri çalışmıyor.");
        }

        // Randevunun tamamı (başlangıçtan bitişe) hekimin tek bir müsaitlik aralığına sığmalıdır.
        if (!ranges.Any(r => startTime >= r.StartTime && endTime <= r.EndTime))
        {
            var rangeText = string.Join(", ", ranges.Select(r => $"{r.StartTime:HH\\:mm} - {r.EndTime:HH\\:mm}"));
            return ServiceResult<ValidSlot>.Fail(
                $"{vet.FullName} {startTime:HH\\:mm} - {endTime:HH\\:mm} arasında müsait değil " +
                $"('{service.Name}' {service.DurationMinutes} dakika sürer). {dayName} müsait olduğu saatler: {rangeText}.");
        }

        // Çakışma: mevcut.Başlangıç < yeni.Bitiş VE yeni.Başlangıç < mevcut.Bitiş
        var vetConflict = await _context.Appointments
            .AsNoTracking()
            .Where(a => a.VeterinarianId == vet.Id
                        && a.Id != excludedAppointmentId
                        && BlockingStatuses.Contains(a.Status)
                        && a.StartTime < end
                        && start < a.EndTime)
            .OrderBy(a => a.StartTime)
            .Select(a => new { a.StartTime, a.EndTime })
            .FirstOrDefaultAsync();

        if (vetConflict is not null)
        {
            // Başka üyenin bilgisi verilmez; yalnızca dolu saat aralığı söylenir.
            return ServiceResult<ValidSlot>.Conflict(
                $"{vet.FullName}, {vetConflict.StartTime:HH\\:mm} - {vetConflict.EndTime:HH\\:mm} arasında başka bir randevuya sahip. " +
                $"'{service.Name}' {service.DurationMinutes} dakika sürdüğü için {startTime:HH\\:mm} - {endTime:HH\\:mm} uygun değil.");
        }

        var petConflict = await _context.Appointments
            .AsNoTracking()
            .Where(a => a.PetId == pet.Id
                        && a.Id != excludedAppointmentId
                        && (a.Status == AppointmentStatus.Pending || a.Status == AppointmentStatus.Approved)
                        && a.StartTime < end
                        && start < a.EndTime)
            .Select(a => new { a.StartTime, a.EndTime })
            .FirstOrDefaultAsync();

        if (petConflict is not null)
        {
            return ServiceResult<ValidSlot>.Conflict(
                $"{pet.Name} için {petConflict.StartTime:HH\\:mm} - {petConflict.EndTime:HH\\:mm} arasında zaten bir randevu var.");
        }

        return ServiceResult<ValidSlot>.Ok(new ValidSlot(service, start, end));
    }

    /// <summary>
    /// İşlemi Serializable transaction içinde çalıştırır. İki kişi aynı anda aynı saate randevu
    /// almaya çalışırsa ikisi de "boş" görüp kaydedebilirdi; PostgreSQL bu durumda birini
    /// 40001 (serialization failure) hatasıyla durdurur ve kullanıcıya anlaşılır mesaj döneriz.
    /// </summary>
    private async Task<ServiceResult<Appointment>> RunSerializableAsync(Func<Task<ServiceResult<Appointment>>> action)
    {
        await using var transaction = await _context.Database.BeginTransactionAsync(IsolationLevel.Serializable);
        try
        {
            var result = await action();
            if (result.Succeeded)
            {
                await transaction.CommitAsync();
            }

            return result;
        }
        catch (Exception ex) when (IsSerializationFailure(ex))
        {
            _context.ChangeTracker.Clear();
            return ServiceResult<Appointment>.Conflict("Bu saat az önce başka bir randevu için ayrıldı. Lütfen başka bir saat seçin.");
        }
    }

    private static bool IsSerializationFailure(Exception ex)
    {
        for (Exception? current = ex; current is not null; current = current.InnerException)
        {
            if (current is PostgresException { SqlState: PostgresErrorCodes.SerializationFailure })
            {
                return true;
            }
        }

        return false;
    }

    private static ServiceResult InvalidTransition(AppointmentStatus from, AppointmentStatus to) => from == to
        ? ServiceResult.Fail($"Randevu zaten '{from.GetDisplayName()}' durumunda.")
        : ServiceResult.Fail($"'{from.GetDisplayName()}' durumundaki randevu '{to.GetDisplayName()}' yapılamaz.");

    private static ServiceResult Forbidden() => ServiceResult.Forbidden("Bu işlemi yapma yetkiniz yok.");

    private static int ToMinutes(TimeOnly time) => time.Hour * 60 + time.Minute;

    private static string? NormalizeNote(string? note) => string.IsNullOrWhiteSpace(note) ? null : note.Trim();

    private sealed record ValidSlot(ServiceType Service, DateTime Start, DateTime End);
}
