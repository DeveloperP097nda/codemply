using System.Security.Claims;
using System.Text.Encodings.Web;
using Microsoft.AspNetCore.Authentication;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.JsonWebTokens;

namespace Codemply.Api.Services.Companion;

public class CompanionAuthenticationOptions : AuthenticationSchemeOptions;

public class CompanionAuthenticationHandler(
    IOptionsMonitor<CompanionAuthenticationOptions> options,
    ILoggerFactory loggerFactory,
    UrlEncoder encoder,
    ICompanionService companion)
    : AuthenticationHandler<CompanionAuthenticationOptions>(options, loggerFactory, encoder)
{
    public const string SchemeName = "Companion";

    public const string HeaderName = "X-Companion-Token";

    public const string DeviceIdClaim = "companion_device";

    protected override async Task<AuthenticateResult> HandleAuthenticateAsync()
    {
        if (!Request.Headers.TryGetValue(HeaderName, out var header))
        {
            return AuthenticateResult.NoResult();
        }

        var token = header.ToString();

        if (string.IsNullOrWhiteSpace(token))
        {
            return AuthenticateResult.NoResult();
        }

        var device = await companion.AuthenticateAsync(token, Context.RequestAborted);

        if (device is null)
        {
            return AuthenticateResult.Fail("Unknown companion token.");
        }

        var identity = new ClaimsIdentity(
            [
                new Claim(JwtRegisteredClaimNames.Sub, device.UserId.ToString()),
                new Claim(DeviceIdClaim, device.Id.ToString()),
            ],
            SchemeName);

        return AuthenticateResult.Success(
            new AuthenticationTicket(new ClaimsPrincipal(identity), SchemeName));
    }
}
