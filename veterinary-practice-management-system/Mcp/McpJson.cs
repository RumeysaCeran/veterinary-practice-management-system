using System.Text.Encodings.Web;
using System.Text.Json;
using System.Text.Json.Serialization;
using ModelContextProtocol;

namespace VeterinaryPracticeManagementSystem.Mcp;

/// <summary>MCP araçlarının sonuçlarını JSON'a çevirirken kullanılan ayarlar.</summary>
public static class McpJson
{
    public static JsonSerializerOptions Options { get; } = Create();

    private static JsonSerializerOptions Create()
    {
        // SDK'nın varsayılan ayarları temel alınır (camelCase vb.).
        var options = new JsonSerializerOptions(McpJsonUtilities.DefaultOptions)
        {
            // Türkçe karakterler "ş" gibi kaçış dizisine çevrilmeden okunabilir kalsın.
            Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping
        };

        // Durum gibi enum alanlar REST API'deki gibi sayı yerine ad olarak yazılsın.
        options.Converters.Add(new JsonStringEnumConverter());
        return options;
    }
}
