using System.Security.Claims;
using System.Security.Cryptography;
using System.Text;
using System.Text.Encodings.Web;
using Microsoft.AspNetCore.Authentication;
using Microsoft.Extensions.Options;

namespace NorthwindAPI
{
    // Authenticates requests from the Northwind MVC app by checking the X-Api-Key header
    // against the ApiKey setting (appsettings.Development.json locally, App Service settings on Azure).
    public class ApiKeyAuthenticationHandler : AuthenticationHandler<AuthenticationSchemeOptions>
    {
        public const string SchemeName = "ApiKey";
        public const string HeaderName = "X-Api-Key";

        private readonly IConfiguration _config;

        public ApiKeyAuthenticationHandler(IOptionsMonitor<AuthenticationSchemeOptions> options,
            ILoggerFactory logger, UrlEncoder encoder, IConfiguration config)
            : base(options, logger, encoder)
        {
            _config = config;
        }

        protected override Task<AuthenticateResult> HandleAuthenticateAsync()
        {
            string? expectedKey = _config["ApiKey"];
            if (string.IsNullOrEmpty(expectedKey))
            {
                return Task.FromResult(AuthenticateResult.Fail("API key is not configured."));
            }

            if (!Request.Headers.TryGetValue(HeaderName, out var providedKey))
            {
                return Task.FromResult(AuthenticateResult.NoResult());
            }

            byte[] provided = Encoding.UTF8.GetBytes(providedKey.ToString());
            byte[] expected = Encoding.UTF8.GetBytes(expectedKey);
            if (!CryptographicOperations.FixedTimeEquals(provided, expected))
            {
                return Task.FromResult(AuthenticateResult.Fail("Invalid API key."));
            }

            var claims = new[] { new Claim(ClaimTypes.Name, "NorthwindMvc") };
            var identity = new ClaimsIdentity(claims, SchemeName);
            var ticket = new AuthenticationTicket(new ClaimsPrincipal(identity), SchemeName);
            return Task.FromResult(AuthenticateResult.Success(ticket));
        }
    }
}
