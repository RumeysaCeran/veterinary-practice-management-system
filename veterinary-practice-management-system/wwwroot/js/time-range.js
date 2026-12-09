// Başlangıç-bitiş saati çifti olan formlarda bitişin başlangıçtan sonra olmasını tarayıcıda denetler.
// Sunucudaki AvailabilityFormModel.Validate aynı kuralı uygular.
$(function () {
    $.validator.addMethod("endsAfterStart", function (value, element) {
        const start = $(element).closest("form").find("[data-range-start]").val();
        // "09:00" biçimindeki saatler metin olarak da doğru sıralanır.
        return this.optional(element) || !start || value > start;
    }, "Bitiş saati başlangıç saatinden sonra olmalıdır.");

    $("[data-range-end]").each(function () {
        $(this).rules("add", { endsAfterStart: true });
    });

    $("[data-range-start]").on("change", function () {
        const end = $(this).closest("form").find("[data-range-end]");
        if (end.val()) {
            end.valid();
        }
    });
});
