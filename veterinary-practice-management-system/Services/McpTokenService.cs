using System.Globalization;
using System.Security.Cryptography;
using System.Text;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using VeterinaryPracticeManagementSystem.Data;
using VeterinaryPracticeManagementSystem.Models;

namespace VeterinaryPracticeManagementSystem.Services;

public class McpTokenService : IMcpTokenService
{
    // AspNetUserTokens tablosunda anahtarı tanıyan sabitler (LoginProvider + Name).
    private const string Provider = "MCP";
    private const string HashName = "AccessTokenHash";
    private const string CreatedAtName = "AccessTokenCreatedAt";
    private const string Prefix = "vk_";

    private readonly UserManager<ApplicationUser> _userManager;
    private readonly ApplicationDbContext _context;

    public McpTokenService(UserManager<ApplicationUser> userManager, ApplicationDbContext context)
    {
        _userManager = userManager;
        _context = context;
    }

    public async Task<string> CreateAsync(string userId)
    {
        var user = await _userManager.FindByIdAsync(userId)
            ?? throw new InvalidOperationException("Kullanıcı bulunamadı.");

        // 32 rastgele bayt: tahmin edilemez. Base64Url, adres ve başlıklarda sorun çıkarmayan karakterler kullanır.
        var token = Prefix + Base64UrlEncode(RandomNumberGenerator.GetBytes(32));

        // Aynı Name ile yazılan değer eskisinin yerine geçer; eski anahtar böylece geçersiz olur.
        await _userManager.SetAuthenticationTokenAsync(user, Provider, HashName, Hash(token));
        await _userManager.SetAuthenticationTokenAsync(user, Provider, CreatedAtName, DateTime.UtcNow.ToString("O", CultureInfo.InvariantCulture));

        return token;
    }

    public async Task RevokeAsync(string userId)
    {
        var user = await _userManager.FindByIdAsync(userId);
        if (user is null)
        {
            return;
        }

        await _userManager.RemoveAuthenticationTokenAsync(user, Provider, HashName);
        await _userManager.RemoveAuthenticationTokenAsync(user, Provider, CreatedAtName);
    }

    public async Task<DateTime?> GetCreatedAtAsync(string userId)
    {
        var value = await _context.UserTokens
            .Where(t => t.UserId == userId && t.LoginProvider == Provider && t.Name == CreatedAtName)
            .Select(t => t.Value)
            .FirstOrDefaultAsync();

        return DateTime.TryParse(value, CultureInfo.InvariantCulture, DateTimeStyles.RoundtripKind, out var createdAt)
            ? createdAt
            : null;
    }

    public async Task<string?> FindUserIdAsync(string token)
    {
        if (string.IsNullOrWhiteSpace(token) || !token.StartsWith(Prefix, StringComparison.Ordinal))
        {
            return null;
        }

        // Gelen anahtarın özeti hesaplanıp tablodaki özetle karşılaştırılır; anahtarın kendisi hiç saklanmaz.
        var hash = Hash(token.Trim());
        return await _context.UserTokens
            .Where(t => t.LoginProvider == Provider && t.Name == HashName && t.Value == hash)
            .Select(t => t.UserId)
            .FirstOrDefaultAsync();
    }

    private static string Hash(string token) =>
        Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(token)));

    private static string Base64UrlEncode(byte[] bytes) =>
        Convert.ToBase64String(bytes).TrimEnd('=').Replace('+', '-').Replace('/', '_');
}
