using System.Globalization;

namespace VeterinaryPracticeManagementSystem.Infrastructure;

/// <summary>Türkçe metin karşılaştırma ve gün adı yardımcıları.</summary>
public static class TurkishText
{
    private static readonly CultureInfo Turkish = new("tr-TR");

    /// <summary>
    /// Büyük/küçük harf farkını Türkçe kurallarıyla yok sayar: "DİŞ" ile "diş" eşittir.
    /// </summary>
    public static bool EqualsIgnoreCase(string first, string second)
    {
        return string.Compare(first, second, Turkish, CompareOptions.IgnoreCase) == 0;
    }

    /// <summary>
    /// Metni gruplama ve karşılaştırma anahtarına çevirir: boşlukları kırpar ve Türkçe kurallarla
    /// büyük harfe çevirir ("iç" ve "İç" ikisi de "İÇ" olur).
    /// </summary>
    public static string ToComparisonKey(string text) => text.Trim().ToUpper(Turkish);

    public static string ToTurkishName(this DayOfWeek day) => Turkish.DateTimeFormat.GetDayName(day);

    /// <summary>Haftayı pazartesiden başlatan sıra numarası (Pazartesi = 0, Pazar = 6).</summary>
    public static int MondayFirstOrder(this DayOfWeek day) => ((int)day + 6) % 7;
}
