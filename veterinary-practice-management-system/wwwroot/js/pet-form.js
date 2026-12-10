// Evcil hayvan formu: fotoğrafın boyutunu yüklemeden önce tarayıcıda denetler.
// Sunucudaki PetPhotoStorage aynı sınırı ve dosya türünü tekrar denetler.
$(function () {
    $.validator.addMethod("maxFileSize", function (value, element, maxBytes) {
        return this.optional(element) || !element.files.length || element.files[0].size <= maxBytes;
    }, "Fotoğraf en fazla 2 MB olabilir.");

    $("[data-max-bytes]").each(function () {
        $(this).rules("add", { maxFileSize: Number($(this).data("max-bytes")) });
    });
});
