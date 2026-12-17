using System.Text.Json;
using System.Security.Claims;
using System.IdentityModel.Tokens.Jwt;
using FormPlatform.Identity.Application.Authentication;
using FormPlatform.Identity.Contracts.Authentication;
using FormPlatform.Identity.Domain.Common;
using FormPlatform.Identity.Domain.Credentials;
using FormPlatform.Identity.Domain.Sessions;
using FormPlatform.Identity.Domain.Users;
using FormPlatform.Identity.Infrastructure.Configuration;
using FormPlatform.Identity.Infrastructure.Services;
using Microsoft.IdentityModel.Tokens;
using Xunit;

namespace FormPlatform.Modules.Identity.UnitTests;

public sealed class IdentityTests
{
	private static readonly DateTime Now = new(2026, 1, 1, 0, 0, 0, DateTimeKind.Utc);

	[Fact]
	public void Platform_phone_number_requires_canonical_iranian_mobile_format()
	{
		Assert.Throws<ArgumentException>(() => PlatformPhoneNumber.Create(" "));
		Assert.Throws<ArgumentException>(() => PlatformPhoneNumber.Create("09172033053"));
		Assert.Throws<ArgumentException>(() => PlatformPhoneNumber.Create("8172033053"));
		Assert.Throws<ArgumentException>(() => PlatformPhoneNumber.Create("91720330۵3"));

		var phoneNumber = PlatformPhoneNumber.Create("9172033053");

		Assert.Equal("9172033053", phoneNumber.Value);
		Assert.Equal("9172033053", phoneNumber.NormalizedValue);
	}

	[Fact]
	public void Platform_email_requires_a_valid_address_and_has_normalized_value()
	{
		Assert.Throws<ArgumentException>(() => PlatformEmailAddress.Create("not-an-email"));

		var email = PlatformEmailAddress.Create(" Alice@example.test ");

		Assert.Equal("Alice@example.test", email.Value);
		Assert.Equal("ALICE@EXAMPLE.TEST", email.NormalizedValue);
	}

	[Fact]
	public void Platform_user_starts_active_with_unconfigured_credentials_and_unverified_email()
	{
		var user = CreateUser();

		Assert.NotEqual(Guid.Empty, user.Id);
		Assert.Equal("9172033053", user.NormalizedPhoneNumber);
		Assert.Equal("ALICE@EXAMPLE.TEST", user.NormalizedEmail);
		Assert.Equal(PlatformCredentialState.NotConfigured, user.CredentialState);
		Assert.Equal(PlatformUserStatus.Active, user.Status);
		Assert.Null(user.EmailVerifiedAtUtc);
		Assert.Equal(Now, user.CreatedAtUtc);
		Assert.Equal(Now, user.UpdatedAtUtc);
	}

	[Fact]
	public void Platform_user_status_transitions_update_timestamp()
	{
		var user = CreateUser();
		user.Disable(Now.AddMinutes(1));

		Assert.Equal(PlatformUserStatus.Disabled, user.Status);
		Assert.Equal(Now.AddMinutes(1), user.UpdatedAtUtc);

		user.Activate(Now.AddMinutes(2));

		Assert.Equal(PlatformUserStatus.Active, user.Status);
		Assert.Equal(Now.AddMinutes(2), user.UpdatedAtUtc);
	}

	[Fact]
	public void Changing_email_clears_verification_state()
	{
		var user = CreateUser();
		user.VerifyEmail(Now.AddMinutes(1));
		user.ChangeEmail(
			PlatformEmailAddress.Create("new@example.test"),
			Now.AddMinutes(2));

		Assert.Equal("NEW@EXAMPLE.TEST", user.NormalizedEmail);
		Assert.Null(user.EmailVerifiedAtUtc);
		Assert.Equal(Now.AddMinutes(2), user.UpdatedAtUtc);
	}

	[Fact]
	public void Credential_state_requires_configuration_before_reset()
	{
		var user = CreateUser();
		Assert.Throws<InvalidOperationException>(() => user.RequireCredentialReset(Now.AddMinutes(1)));

		user.MarkCredentialConfigured(Now.AddMinutes(1));
		user.RequireCredentialReset(Now.AddMinutes(2));

		Assert.Equal(PlatformCredentialState.ResetRequired, user.CredentialState);
	}

	[Fact]
	public void Authentication_session_validates_user_and_expiration()
	{
		Assert.Throws<ArgumentException>(() => AuthenticationSession.Create(Guid.Empty, Now, Now.AddDays(1)));
		Assert.Throws<ArgumentException>(() => AuthenticationSession.Create(Guid.NewGuid(), Now, Now));

		var user = CreateUser();
		var session = AuthenticationSession.Create(user.Id, Now, Now.AddDays(1));
		session.Revoke(Now.AddMinutes(1));

		Assert.Equal(user.Id, session.PlatformUserId);
		Assert.Equal(Now.AddMinutes(1), session.RevokedAtUtc);
	}

