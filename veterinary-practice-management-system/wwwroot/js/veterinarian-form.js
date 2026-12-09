// Hekim formu: yalnızca seçilen kliniğin hizmetlerini gösterir.
// Başka kliniğe ait hizmetlerin işareti kaldırılır; sunucu da aynı kuralı denetler.
$(function () {
    const clinicSelect = $("[data-clinic-select]");
    const hint = $("[data-service-hint]");

    function refresh() {
        const clinicId = clinicSelect.val();
        let visibleCount = 0;

        $("[data-service-clinic]").each(function () {
            const belongs = String($(this).data("service-clinic")) === clinicId;
            $(this).toggle(belongs);
            if (belongs) {
                visibleCount++;
            } else {
                $(this).find("input").prop("checked", false);
            }
        });

        hint.text(!clinicId
            ? "Hizmetleri görmek için önce klinik seçin."
            : "Bu klinikte tanımlı hizmet yok.");
        hint.toggle(visibleCount === 0);
    }

    clinicSelect.on("change", refresh);
    refresh();
});
