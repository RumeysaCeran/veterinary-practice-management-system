using Microsoft.AspNetCore.Mvc;

namespace VeterinaryPracticeManagementSystem.Infrastructure;

/// <summary>
/// API'de model doğrulaması başarısız olduğunda dönen 400 yanıtını Türkçeleştirir.
/// System.Text.Json'un teknik İngilizce hata metinleri ("The JSON value could not be converted ...")
/// yerine hangi alanın hatalı olduğu sade bir dille söylenir.
/// </summary>
public static class ApiValidationResponse
{
    public static IActionResult Create(ActionContext context)
    {
        var errors = new Dictionary<string, string[]>();
        var hasJsonError = context.ModelState.Keys.Any(k => k.StartsWith("$"));

        foreach (var (key, entry) in context.ModelState)
        {
            if (entry.Errors.Count == 0)
            {
                continue;
            }

            if (key.StartsWith("$"))
            {
                if (key.Length <= 2)
                {
                    // "$": gövdenin tamamı okunamadı.
                    errors["body"] = ["İstek gövdesi geçerli bir JSON değil."];
                    continue;
                }

                // "$.petId" -> "petId"
                var field = key[2..];
                errors[field] = [$"'{field}' alanının değeri geçersiz veya türü yanlış."];
            }
            else if (hasJsonError && entry.Errors.All(e => e.ErrorMessage.EndsWith("field is required.")))
            {
                // JSON okunamadığında MVC parametrenin kendisini de "zorunlu" diye işaretler; bu tekrar gösterilmez.
                continue;
            }
            else
            {
                errors[key] = entry.Errors.Select(e => e.ErrorMessage).ToArray();
            }
        }

        var problem = new ValidationProblemDetails(errors)
        {
            Title = "Gönderilen veriler geçersiz.",
            Status = StatusCodes.Status400BadRequest
        };

        return new BadRequestObjectResult(problem);
    }
}
