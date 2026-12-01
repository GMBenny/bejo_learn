using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using FunctionHttpRequestData = Microsoft.Azure.Functions.Worker.Http.HttpRequestData;
using Microsoft.Extensions.Configuration;
using Microsoft.IdentityModel.Protocols;
using Microsoft.IdentityModel.Protocols.OpenIdConnect;
using Microsoft.IdentityModel.Tokens;

namespace CourseService.Security;

public sealed class EntraTokenValidator : ITokenValidator
{
    private readonly string _audience;
    private readonly ConfigurationManager<OpenIdConnectConfiguration> _configurationManager;

    public EntraTokenValidator(IConfiguration configuration)
    {
        var authority = configuration["EntraAuthority"];
        _audience = configuration["EntraAudience"]
            ?? throw new InvalidOperationException("EntraAudience is not configured.");

        if (string.IsNullOrWhiteSpace(authority))
        {
            throw new InvalidOperationException("EntraAuthority is not configured.");
        }

        var metadataAddress =
            $"{authority.TrimEnd('/')}/v2.0/.well-known/openid-configuration";
        var documentRetriever = new HttpDocumentRetriever
        {
            RequireHttps = true,
        };

        _configurationManager = new ConfigurationManager<OpenIdConnectConfiguration>(
            metadataAddress,
            new OpenIdConnectConfigurationRetriever(),
            documentRetriever);
    }

    public async Task<ClaimsPrincipal?> ValidateAsync(
        FunctionHttpRequestData request,
        CancellationToken cancellationToken)
    {
        if (!request.Headers.TryGetValues("Authorization", out var values))
        {
            return null;
        }

        var authorization = values.FirstOrDefault();
        if (string.IsNullOrWhiteSpace(authorization) ||
            !authorization.StartsWith("Bearer ", StringComparison.OrdinalIgnoreCase))
        {
            return null;
        }

        var token = authorization["Bearer ".Length..].Trim();
        if (string.IsNullOrWhiteSpace(token))
        {
            return null;
        }

        try
        {
            var openIdConfiguration =
                await _configurationManager.GetConfigurationAsync(cancellationToken);
            var validationParameters = new TokenValidationParameters
            {
                ValidateIssuer = true,
                ValidIssuer = openIdConfiguration.Issuer,
                ValidateAudience = true,
                ValidAudience = _audience,
                ValidateLifetime = true,
                ValidateIssuerSigningKey = true,
                IssuerSigningKeys = openIdConfiguration.SigningKeys,
                RequireSignedTokens = true,
                ClockSkew = TimeSpan.FromMinutes(2),
                RoleClaimType = "roles",
                NameClaimType = "preferred_username",
            };

            var handler = new JwtSecurityTokenHandler();
            return handler.ValidateToken(token, validationParameters, out _);
        }
        catch (SecurityTokenException)
        {
            return null;
        }
        catch (ArgumentException)
        {
            return null;
        }
    }
}
