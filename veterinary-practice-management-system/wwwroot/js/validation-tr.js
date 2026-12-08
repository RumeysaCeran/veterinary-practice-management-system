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

    $.validator.methods.range = function (value, element, limits) {
        const number = toNumber(value);
        return this.optional(element) || (number >= limits[0] && number <= limits[1]);
    };
})(jQuery);
