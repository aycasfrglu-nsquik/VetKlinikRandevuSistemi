using System.Security.Claims;
using System.Security.Cryptography;
using System.Text;
using System.Text.Encodings.Web;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using VetKlinik.Data;
using VetKlinik.Models;

namespace VetKlinik.Services;

public class McpBearerAuthHandler : AuthenticationHandler<AuthenticationSchemeOptions>
{
    public const string SchemeName = "McpBearer";
    public const string TokenProvider = "VetKlinikMcp";
    public const string TokenName = "BearerHash";

    private readonly ApplicationDbContext _context;
    private readonly UserManager<ApplicationUser> _userManager;

    public McpBearerAuthHandler(
        IOptionsMonitor<AuthenticationSchemeOptions> options,
        ILoggerFactory logger,
        UrlEncoder encoder,
        ApplicationDbContext context,
        UserManager<ApplicationUser> userManager)
        : base(options, logger, encoder)
    {
        _context = context;
        _userManager = userManager;
    }

    public static string HashToken(string rawToken)
    {
        var bytes = SHA256.HashData(Encoding.UTF8.GetBytes(rawToken.Trim()));
        return Convert.ToHexString(bytes);
    }

    protected override async Task<AuthenticateResult> HandleAuthenticateAsync()
    {
        if (!Request.Headers.TryGetValue("Authorization", out var headerValues))
            return AuthenticateResult.NoResult();

        var header = headerValues.ToString();
        if (!header.StartsWith("Bearer ", StringComparison.OrdinalIgnoreCase))
            return AuthenticateResult.NoResult();

        var rawToken = header["Bearer ".Length..].Trim();
        if (string.IsNullOrWhiteSpace(rawToken))
            return AuthenticateResult.Fail("Boş MCP erişim anahtarı.");

        var hash = HashToken(rawToken);
        var tokenKaydi = await _context.UserTokens
            .AsNoTracking()
            .FirstOrDefaultAsync(t =>
                t.LoginProvider == TokenProvider
                && t.Name == TokenName
                && t.Value == hash);

        if (tokenKaydi is null)
            return AuthenticateResult.Fail("Geçersiz MCP erişim anahtarı.");

        var user = await _userManager.FindByIdAsync(tokenKaydi.UserId);
        if (user is null)
            return AuthenticateResult.Fail("Anahtara bağlı kullanıcı bulunamadı.");

        var claims = new List<Claim>
        {
            new(ClaimTypes.NameIdentifier, user.Id),
            new(ClaimTypes.Name, user.UserName ?? user.Email ?? user.Id),
            new(ClaimTypes.Email, user.Email ?? string.Empty)
        };

        var roller = await _userManager.GetRolesAsync(user);
        foreach (var rol in roller)
            claims.Add(new Claim(ClaimTypes.Role, rol));

        var identity = new ClaimsIdentity(claims, SchemeName);
        var principal = new ClaimsPrincipal(identity);
        var ticket = new AuthenticationTicket(principal, SchemeName);

        return AuthenticateResult.Success(ticket);
    }

    protected override Task HandleChallengeAsync(AuthenticationProperties properties)
    {
        Response.StatusCode = StatusCodes.Status401Unauthorized;
        Response.Headers.WWWAuthenticate = "Bearer";
        return Task.CompletedTask;
    }
}