using System.Globalization;
using System.Text.RegularExpressions;
using Microsoft.AspNetCore.Mvc.ModelBinding;

namespace VeterinaryPracticeManagementSystem.Infrastructure;

/// <summary>
/// Formlardan gelen ondalıklı sayıları (kilo, ücret) okur.
/// Ondalık ayırıcı olarak hem virgülü hem noktayı kabul eder: "4,20" ve "4.20" aynı değerdir.
/// Binlik ayırıcı kabul edilmez; böylece "4.20" yanlışlıkla 420 olarak okunmaz.
/// </summary>
public partial class FlexibleDecimalModelBinder : IModelBinder
{
    [GeneratedRegex(@"^-?[0-9]+([.,][0-9]{1,2})?$")]
    private static partial Regex DecimalPattern();

    public Task BindModelAsync(ModelBindingContext bindingContext)
    {
        var valueResult = bindingContext.ValueProvider.GetValue(bindingContext.ModelName);
        if (valueResult == ValueProviderResult.None)
        {
            return Task.CompletedTask;
        }

        bindingContext.ModelState.SetModelValue(bindingContext.ModelName, valueResult);

        var messages = bindingContext.ModelMetadata.ModelBindingMessageProvider;
        var text = valueResult.FirstValue?.Trim();

        if (string.IsNullOrEmpty(text))
        {
            if (bindingContext.ModelMetadata.IsReferenceOrNullableType)
            {
                bindingContext.Result = ModelBindingResult.Success(null);
            }
            else
            {
                bindingContext.ModelState.TryAddModelError(
                    bindingContext.ModelName,
                    messages.ValueMustNotBeNullAccessor(text ?? string.Empty));
            }

            return Task.CompletedTask;
        }

        if (DecimalPattern().IsMatch(text) &&
            decimal.TryParse(text.Replace(',', '.'), NumberStyles.Number, CultureInfo.InvariantCulture, out var value))
        {
            bindingContext.Result = ModelBindingResult.Success(value);
        }
        else
        {
            bindingContext.ModelState.TryAddModelError(
                bindingContext.ModelName,
                messages.ValueMustBeANumberAccessor(bindingContext.ModelMetadata.GetDisplayName()));
        }

        return Task.CompletedTask;
    }
}

/// <summary>decimal ve decimal? alanlar için <see cref="FlexibleDecimalModelBinder"/> seçer.</summary>
public class FlexibleDecimalModelBinderProvider : IModelBinderProvider
{
    public IModelBinder? GetBinder(ModelBinderProviderContext context)
    {
        return context.Metadata.UnderlyingOrModelType == typeof(decimal)
            ? new FlexibleDecimalModelBinder()
            : null;
    }
}