	[Fact]
	public void Login_contract_serializes_stable_property_names()
	{
		var loginJson = JsonSerializer.Serialize(new LoginRequest("9172033053", "secret"));
		var loginResponseJson = JsonSerializer.Serialize(
			new LoginResponse("opaque-ticket", Now.AddMinutes(5)));

		Assert.Contains("\"phoneNumber\"", loginJson);
		Assert.Contains("\"password\"", loginJson);
		Assert.Contains("\"selectionTicket\"", loginResponseJson);
		Assert.Contains("\"expiresAtUtc\"", loginResponseJson);
	}

	[Fact]
	public void Management_token_contract_supports_platform_scope_without_tenant()
	{
		var tokenSet = new ManagementTokenSet(
			"access",
			Now.AddMinutes(10),
			"refresh",
			Now.AddDays(1),
			null);
		var json = JsonSerializer.Serialize(tokenSet);
		var restored = JsonSerializer.Deserialize<ManagementTokenSet>(json);

		Assert.NotNull(restored);
		Assert.Null(restored.ActiveTenantId);
		Assert.Contains("\"activeTenantId\":null", json);
	}

	[Fact]
	public async Task Runtime_token_uses_shared_key_and_configured_runtime_audience()
	{
		var settings = new JwtAuthenticationSettings
		{
			Issuer = "FormPlatform.Test",
			ManagementAudience = "FormPlatform.Management.Test",
			RuntimeAudiences = ["FormPlatform.Runtime.Test"]
		};
		using var keyRing = RsaJwtKeyRing.Create(settings, true);
		var signer = new JwtAccessTokenSigner(keyRing);
		var token = await signer.IssueRuntimeTokenAsync(
			new JwtAccessTokenRequest(
				"FormPlatform.Runtime.Test",
				[
					new Claim(JwtRegisteredClaimNames.Sub, "external-user-1"),
					new Claim("token_purpose", "external_respondent")
				],
				DateTime.UtcNow,
				DateTime.UtcNow.AddMinutes(5)),
			CancellationToken.None);

		var parsedToken = new JwtSecurityTokenHandler().ReadJwtToken(token);
		var handler = new JwtSecurityTokenHandler();
		handler.MapInboundClaims = false;
		var principal = handler.ValidateToken(
			token,
			new TokenValidationParameters
			{
				ValidateIssuer = true,
				ValidIssuer = keyRing.Issuer,
				ValidateAudience = true,
				ValidAudiences = keyRing.ValidAudiences,
				ValidateIssuerSigningKey = true,
				IssuerSigningKeys = keyRing.ValidationKeys,
				ValidateLifetime = true,
				ValidAlgorithms = [SecurityAlgorithms.RsaSha256]
			},
			out _);

		Assert.Equal("external-user-1", principal.FindFirst(JwtRegisteredClaimNames.Sub)?.Value);
		Assert.Equal("external_respondent", principal.FindFirst("token_purpose")?.Value);
		Assert.Equal("at+jwt", parsedToken.Header.Typ);
	}

	[Fact]
	public async Task Runtime_token_rejects_unconfigured_audience()
	{
		var settings = new JwtAuthenticationSettings
		{
			Issuer = "FormPlatform.Test",
			ManagementAudience = "FormPlatform.Management.Test",
			RuntimeAudiences = ["FormPlatform.Runtime.Test"]
		};
		using var keyRing = RsaJwtKeyRing.Create(settings, true);
		var signer = new JwtAccessTokenSigner(keyRing);

		await Assert.ThrowsAsync<InvalidOperationException>(() =>
			signer.IssueRuntimeTokenAsync(
				new JwtAccessTokenRequest(
					"https://unconfigured.example.test",
					Array.Empty<Claim>(),
					DateTime.UtcNow,
					DateTime.UtcNow.AddMinutes(5)),
				CancellationToken.None));
	}

	[Fact]
	public void Identity_domain_and_application_do_not_reference_tenant_or_persistence_modules()
	{
		var domainReferences = typeof(PlatformUser).Assembly.GetReferencedAssemblies();
		var applicationReferences = typeof(FormPlatform.Identity.Application.Authentication.IAuthenticationService)
			.Assembly
			.GetReferencedAssemblies();

		Assert.DoesNotContain(
			domainReferences,
			assembly => assembly.Name!.Contains("TenantManagement", StringComparison.Ordinal));
		Assert.DoesNotContain(
			domainReferences,
			assembly => assembly.Name!.Contains("EntityFrameworkCore", StringComparison.Ordinal));
		Assert.DoesNotContain(
			applicationReferences,
			assembly => assembly.Name!.Contains("TenantManagement", StringComparison.Ordinal));
		Assert.DoesNotContain(
			applicationReferences,
			assembly => assembly.Name!.Contains("Forms", StringComparison.Ordinal));
		Assert.DoesNotContain(
			applicationReferences,
			assembly => assembly.Name!.Contains("EntityFrameworkCore", StringComparison.Ordinal));
		Assert.DoesNotContain(
			applicationReferences,
			assembly => assembly.Name!.Contains("AspNetCore.Identity", StringComparison.Ordinal));
	}

	private static PlatformUser CreateUser()
	{
		return PlatformUser.Create(
			PlatformPhoneNumber.Create("9172033053"),
			PlatformEmailAddress.Create("alice@example.test"),
			Now);
	}
}
