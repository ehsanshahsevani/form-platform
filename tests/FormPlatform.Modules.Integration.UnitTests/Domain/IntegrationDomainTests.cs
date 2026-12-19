using FormPlatform.Integration.Application.ExternalIdentities;
using FormPlatform.Integration.Contracts.ExternalIdentities;
using FormPlatform.Integration.Contracts.Integrations;
using FormPlatform.Integration.Contracts.TokenExchange;
using FormPlatform.Integration.Domain.Identities;
using FormPlatform.Integration.Domain.Integrations;
using FormPlatform.Integration.Domain.Security;
using static FormPlatform.Modules.Integration.UnitTests.Common.IntegrationTestData;
using IntegrationAggregate = FormPlatform.Integration.Domain.Integrations.Integration;
using Xunit;

namespace FormPlatform.Modules.Integration.UnitTests;

public sealed class IntegrationDomainTests
{
	[Fact]
	public void Integration_requires_one_tenant_and_valid_registration_fields()
	{
		Assert.Throws<ArgumentException>(() => IntegrationAggregate.Create(Guid.Empty, "app", "client-a", Now));
		Assert.Throws<ArgumentException>(() => IntegrationAggregate.Create(TenantId, " ", "client-a", Now));
		Assert.Throws<ArgumentException>(() => IntegrationAggregate.Create(TenantId, "app", " ", Now));

		var integration = IntegrationAggregate.Create(TenantId, " App ", " client-a ", Now);

		Assert.Equal(TenantId, integration.TenantId);
		Assert.Equal("App", integration.Name);
		Assert.Equal("client-a", integration.ClientIdentifier);
		Assert.Equal("CLIENT-A", integration.NormalizedClientIdentifier);
		Assert.Equal(IntegrationStatus.Active, integration.Status);
		Assert.False(integration.TokenExchangeEnabled);
		Assert.False(integration.DirectTrustEnabled);
		Assert.Empty(integration.AllowedClientAuthenticationMethods);
	}

	[Fact]
	public void Integration_owner_cannot_be_changed_through_ordinary_updates()
	{
		var tenantProperty = typeof(IntegrationAggregate).GetProperty(nameof(IntegrationAggregate.TenantId));

		Assert.NotNull(tenantProperty);
		Assert.True(tenantProperty.SetMethod?.IsPrivate == true);
	}

	[Fact]
	public void Revoked_integration_cannot_be_activated_again()
	{
		var integration = CreateIntegration();
		integration.Disable(Now.AddMinutes(1));
		Assert.Equal(IntegrationStatus.Disabled, integration.Status);

		integration.Activate(Now.AddMinutes(2));
		integration.Revoke(Now.AddMinutes(3));

		Assert.Equal(IntegrationStatus.Revoked, integration.Status);
		Assert.Throws<InvalidOperationException>(() => integration.Activate(Now.AddMinutes(4)));
	}

	[Fact]
	public void Revoked_client_credential_is_marked_and_kept_as_audit_record()
	{
		var integration = CreateIntegration();
		var credential = integration.IssueClientSecret("secret-hash", Now.AddMinutes(1));

		integration.RevokeClientSecret(credential.Id, Now.AddMinutes(2));

		Assert.Single(integration.ClientSecrets);
		Assert.Equal(Now.AddMinutes(2), integration.ClientSecrets.Single().RevokedAtUtc);
	}

	[Fact]
	public void Permissions_are_explicit_and_readers_cannot_mutate_the_aggregate()
	{
		var integration = CreateIntegration();
		integration.GrantPermission(IntegrationPermission.SubmissionCreate, Now.AddMinutes(1));

		var exposedPermissions = Assert.IsType<HashSet<IntegrationPermission>>(integration.Permissions);
		exposedPermissions.Add(IntegrationPermission.SubmissionRead);

		Assert.Contains(IntegrationPermission.SubmissionCreate, integration.Permissions);
		Assert.DoesNotContain(IntegrationPermission.SubmissionRead, integration.Permissions);
		integration.RevokePermission(IntegrationPermission.SubmissionCreate, Now.AddMinutes(2));
		Assert.Empty(integration.Permissions);
	}

