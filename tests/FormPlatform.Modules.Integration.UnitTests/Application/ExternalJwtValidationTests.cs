using System.Globalization;
using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text;
using FormPlatform.Integration.Contracts.ExternalIdentities;
using FormPlatform.Integration.Infrastructure.Services;
using Microsoft.Extensions.Configuration;
using Microsoft.IdentityModel.Tokens;
using Xunit;

namespace FormPlatform.Modules.Integration.UnitTests;

public sealed class ExternalJwtValidationTests
{
	[Fact]
	public async Task Validates_labrator_hs256_token_without_kid_using_integration_secret_reference()
	{
		var integrationId = Guid.NewGuid();
		var secretReference = Guid.NewGuid();
		var secret = "a-labrator-compatible-secret-with-at-least-32-bytes";
		var issuer = "Labrator.Api";
		var audience = "FormPlatform.Api";
		var now = DateTime.UtcNow;
		var key = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(secret));
		var credentials = new SigningCredentials(key, SecurityAlgorithms.HmacSha256);
		var claims = new[]
		{
			new Claim("sub", "labrator-user-123"),
			new Claim("jti", Guid.NewGuid().ToString()),
			new Claim("iat", new DateTimeOffset(now).ToUnixTimeSeconds().ToString(CultureInfo.InvariantCulture), ClaimValueTypes.Integer64),
			new Claim("token_purpose", "external_respondent"),
			new Claim("client_id", "labrator-portal"),
			new Claim("scope", "form.runtime.access submission.create"),
			new Claim("phone_number", "+12025550123")
		};
		var token = new JwtSecurityToken(
			issuer,
			audience,
			claims,
			now.AddSeconds(-1),
			now.AddMinutes(5),
			credentials);
		token.Header["typ"] = "at+jwt";
		var serializedToken = new JwtSecurityTokenHandler().WriteToken(token);
		var configurationValues = new Dictionary<string, string?>
		{
			[$"Authentication:ExternalHmacSecrets:{integrationId:D}:{secretReference:D}"] = secret
		};
		var configuration = new ConfigurationBuilder()
			.AddInMemoryCollection(configurationValues)
			.Build();
		using var resolver = new TrustedIssuerSigningKeyResolver(new HttpClient(), configuration);
		var validator = new JwtExternalSubjectTokenValidator(resolver);
		var trustedIssuer = new TrustedIssuerConfigurationDto(
			issuer,
			audience,
			["HS256"],
			[new TrustedSigningKeyDto("labrator-hs256", "HS256", string.Empty, secretReference.ToString("D"))],
			Status: "Active",
			ExpectedAudiences: [audience]);

		var evidence = await validator.ValidateAsync(
			new ExternalAccessTokenValidationRequest(integrationId, serializedToken, audience),
			[trustedIssuer],
			CancellationToken.None);

		Assert.NotNull(evidence);
		Assert.Equal(issuer, evidence.Issuer);
		Assert.Equal("labrator-user-123", evidence.ExternalSubjectId);
		Assert.Equal("labrator-portal", evidence.ClientIdentifier);
		Assert.Equal("HS256", evidence.SigningAlgorithm);
	}
}
