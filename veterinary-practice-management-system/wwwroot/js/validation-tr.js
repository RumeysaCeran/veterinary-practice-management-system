// jQuery Validation varsayılan olarak yalnızca noktalı ondalık sayıları kabul eder.
// Bu dosya virgülü de kabul ettirir. Kural sunucudaki FlexibleDecimalModelBinder ile aynıdır.
(function ($) {
    const decimalPattern = /^-?\d+([.,]\d{1,2})?$/;

    function toNumber(value) {
        return Number(value.trim().replace(",", "."));
    }

    $.validator.methods.number = function (value, element) {
        return this.optional(element) || decimalPattern.test(value.trim());
    };

    // Alan odaktan çıkınca doğrulama yapılmaz; hatalı alan yazarken düzelir.
    // Aksi halde hata mesajı tam "Kaydet"e tıklarken kaybolur, düğme yukarı kayar ve ilk tıklama boşa gider.
    $.validator.setDefaults({ onfocusout: false });

    // Sunucudan gelen data-val-* mesajı olmayan kurallar (ör. date alanındaki max) için Türkçe varsayılanlar.
    $.extend($.validator.messages, {
        required: "Bu alan zorunludur.",
        email: "Geçerli bir e-posta adresi giriniz.",
        number: "Geçerli bir sayı giriniz.",
        digits: "Yalnızca rakam giriniz.",
        date: "Geçerli bir tarih giriniz.",
        equalTo: "Değerler eşleşmiyor.",
        maxlength: $.validator.format("En fazla {0} karakter girebilirsiniz."),
        minlength: $.validator.format("En az {0} karakter giriniz."),
        max: "Girilen değer izin verilen üst sınırı aşıyor.",
        min: "Girilen değer izin verilen alt sınırın altında.",
        step: "Geçerli bir değer giriniz."
    });

    $.validator.methods.range = function (value, element, limits) {
        const number = toNumber(value);
        return this.optional(element) || (number >= limits[0] && number <= limits[1]);
    };
})(jQuery);