	[Fact]
	public void External_identity_is_scoped_by_integration_and_contains_no_profile_snapshot()
	{
		var integrationId = Guid.NewGuid();
		var first = ExternalIdentity.Create(integrationId, " respondent-42 ");
		var sameSubjectFromAnotherIntegration = ExternalIdentity.Create(Guid.NewGuid(), "respondent-42");
		var sameIntegrationWithDifferentSubject = ExternalIdentity.Create(integrationId, "respondent-42");

		Assert.NotEqual(first, sameSubjectFromAnotherIntegration);
		Assert.NotEqual(first, sameIntegrationWithDifferentSubject);
		Assert.Equal(" respondent-42 ", first.ExternalSubjectId);
		Assert.Equal(new[] { "ExternalSubjectId", "IntegrationId" },
			typeof(ExternalIdentity).GetProperties().Select(property => property.Name).OrderBy(name => name));
		Assert.DoesNotContain(
			"TenantId",
			typeof(ValidatedExternalTokenEvidence).GetProperties().Select(property => property.Name));
		Assert.Throws<ArgumentException>(() => ExternalIdentity.Create(Guid.Empty, "respondent-42"));
		Assert.Throws<ArgumentException>(() => ExternalIdentity.Create(Guid.NewGuid(), " "));
	}

	[Fact]
	public void Trusted_issuer_requires_https_registered_keys_and_allowed_algorithms()
	{
		Assert.Throws<ArgumentException>(() => TrustedIssuerConfiguration.Create(
			"http://issuer.example.test",
			"form-platform-runtime",
			["RS256"],
			[CreateKey()]));
		Assert.Throws<ArgumentException>(() => TrustedIssuerConfiguration.Create(
			"https://issuer.example.test",
			"form-platform-runtime",
			["none"],
			[CreateKey()]));
		Assert.Throws<ArgumentException>(() => TrustedIssuerConfiguration.Create(
			"https://issuer.example.test",
			"form-platform-runtime",
			["PS256"],
			[new TrustedSigningKeyConfiguration("ps-key", "PS256", "public-key-material")]));
		Assert.Throws<ArgumentException>(() => TrustedIssuerConfiguration.Create(
			"https://issuer.example.test",
			"form-platform-runtime",
			["ES256"],
			[new TrustedSigningKeyConfiguration("ec-key", "ES256", "public-key-material")]));
		Assert.Throws<ArgumentException>(() => TrustedIssuerConfiguration.Create(
			"https://issuer.example.test",
			"form-platform-runtime",
			["RS256"],
			[CreateKey("ES256")]));
		Assert.ThrowsAny<ArgumentException>(() => TrustedIssuerConfiguration.CreateWithAudiences(
			"https://issuer.example.test",
			["form-platform-runtime"],
			["RS256"],
			null,
			nowUtc: Now));

		var issuer = CreateIssuer();
		Assert.Equal("https://issuer.example.test", issuer.Issuer);
		Assert.Equal("form-platform-runtime", issuer.Audience);
		Assert.Equal("public-key-material", issuer.TrustedSigningKeys[0].PublicKeyMaterial);
		Assert.Equal(TrustedIssuerStatus.Active, issuer.Status);
		var legacyIssuer = TrustedIssuerConfiguration.Create(
			"Labrator.Api",
			"FormPlatform.Api",
			["RS256"],
			[CreateKey()]);
		Assert.Equal("Labrator.Api", legacyIssuer.Issuer);
		issuer.Disable(Now.AddMinutes(1));
		Assert.Equal(TrustedIssuerStatus.Disabled, issuer.Status);
		issuer.Activate(Now.AddMinutes(2));
		Assert.Equal(TrustedIssuerStatus.Active, issuer.Status);
		issuer.UpdateDiscoveryEndpoints(
			"https://metadata.example.test/.well-known/openid-configuration",
			"https://keys.example.test/jwks",
			Now.AddMinutes(3));
		Assert.Equal("https://keys.example.test/jwks", issuer.JwksUri);
		Assert.Throws<ArgumentException>(() => TrustedIssuerConfiguration.Create(
			"https://issuer.example.test",
			"form-platform-runtime",
			["HS256"],
			[CreateKey("HS256")]));
		Assert.Throws<ArgumentException>(() => TrustedIssuerConfiguration.Create(
			"https://issuer.example.test",
			"form-platform-runtime",
			["RS256"],
			[CreateKey()],
			jwksUri: "https://127.0.0.1/keys"));
		Assert.Throws<ArgumentException>(() => TrustedIssuerConfiguration.Create(
			"https://issuer.example.test",
			"form-platform-runtime",
			["RS256"],
			[new TrustedSigningKeyConfiguration("private", "RS256", "-----BEGIN PRIVATE KEY-----")]));

		var discoveryIssuer = TrustedIssuerConfiguration.CreateWithAudiences(
			"https://issuer.example.test",
			["connected-app"],
			["RS256"],
			null,
			jwksUri: "https://keys.example.test/jwks",
			nowUtc: Now);
		Assert.Empty(discoveryIssuer.TrustedSigningKeys);
		Assert.Equal("https://keys.example.test/jwks", discoveryIssuer.JwksUri);

		var rotatingIssuer = CreateIssuer();
		rotatingIssuer.ReplaceTrustedSigningKeys(
			[CreateKey(), new TrustedSigningKeyConfiguration("key-2", "RS256", "next-public-key")],
			Now.AddMinutes(1));
		Assert.Equal(2, rotatingIssuer.TrustedSigningKeys.Count);
		rotatingIssuer.ReplaceTrustedSigningKeys(
			[new TrustedSigningKeyConfiguration("key-2", "RS256", "next-public-key")],
			Now.AddMinutes(2));
		Assert.Equal("key-2", Assert.Single(rotatingIssuer.TrustedSigningKeys).KeyId);

		var trustedProviderId = rotatingIssuer.TrustedProviderId;
		rotatingIssuer.UpdateTrustConfiguration(
			"https://new-issuer.example.test",
			["new-audience"],
			["RS256"],
			[new TrustedSigningKeyConfiguration("new-key", "RS256", "new-public-key")],
			Now.AddMinutes(3));
		Assert.Equal(trustedProviderId, rotatingIssuer.TrustedProviderId);
		Assert.Equal("https://new-issuer.example.test", rotatingIssuer.Issuer);
		Assert.Equal("new-audience", rotatingIssuer.Audience);
		Assert.Equal("new-key", Assert.Single(rotatingIssuer.TrustedSigningKeys).KeyId);
	}

