using Microsoft.AspNetCore.Mvc;

namespace VeterinaryPracticeManagementSystem.Infrastructure;

/// <summary>MVC'nin form okuma ayarlarını Türkçe kullanıma uyarlar.</summary>
public static class TurkishMvcOptions
{
    public static void Configure(MvcOptions options)
    {
        // Listenin başına eklenir ki varsayılan decimal okuyucudan önce seçilsin.
        options.ModelBinderProviders.Insert(0, new FlexibleDecimalModelBinderProvider());

        var messages = options.ModelBindingMessageProvider;
        messages.SetValueMustNotBeNullAccessor(_ => "Bu alan zorunludur.");
        messages.SetMissingBindRequiredValueAccessor(field => $"{field} alanı zorunludur.");
        messages.SetMissingKeyOrValueAccessor(() => "Bu alan zorunludur.");
        messages.SetValueIsInvalidAccessor(value => $"'{value}' geçerli bir değer değil.");
        messages.SetAttemptedValueIsInvalidAccessor((value, field) => $"'{value}' değeri {field} alanı için geçerli değil.");
        messages.SetUnknownValueIsInvalidAccessor(field => $"{field} alanına girilen değer geçerli değil.");
        messages.SetValueMustBeANumberAccessor(field => $"{field} alanına geçerli bir sayı giriniz.");
        messages.SetNonPropertyAttemptedValueIsInvalidAccessor(value => $"'{value}' geçerli bir değer değil.");
        messages.SetNonPropertyUnknownValueIsInvalidAccessor(() => "Girilen değer geçerli değil.");
        messages.SetNonPropertyValueMustBeANumberAccessor(() => "Geçerli bir sayı giriniz.");
    }
}
