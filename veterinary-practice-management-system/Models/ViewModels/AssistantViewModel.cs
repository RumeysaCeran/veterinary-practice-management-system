namespace VeterinaryPracticeManagementSystem.Models.ViewModels;

/// <summary>Yapay zeka asistanı sayfası: MCP adresi, anahtar durumu ve (yalnızca oluşturulduğu anda) yeni anahtar.</summary>
public class AssistantViewModel
{
    public required string McpUrl { get; init; }
    public DateTime? TokenCreatedAt { get; init; }
    public string? NewToken { get; init; }
}