	[Fact]
	public void Integration_authentication_paths_require_trust_and_registered_audiences()
	{
		var integration = CreateIntegration();
		Assert.Throws<InvalidOperationException>(() => integration.EnableTokenExchange(Now));
		Assert.Throws<InvalidOperationException>(() => integration.EnableDirectTrust(Now));

		integration.RegisterTrustedIssuer(CreateIssuer(), Now);
		Assert.Throws<InvalidOperationException>(() => integration.EnableTokenExchange(Now));
		Assert.Throws<InvalidOperationException>(() => integration.EnableDirectTrust(Now));

		integration.RegisterAudience("form-platform-runtime", Now);
		Assert.Throws<InvalidOperationException>(() => integration.EnableTokenExchange(Now));
		Assert.Throws<InvalidOperationException>(() => integration.EnableDirectTrust(Now));

		integration.AllowClientAuthenticationMethod(
			IntegrationClientAuthenticationMethods.ClientSecretPost,
			Now);
		integration.EnableTokenExchange(Now);
		integration.EnableDirectTrust(Now);

		Assert.True(integration.TokenExchangeEnabled);
		Assert.True(integration.DirectTrustEnabled);
		Assert.Contains("form-platform-runtime", integration.AllowedAudiences);

		integration.AllowClientAuthenticationMethod(
			IntegrationClientAuthenticationMethods.PrivateKeyJwt,
			Now.AddMinutes(1));
		Assert.Contains(
			IntegrationClientAuthenticationMethods.PrivateKeyJwt,
			integration.AllowedClientAuthenticationMethods);
		integration.RevokeClientAuthenticationMethod(
			IntegrationClientAuthenticationMethods.PrivateKeyJwt,
			Now.AddMinutes(2));
		Assert.Equal(
			new[] { IntegrationClientAuthenticationMethods.ClientSecretPost },
			integration.AllowedClientAuthenticationMethods);

		integration.DisableTokenExchange(Now.AddMinutes(3));
		integration.DisableDirectTrust(Now.AddMinutes(4));
		Assert.False(integration.TokenExchangeEnabled);
		Assert.False(integration.DirectTrustEnabled);
	}

	[Fact]
	public void An_integration_has_one_canonical_subject_issuer_in_this_phase()
	{
		var integration = CreateIntegration();
		integration.RegisterTrustedIssuer(CreateIssuer(), Now);

		Assert.Throws<InvalidOperationException>(() => integration.RegisterTrustedIssuer(
			TrustedIssuerConfiguration.Create(
				"https://another-issuer.example.test",
				"form-platform-runtime",
				["RS256"],
				[CreateKey()],
				nowUtc: Now),
			Now.AddMinutes(1)));
	}
}
