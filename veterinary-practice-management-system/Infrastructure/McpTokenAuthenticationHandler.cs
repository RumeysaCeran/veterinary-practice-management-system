using System.Security.Claims;
using System.Text.Encodings.Web;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.Options;
using VeterinaryPracticeManagementSystem.Models;
using VeterinaryPracticeManagementSystem.Services;

namespace VeterinaryPracticeManagementSystem.Infrastructure;

/// <summary>
/// MCP ucu için kimlik doğrulama: "Authorization: Bearer vk_..." başlığındaki kişisel erişim anahtarını
/// doğrular ve isteği anahtarın sahibi adına (rolleriyle birlikte) çalıştırır.
/// </summary>
public class McpTokenAuthenticationHandler : AuthenticationHandler<AuthenticationSchemeOptions>
{
    public const string SchemeName = "McpToken";

    private readonly IMcpTokenService _tokenService;
    private readonly UserManager<ApplicationUser> _userManager;
    private readonly IUserClaimsPrincipalFactory<ApplicationUser> _claimsFactory;

    public McpTokenAuthenticationHandler(
        IOptionsMonitor<AuthenticationSchemeOptions> options,
        ILoggerFactory logger,
        UrlEncoder encoder,
        IMcpTokenService tokenService,
        UserManager<ApplicationUser> userManager,
        IUserClaimsPrincipalFactory<ApplicationUser> claimsFactory)
        : base(options, logger, encoder)
    {
        _tokenService = tokenService;
        _userManager = userManager;
        _claimsFactory = claimsFactory;
    }

    protected override async Task<AuthenticateResult> HandleAuthenticateAsync()
    {
        var header = Request.Headers.Authorization.ToString();
        if (!header.StartsWith("Bearer ", StringComparison.OrdinalIgnoreCase))
        {
            return AuthenticateResult.NoResult();
        }

        var userId = await _tokenService.FindUserIdAsync(header["Bearer ".Length..].Trim());
        var user = userId is null ? null : await _userManager.FindByIdAsync(userId);
        if (user is null)
        {
            return AuthenticateResult.Fail("Geçersiz erişim anahtarı.");
        }

        if (await _userManager.IsLockedOutAsync(user))
        {
            return AuthenticateResult.Fail("Hesap kilitli.");
        }

        // Site girişindeki kimlikle aynı bilgiler (kullanıcı Id'si, adı, rolleri) üretilir.
        var principal = await _claimsFactory.CreateAsync(user);
        var identity = new ClaimsIdentity(principal.Claims, SchemeName);
        return AuthenticateResult.Success(new AuthenticationTicket(new ClaimsPrincipal(identity), SchemeName));
    }

    protected override Task HandleChallengeAsync(AuthenticationProperties properties)
    {
        Response.StatusCode = StatusCodes.Status401Unauthorized;
        Response.Headers.WWWAuthenticate = "Bearer realm=\"mcp\"";
        return Task.CompletedTask;
    }
}
