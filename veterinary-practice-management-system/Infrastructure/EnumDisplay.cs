using System.ComponentModel.DataAnnotations;
using System.Reflection;

namespace VeterinaryPracticeManagementSystem.Infrastructure;

/// <summary>Enum değerlerinin [Display(Name = "...")] ile verilen Türkçe adını döndürür.</summary>
public static class EnumDisplay
{
    public static string GetDisplayName(this Enum value)
    {
        var member = value.GetType().GetMember(value.ToString()).FirstOrDefault();
        return member?.GetCustomAttribute<DisplayAttribute>()?.GetName() ?? value.ToString();
    }
}
