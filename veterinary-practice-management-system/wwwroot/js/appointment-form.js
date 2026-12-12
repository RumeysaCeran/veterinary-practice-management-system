// Randevu formu: hizmet ve tarih seçilince uygun hekimleri ve saatleri sunucudan (JSON) çeker.
// Saat listesi IAppointmentService.GetAvailableSlotsAsync ile hesaplanır; kayıt anında
// aynı kurallar sunucuda yeniden denetlenir, bu liste yalnızca kullanıcıya yardımcıdır.
$(function () {
    const form = $("[data-slot-form]");
    if (!form.length) {
        return;
    }

    const service = form.find("[data-slot-service]");
    const date = form.find("[data-slot-date]");
    const vet = form.find("[data-slot-vet]");
    const time = form.find("[data-slot-time]");
    const message = form.find("[data-slot-message]");
    let veterinarians = [];

    function fillSelect(select, placeholder, items) {
        select.empty().append($("<option>", { value: "", text: placeholder }));
        items.forEach(item => select.append($("<option>", { value: item.value, text: item.text })));
    }

    function refreshTimes() {
        const selectedVet = veterinarians.find(v => String(v.id) === vet.val());
        const times = selectedVet ? selectedVet.times : [];
        fillSelect(time, selectedVet ? "Saat seçin" : "Önce hekim seçin", times.map(t => ({ value: t, text: t })));

        const wanted = time.data("selected");
        if (wanted && times.includes(wanted)) {
            time.val(wanted);
        }
        time.data("selected", "");
    }

    function loadSlots() {
        veterinarians = [];
        message.text("");
        if (!service.val() || !date.val()) {
            fillSelect(vet, "Önce hizmet ve tarih seçin", []);
            refreshTimes();
            return;
        }

        message.text("Uygun saatler yükleniyor...");
        $.getJSON(form.data("slots-url"), {
            serviceTypeId: service.val(),
            date: date.val(),
            appointmentId: form.data("appointment-id") || undefined
        }).done(function (data) {
            veterinarians = data.veterinarians;
            message.text(data.message || "");
            fillSelect(vet, veterinarians.length ? "Hekim seçin" : "Uygun hekim yok",
                veterinarians.map(v => ({ value: v.id, text: `${v.name} (${v.times.length} boş saat)` })));

            const wanted = String(vet.data("selected") || "");
            if (veterinarians.some(v => String(v.id) === wanted)) {
                vet.val(wanted);
            } else if (veterinarians.length === 1) {
                vet.val(String(veterinarians[0].id));
            }
            vet.data("selected", "");
            refreshTimes();
        }).fail(function () {
            message.text("Uygun saatler alınamadı. Sayfayı yenileyip tekrar deneyin.");
        });
    }

    service.on("change", loadSlots);
    date.on("change", loadSlots);
    vet.on("change", refreshTimes);
    loadSlots();
});
