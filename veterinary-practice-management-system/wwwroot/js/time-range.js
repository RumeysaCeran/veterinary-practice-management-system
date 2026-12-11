// Başlangıç-bitiş çifti olan formlarda (saat veya tarih) bitişin başlangıçtan sonra olmasını tarayıcıda denetler.
// Sunucudaki form modellerinin Validate metotları aynı kuralı uygular.
// Mesaj, bitiş alanındaki data-range-message ile değiştirilebilir.
$(function () {
    $.validator.addMethod("endsAfterStart", function (value, element) {
        const start = $(element).closest("form").find("[data-range-start]").val();
        // "09:00" saatleri ve "2026-12-10" tarihleri metin olarak da doğru sıralanır.
        return this.optional(element) || !start || value > start;
    }, "Bitiş saati başlangıç saatinden sonra olmalıdır.");

    $("[data-range-end]").each(function () {
        const message = $(this).data("range-message");
        $(this).rules("add", message
            ? { endsAfterStart: true, messages: { endsAfterStart: message } }
            : { endsAfterStart: true });
    });

    $("[data-range-start]").on("change", function () {
        const end = $(this).closest("form").find("[data-range-end]");
        if (end.val()) {
            end.valid();
        }
    });
});
