namespace VeterinaryPracticeManagementSystem.Services;

/// <summary>
/// Yapay zeka asistanının (MCP istemcisi) kullanıcı adına bağlanması için kişisel erişim anahtarları.
/// Anahtarın kendisi saklanmaz; yalnızca SHA-256 özeti Identity'nin AspNetUserTokens tablosunda tutulur.
/// </summary>
public interface IMcpTokenService
{
    /// <summary>Yeni anahtar üretir (varsa eskisini geçersiz kılar) ve anahtarı bir kez döndürür.</summary>
    Task<string> CreateAsync(string userId);

    Task RevokeAsync(string userId);

    /// <summary>Kullanıcının etkin anahtarı ne zaman oluşturuldu? Anahtar yoksa null.</summary>
    Task<DateTime?> GetCreatedAtAsync(string userId);

    /// <summary>Anahtarın sahibinin Id'si; geçersiz anahtarda null.</summary>
    Task<string?> FindUserIdAsync(string token);
}
