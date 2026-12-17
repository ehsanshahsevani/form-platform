using FormPlatform.Integration.Application.ExternalIdentities;
using FormPlatform.Integration.Application.Integrations;
using FormPlatform.Integration.Contracts.ExternalIdentities;
using FormPlatform.Integration.Contracts.Integrations;
using FormPlatform.Integration.Contracts.TokenExchange;
using FormPlatform.Integration.Domain.Identities;
using FormPlatform.Integration.Domain.Integrations;
using FormPlatform.Integration.Domain.Security;
using IntegrationAggregate = FormPlatform.Integration.Domain.Integrations.Integration;

namespace FormPlatform.Modules.Integration.UnitTests.Common;

internal static class IntegrationTestData
{
	public static readonly DateTime Now = new(2026, 1, 1, 0, 0, 0, DateTimeKind.Utc);
	public static readonly Guid TenantId = Guid.Parse("11111111-1111-1111-1111-111111111111");

	public static IntegrationAggregate CreateIntegration()
	{
		return IntegrationAggregate.Create(TenantId, "Connected app", "client-a", Now);
	}

	public static IntegrationAggregate CreateIntegrationWithTrust()
	{
		var integration = CreateIntegration();
		integration.GrantPermission(IntegrationPermission.SubmissionCreate, Now);
		integration.GrantPermission(IntegrationPermission.FormRuntimeAccess, Now);
		integration.RegisterTrustedIssuer(CreateIssuer(), Now);
		integration.RegisterAudience("form-platform-runtime", Now);
		integration.AllowClientAuthenticationMethod(
			IntegrationClientAuthenticationMethods.ClientSecretPost,
			Now);
		integration.EnableTokenExchange(Now);
		integration.EnableDirectTrust(Now);
		return integration;
	}

	public static AuthenticatedIntegrationClient CreateAuthenticatedClient(
		IntegrationAggregate integration,
		Guid? tenantId = null)
	{
		return new AuthenticatedIntegrationClient(
			integration.Id,
			tenantId ?? integration.TenantId,
			new HashSet<string>(StringComparer.Ordinal)
			{
				IntegrationPermissionCodes.SubmissionCreate,
				IntegrationPermissionCodes.FormRuntimeAccess
			});
	}

	public static TrustedIssuerConfiguration CreateIssuer()
	{
		return TrustedIssuerConfiguration.Create(
			"https://issuer.example.test",
			"form-platform-runtime",
			["RS256"],
			[CreateKey()],
			nowUtc: Now);
	}

	public static TrustedSigningKeyConfiguration CreateKey(string algorithm = "RS256")
	{
		return new TrustedSigningKeyConfiguration("key-1", algorithm, "public-key-material");
	}

	public static ValidatedExternalTokenEvidence CreateEvidence(Guid integrationId)
	{
		return new ValidatedExternalTokenEvidence(
			integrationId,
			"https://issuer.example.test",
			["form-platform-runtime"],
			"RS256",
			"key-1",
			true,
			Now.AddMinutes(5),
			null,
			Now.AddMinutes(-1),
			"external_respondent",
			"external-subject-7",
			[
				IntegrationPermissionCodes.SubmissionCreate,
				IntegrationPermissionCodes.SubmissionRead
			],
			IntegrationAuthenticationMethod.SignedExternalAssertion,
			"at+jwt",
			"external-application-client",
			"external-token-id");
	}
}
