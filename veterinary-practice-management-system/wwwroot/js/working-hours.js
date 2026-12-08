// Çalışma saatleri formu: kapalı günlerin saat alanlarını kilitler ve
// açık günlerde kapanışın açılıştan sonra olduğunu tarayıcıda denetler.
$(function () {
    $.validator.addMethod("closesAfterOpening", function (value, element) {
        const opening = $(element).closest("[data-day-row]").find("[data-open]").val();
        // "09:00" biçimindeki saatler metin olarak da doğru sıralanır.
        return this.optional(element) || !opening || value > opening;
    }, "Kapanış, açılıştan sonra olmalıdır.");

    $("#workingHoursForm").validate();

    $("[data-day-row]").each(function () {
        const closed = $(this).find("[data-closed]");
        const opening = $(this).find("[data-open]");
        const closing = $(this).find("[data-close]");
        const isOpen = () => !closed.prop("checked");

        opening.rules("add", {
            required: { depends: isOpen },
            messages: { required: "Açılış saatini giriniz." }
        });
        closing.rules("add", {
            required: { depends: isOpen },
            closesAfterOpening: { depends: isOpen },
            messages: { required: "Kapanış saatini giriniz." }
        });

        function refresh() {
            opening.add(closing).prop("readonly", !isOpen());
        }

        closed.on("change", function () {
            refresh();
            opening.valid();
            closing.valid();
        });
        refresh();
    });
});
