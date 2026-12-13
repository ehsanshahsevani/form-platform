using System.Text.Json;
using FormPlatform.Application.Abstractions;
using FormPlatform.Integration.Application.ExternalIdentities;
using FormPlatform.Integration.Application.Integrations;
using FormPlatform.Integration.Application.TokenExchange;
using FormPlatform.Integration.Contracts.ExternalIdentities;
using FormPlatform.Integration.Contracts.Integrations;
using FormPlatform.Integration.Contracts.TokenExchange;
using FormPlatform.Integration.Domain.Identities;
using FormPlatform.Integration.Domain.Integrations;
using FormPlatform.Integration.Domain.Security;
using FormPlatform.TenantManagement.Contracts.Memberships;
using IntegrationAggregate = FormPlatform.Integration.Domain.Integrations.Integration;
using Xunit;

namespace FormPlatform.Integration.UnitTests;

public sealed class IntegrationTests
{
	private static readonly DateTime Now = new(2026, 1, 1, 0, 0, 0, DateTimeKind.Utc);
	private static readonly Guid TenantId = Guid.Parse("11111111-1111-1111-1111-111111111111");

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
	public async Task Client_identifier_is_unique_case_insensitively_during_registration()
	{
		var repository = new FakeIntegrationRepository();
		var tenantReader = new FakeTenantDirectoryReader(TenantAvailabilityStatus.Active);
		var existing = IntegrationAggregate.Create(TenantId, "Existing", "client-A", Now);
		repository.Integrations.Add(existing);
		var service = new IntegrationRegistrationService(
			repository,
			tenantReader,
			new FakeRuntimeAudienceCatalog("FormPlatform.Runtime"),
			new FixedClock(Now));

		var result = await service.RegisterAsync(
			TenantId,
			new CreateIntegrationRequest("New", " CLIENT-a "),
			CancellationToken.None);

		Assert.False(result.IsSuccess);
		Assert.Equal(IntegrationErrorCodes.ClientIdentifierConflict, result.Error?.Code);
		Assert.Empty(repository.AddedIntegrations);
	}

	[Fact]
	public async Task Registration_rejects_tenants_that_are_not_active()
	{
		var repository = new FakeIntegrationRepository();
		var tenantReader = new FakeTenantDirectoryReader(TenantAvailabilityStatus.NotFound);
		var service = new IntegrationRegistrationService(
			repository,
			tenantReader,
			new FakeRuntimeAudienceCatalog("FormPlatform.Runtime"),
			new FixedClock(Now));

		var result = await service.RegisterAsync(
			TenantId,
			new CreateIntegrationRequest("New", "client-b"),
			CancellationToken.None);

		Assert.False(result.IsSuccess);
		Assert.Equal(IntegrationErrorCodes.TenantUnavailable, result.Error?.Code);
		Assert.Empty(repository.AddedIntegrations);
	}

	[Fact]
	public async Task Registration_accepts_only_runtime_audiences_configured_by_the_host()
	{
		var repository = new FakeIntegrationRepository();
		var tenantReader = new FakeTenantDirectoryReader(TenantAvailabilityStatus.Active);
		var service = new IntegrationRegistrationService(
			repository,
			tenantReader,
			new FakeRuntimeAudienceCatalog("FormPlatform.Runtime"),
			new FixedClock(Now));

		var result = await service.RegisterAsync(
			TenantId,
			new CreateIntegrationRequest(
				"New",
				"client-c",
				Audiences: ["FormPlatform.Runtime"]),
			CancellationToken.None);

		Assert.True(result.IsSuccess);
		Assert.Contains("FormPlatform.Runtime", result.Value!.Audiences);
		Assert.Contains("FormPlatform.Runtime", repository.AddedIntegrations.Single().AllowedAudiences);
	}

	[Fact]
	public async Task Integration_management_changes_only_the_selected_tenants_permissions_and_status()
	{
		var repository = new FakeIntegrationRepository();
		var integration = CreateIntegration();
		repository.Integrations.Add(integration);
		var management = new IntegrationManagementService(
			repository,
			new FixedClock(Now.AddMinutes(1)));

		var permissionsResult = await management.ReplacePermissionsAsync(
			TenantId,
			integration.Id,
			[IntegrationPermissionCodes.SubmissionCreate, IntegrationPermissionCodes.SubmissionRead],
			CancellationToken.None);
		var statusResult = await management.SetStatusAsync(
			TenantId,
			integration.Id,
			"Disabled",
			CancellationToken.None);
		var crossTenantResult = await management.GetAsync(
			Guid.NewGuid(),
			integration.Id,
			CancellationToken.None);

		Assert.True(permissionsResult.IsSuccess);
		Assert.Equal(2, permissionsResult.Value.Permissions.Count);
		Assert.True(statusResult.IsSuccess);
		Assert.Equal(IntegrationStatus.Disabled, integration.Status);
		Assert.False(crossTenantResult.IsSuccess);
		Assert.Equal(IntegrationErrorCodes.NotFound, crossTenantResult.Error?.Code);
	}

	[Fact]
	public async Task Registration_rejects_runtime_audiences_not_configured_by_the_host()
	{
		var repository = new FakeIntegrationRepository();
		var tenantReader = new FakeTenantDirectoryReader(TenantAvailabilityStatus.Active);
		var service = new IntegrationRegistrationService(
			repository,
			tenantReader,
			new FakeRuntimeAudienceCatalog("FormPlatform.Runtime"),
			new FixedClock(Now));

		var result = await service.RegisterAsync(
			TenantId,
			new CreateIntegrationRequest(
				"New",
				"client-d",
				Audiences: ["https://unconfigured.example.test"]),
			CancellationToken.None);

		Assert.False(result.IsSuccess);
		Assert.Equal(IntegrationErrorCodes.InvalidRegistration, result.Error?.Code);
		Assert.Empty(repository.AddedIntegrations);
	}

	[Fact]
	public async Task Trusted_issuer_management_does_not_disclose_an_integration_from_another_tenant()
	{
		var repository = new FakeIntegrationRepository();
		var integration = IntegrationAggregate.Create(TenantId, "App", "client-e", Now);
		repository.Integrations.Add(integration);
		var service = new IntegrationManagementService(repository, new FixedClock(Now));

		var result = await service.ReadTrustedIssuersAsync(
			Guid.NewGuid(),
			integration.Id,
			CancellationToken.None);

		Assert.False(result.IsSuccess);
		Assert.Equal(IntegrationErrorCodes.NotFound, result.Error?.Code);
	}

	[Fact]
	public async Task Tenant_admin_can_update_trusted_issuer_configuration_for_their_integration()
	{
		var repository = new FakeIntegrationRepository();
		var integration = CreateIntegration();
		integration.RegisterTrustedIssuer(CreateIssuer(), Now);
		repository.Integrations.Add(integration);
		var service = new IntegrationManagementService(repository, new FixedClock(Now.AddMinutes(1)));
		var request = new RegisterTrustedIssuerRequest(
			"https://updated-issuer.example.test",
			["updated-audience"],
			["RS256"],
			[new TrustedSigningKeyDto("updated-key", "RS256", "updated-public-key")]);

		var result = await service.UpdateTrustedIssuerAsync(
			TenantId,
			integration.Id,
			integration.TrustedIssuers.Single().TrustedProviderId,
			request,
			CancellationToken.None);

		Assert.True(result.IsSuccess);
		Assert.Equal("https://updated-issuer.example.test", result.Value.Issuer);
		Assert.Equal("updated-audience", result.Value.Audience);
		Assert.Equal("updated-key", Assert.Single(result.Value.TrustedSigningKeys).KeyId);
		Assert.Equal(1, repository.SaveChangesCount);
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
	public void External_identity_contract_does_not_accept_a_subject_or_tenant_from_the_request()
	{
		var requestProperties = typeof(ExternalAccessTokenValidationRequest)
			.GetProperties()
			.Select(property => property.Name)
			.OrderBy(name => name)
			.ToArray();

		Assert.Equal(new[] { "AccessToken", "IntegrationId", "RequiredAudience" }, requestProperties);
		Assert.DoesNotContain(
			typeof(AuthenticatedIntegrationClient).GetProperties(),
			property => property.Name == "ClientSecret");
	}

	[Fact]
	public void Security_status_contracts_serialize_as_stable_strings()
	{
		var json = JsonSerializer.Serialize(ExternalAssertionValidationStatus.InvalidSignature);

		Assert.Equal("\"InvalidSignature\"", json);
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

	[Fact]
	public void Valid_external_assertion_creates_context_using_tenant_from_registered_integration()
	{
		var integration = CreateIntegrationWithTrust();
		var policy = new IntegrationExternalIdentityPolicy();
		var result = policy.Evaluate(
			integration,
			CreateEvidence(integration.Id),
			CreateAuthenticatedClient(integration),
			"form-platform-runtime",
			IntegrationPermissionCodes.SubmissionCreate,
			Now);

		Assert.Equal(ExternalAssertionValidationStatus.Valid, result.Status);
		Assert.NotNull(result.Context);
		Assert.Equal(integration.Id, result.Context.IntegrationId);
		Assert.Equal(integration.TenantId, result.Context.TenantId);
		Assert.Equal("external-subject-7", result.Context.ExternalSubjectId);
		Assert.Equal(IntegrationAuthenticationMethod.DirectTrust, result.Context.AuthenticationMethod);
		Assert.Equal(Now, result.Context.AuthenticatedAtUtc);
		Assert.Contains(IntegrationPermissionCodes.SubmissionCreate, result.Context.GrantedScopes);
		Assert.DoesNotContain(IntegrationPermissionCodes.SubmissionRead, result.Context.GrantedScopes);
	}

	[Fact]
	public async Task External_identity_resolver_passes_only_registered_trust_and_uses_registered_tenant()
	{
		var integration = CreateIntegrationWithTrust();
		var repository = new FakeIntegrationRepository();
		repository.Integrations.Add(integration);
		var validator = new FakeDirectTrustTokenValidator(CreateEvidence(integration.Id));
		var resolver = new ExternalIdentityResolver(
			repository,
			validator,
			new IntegrationExternalIdentityPolicy(),
			new FixedClock(Now));

		var result = await resolver.ResolveAsync(
			CreateAuthenticatedClient(integration),
			"opaque-signed-assertion",
			"form-platform-runtime",
			IntegrationPermissionCodes.SubmissionCreate,
			CancellationToken.None);

		Assert.Equal(ExternalAssertionValidationStatus.Valid, result.Status);
		Assert.NotNull(result.Context);
		Assert.Equal(integration.TenantId, result.Context.TenantId);
		Assert.Single(validator.TrustedIssuers);
		Assert.Equal("key-1", validator.TrustedIssuers[0].TrustedSigningKeys[0].KeyId);
		Assert.Equal("form-platform-runtime", validator.Request?.RequiredAudience);
	}

	[Fact]
	public async Task External_identity_resolver_rejects_a_client_context_with_a_forged_tenant()
	{
		var integration = CreateIntegrationWithTrust();
		var repository = new FakeIntegrationRepository();
		repository.Integrations.Add(integration);
		var validator = new FakeDirectTrustTokenValidator(CreateEvidence(integration.Id));
		var resolver = new ExternalIdentityResolver(
			repository,
			validator,
			new IntegrationExternalIdentityPolicy(),
			new FixedClock(Now));

		var result = await resolver.ResolveAsync(
			CreateAuthenticatedClient(integration, Guid.NewGuid()),
			"opaque-signed-assertion",
			"form-platform-runtime",
			IntegrationPermissionCodes.SubmissionCreate,
			CancellationToken.None);

		Assert.Equal(ExternalAssertionValidationStatus.IntegrationMismatch, result.Status);
		Assert.Null(result.Context);
		Assert.Empty(validator.TrustedIssuers);
	}

	[Fact]
	public async Task External_identity_resolver_rejects_assertions_that_the_trusted_validator_cannot_verify()
	{
		var integration = CreateIntegrationWithTrust();
		var repository = new FakeIntegrationRepository();
		repository.Integrations.Add(integration);
		var resolver = new ExternalIdentityResolver(
			repository,
			new FakeDirectTrustTokenValidator(null),
			new IntegrationExternalIdentityPolicy(),
			new FixedClock(Now));

		var result = await resolver.ResolveAsync(
			CreateAuthenticatedClient(integration),
			"untrusted-assertion",
			"form-platform-runtime",
			IntegrationPermissionCodes.SubmissionCreate,
			CancellationToken.None);

		Assert.Equal(ExternalAssertionValidationStatus.InvalidAssertion, result.Status);
		Assert.Null(result.Context);
	}

	[Theory]
	[InlineData("issuer", ExternalAssertionValidationStatus.UntrustedIssuer)]
	[InlineData("audience", ExternalAssertionValidationStatus.InvalidAudience)]
	[InlineData("expired", ExternalAssertionValidationStatus.Expired)]
	[InlineData("not-before", ExternalAssertionValidationStatus.NotYetValid)]
	[InlineData("issued-at", ExternalAssertionValidationStatus.InvalidIssuedAt)]
	[InlineData("signature", ExternalAssertionValidationStatus.InvalidSignature)]
	[InlineData("algorithm", ExternalAssertionValidationStatus.UnsupportedAlgorithm)]
	[InlineData("key", ExternalAssertionValidationStatus.UntrustedSigningKey)]
	[InlineData("integration", ExternalAssertionValidationStatus.IntegrationMismatch)]
	[InlineData("subject", ExternalAssertionValidationStatus.ExternalSubjectRequired)]
	[InlineData("scope", ExternalAssertionValidationStatus.ScopeDenied)]
	[InlineData("client-credentials", ExternalAssertionValidationStatus.ClientCredentialsCannotAuthenticateRespondent)]
	[InlineData("token-type", ExternalAssertionValidationStatus.InvalidTokenType)]
	[InlineData("token-purpose", ExternalAssertionValidationStatus.InvalidTokenPurpose)]
	[InlineData("client-id", ExternalAssertionValidationStatus.InvalidTokenClaims)]
	[InlineData("jti", ExternalAssertionValidationStatus.InvalidTokenClaims)]
	[InlineData("missing-iat", ExternalAssertionValidationStatus.InvalidIssuedAt)]
	public void External_assertion_policy_rejects_invalid_or_untrusted_evidence(
		string invalidPart,
		ExternalAssertionValidationStatus expectedStatus)
	{
		var integration = CreateIntegrationWithTrust();
		var evidence = CreateEvidence(integration.Id);
		evidence = invalidPart switch
		{
			"issuer" => evidence with { Issuer = "https://untrusted.example.test" },
			"audience" => evidence with { Audiences = ["another-audience"] },
			"expired" => evidence with { ExpiresAtUtc = Now },
			"not-before" => evidence with { NotBeforeUtc = Now.AddMinutes(1) },
			"issued-at" => evidence with { IssuedAtUtc = Now.AddMinutes(1) },
			"signature" => evidence with { SignatureValid = false },
			"algorithm" => evidence with { SigningAlgorithm = "HS256" },
			"key" => evidence with { SigningKeyId = "unregistered-key" },
			"integration" => evidence with { IntegrationId = Guid.NewGuid() },
			"subject" => evidence with { ExternalSubjectId = " " },
			"scope" => evidence with { Scopes = [IntegrationPermissionCodes.FormRuntimeAccess] },
			"client-credentials" => evidence with { AuthenticationMethod = IntegrationAuthenticationMethod.ClientCredentials },
			"token-type" => evidence with { TokenType = "JWT" },
			"token-purpose" => evidence with { TokenPurpose = "management_access_token" },
			"client-id" => evidence with { ClientIdentifier = null },
			"jti" => evidence with { TokenId = null },
			"missing-iat" => evidence with { IssuedAtUtc = null },
			_ => throw new ArgumentOutOfRangeException(nameof(invalidPart))
		};

		var result = new IntegrationExternalIdentityPolicy().Evaluate(
			integration,
			evidence,
			CreateAuthenticatedClient(integration),
			"form-platform-runtime",
			IntegrationPermissionCodes.SubmissionCreate,
			Now);

		Assert.Equal(expectedStatus, result.Status);
		Assert.Null(result.Context);
	}

	[Fact]
	public void Inactive_integration_and_ungranted_permissions_are_rejected()
	{
		var policy = new IntegrationExternalIdentityPolicy();
		var integration = CreateIntegrationWithTrust();
		integration.Disable(Now.AddMinutes(1));
		var disabled = policy.Evaluate(
			integration,
			CreateEvidence(integration.Id),
			CreateAuthenticatedClient(integration),
			"form-platform-runtime",
			IntegrationPermissionCodes.SubmissionCreate,
			Now.AddMinutes(2));
		Assert.Equal(ExternalAssertionValidationStatus.IntegrationInactive, disabled.Status);

		integration.Activate(Now.AddMinutes(3));
		integration.RevokePermission(IntegrationPermission.SubmissionCreate, Now.AddMinutes(4));

		var noPermission = policy.Evaluate(
			integration,
			CreateEvidence(integration.Id),
			CreateAuthenticatedClient(integration),
			"form-platform-runtime",
			IntegrationPermissionCodes.SubmissionCreate,
			Now.AddMinutes(5));
		Assert.Equal(ExternalAssertionValidationStatus.PermissionDenied, noPermission.Status);

		integration.Revoke(Now.AddMinutes(6));
		var revoked = policy.Evaluate(
			integration,
			CreateEvidence(integration.Id),
			CreateAuthenticatedClient(integration),
			"form-platform-runtime",
			IntegrationPermissionCodes.SubmissionCreate,
			Now.AddMinutes(7));
		Assert.Equal(ExternalAssertionValidationStatus.IntegrationInactive, revoked.Status);
	}

	[Fact]
	public void Token_exchange_checks_integration_audience_and_intersects_all_scope_grants()
	{
		var integration = CreateIntegrationWithTrust();
		var client = CreateAuthenticatedClient(integration);
		var policy = new TokenExchangeAuthorizationPolicy();
		var request = new TokenExchangeAuthorizationRequest(
			client,
			CreateEvidence(integration.Id) with { TokenPurpose = "external_respondent" },
			"form-platform-runtime",
			[IntegrationPermissionCodes.SubmissionCreate, IntegrationPermissionCodes.SubmissionRead],
			Now);

		var result = policy.Evaluate(integration, request);

		Assert.Equal(TokenExchangeStatus.Allowed, result.Status);
		Assert.Equal(integration.TenantId, result.Context?.TenantId);
		Assert.Equal(integration.Id, result.Context?.IntegrationId);
		Assert.Equal(new[] { IntegrationPermissionCodes.SubmissionCreate }, result.AuthorizedScopes);
		Assert.Equal(IntegrationAuthenticationMethod.TokenExchange, result.Context?.AuthenticationMethod);
		Assert.Equal(Now, result.Context?.AuthenticatedAtUtc);

		var wrongAudience = policy.Evaluate(
			integration,
			request with { Audience = "unregistered-resource" });
		Assert.Equal(TokenExchangeStatus.InvalidAudience, wrongAudience.Status);
		Assert.Null(wrongAudience.Context);

		var wrongClient = policy.Evaluate(
			integration,
			request with { Client = CreateAuthenticatedClient(integration, Guid.NewGuid()) });
		Assert.Equal(TokenExchangeStatus.IntegrationMismatch, wrongClient.Status);
		Assert.Null(wrongClient.Context);
	}

	[Fact]
	public void Token_exchange_rejects_machine_credentials_used_as_external_user_evidence()
	{
		var integration = CreateIntegrationWithTrust();
		var request = new TokenExchangeAuthorizationRequest(
			CreateAuthenticatedClient(integration),
			CreateEvidence(integration.Id) with
			{
				AuthenticationMethod = IntegrationAuthenticationMethod.ClientCredentials,
				TokenPurpose = "external_respondent"
			},
			"form-platform-runtime",
			[IntegrationPermissionCodes.SubmissionCreate],
			Now);

		var result = new TokenExchangeAuthorizationPolicy().Evaluate(integration, request);

		Assert.Equal(TokenExchangeStatus.InvalidSubjectToken, result.Status);
		Assert.Null(result.Context);
	}

	[Theory]
	[InlineData("signature", TokenExchangeStatus.InvalidSubjectToken)]
	[InlineData("expired", TokenExchangeStatus.InvalidSubjectToken)]
	[InlineData("issuer", TokenExchangeStatus.InvalidSubjectToken)]
	[InlineData("source-audience", TokenExchangeStatus.InvalidSubjectToken)]
	[InlineData("subject", TokenExchangeStatus.InvalidSubjectToken)]
	[InlineData("algorithm", TokenExchangeStatus.InvalidSubjectToken)]
	[InlineData("integration", TokenExchangeStatus.InvalidSubjectToken)]
	public void Token_exchange_rejects_untrusted_subject_token_evidence(
		string invalidPart,
		TokenExchangeStatus expectedStatus)
	{
		var integration = CreateIntegrationWithTrust();
		var evidence = CreateEvidence(integration.Id) with { TokenPurpose = "external_respondent" };
		evidence = invalidPart switch
		{
			"signature" => evidence with { SignatureValid = false },
			"expired" => evidence with { ExpiresAtUtc = Now },
			"issuer" => evidence with { Issuer = "https://unknown.example.test" },
			"source-audience" => evidence with { Audiences = ["wrong-source"] },
			"subject" => evidence with { ExternalSubjectId = " " },
			"algorithm" => evidence with { SigningAlgorithm = "HS256" },
			"integration" => evidence with { IntegrationId = Guid.NewGuid() },
			_ => throw new ArgumentOutOfRangeException(nameof(invalidPart))
		};
		var request = new TokenExchangeAuthorizationRequest(
			CreateAuthenticatedClient(integration),
			evidence,
			"form-platform-runtime",
			[IntegrationPermissionCodes.SubmissionCreate],
			Now);

		var result = new TokenExchangeAuthorizationPolicy().Evaluate(integration, request);

		Assert.Equal(expectedStatus, result.Status);
		Assert.Null(result.Context);
	}

	[Fact]
	public void Token_exchange_request_uses_rfc8693_wire_names_and_values()
	{
		var request = new OAuthTokenExchangeRequest(
			OAuthTokenExchangeValues.GrantType,
			"external-user-token",
			OAuthTokenExchangeValues.AccessTokenType,
			OAuthTokenExchangeValues.AccessTokenType,
			"form-platform-runtime",
			null,
			"form.runtime.access submission.create");
		var json = JsonSerializer.Serialize(request);

		Assert.Contains("\"grant_type\":\"urn:ietf:params:oauth:grant-type:token-exchange\"", json);
		Assert.Contains("\"subject_token\":\"external-user-token\"", json);
		Assert.Contains("\"subject_token_type\":\"urn:ietf:params:oauth:token-type:access_token\"", json);
		Assert.Contains("\"requested_token_type\"", json);
		Assert.Contains("\"audience\":\"form-platform-runtime\"", json);
		Assert.Contains("\"scope\":\"form.runtime.access submission.create\"", json);

		var validator = new OAuthTokenExchangeRequestValidator();
		Assert.Equal(TokenExchangeStatus.Allowed, validator.Validate(request).Status);
		Assert.Equal(
			TokenExchangeStatus.InvalidGrantType,
			validator.Validate(request with { GrantType = "password" }).Status);
		Assert.Equal(
			TokenExchangeStatus.UnsupportedSubjectTokenType,
			validator.Validate(request with { SubjectTokenType = "custom-token" }).Status);
		Assert.Equal(
			TokenExchangeStatus.InvalidRequestedTokenType,
			validator.Validate(request with { RequestedTokenType = "custom-token" }).Status);
		Assert.Equal(
			TokenExchangeStatus.InvalidRequest,
			validator.Validate(request with { Audience = null, Resource = null }).Status);
		Assert.Equal(
			TokenExchangeStatus.InvalidRequest,
			validator.Validate(request with { Resource = "https://resource.example.test/api#fragment" }).Status);
		Assert.Equal(
			TokenExchangeStatus.InvalidRequest,
			validator.Validate(request with { Scope = "invalid\nscope" }).Status);

		var error = new OAuthTokenExchangeErrorMapper().Map(TokenExchangeStatus.InvalidAudience);
		Assert.Equal(OAuthTokenExchangeErrorCodes.InvalidTarget, error.Error);
		Assert.Throws<ArgumentException>(() => new OAuthTokenExchangeResult(null, null));
	}

	[Fact]
	public void Integration_client_authentication_contract_supports_oauth_client_methods()
	{
		var request = new IntegrationClientAuthenticationRequest(
			"integration-client",
			IntegrationClientAuthenticationMethod.PrivateKeyJwt,
			null,
			IntegrationClientAuthenticationValues.JwtBearerAssertionType,
			"signed-client-assertion");
		var json = JsonSerializer.Serialize(request);

		Assert.Contains("\"client_id\":\"integration-client\"", json);
		Assert.Contains("\"client_assertion_type\":\"urn:ietf:params:oauth:client-assertion-type:jwt-bearer\"", json);
		Assert.Contains("\"client_assertion\":\"signed-client-assertion\"", json);
		Assert.DoesNotContain("\"Method\"", json);
	}

	[Fact]
	public void Runtime_policy_allows_public_anonymous_access_and_guards_restricted_access()
	{
		var policy = new IntegrationRuntimeAccessPolicy();
		var anonymous = AnonymousIntegrationRuntimeContext.Instance;
		Assert.True(anonymous.IsAnonymous);
		Assert.Null(anonymous.IntegrationId);
		Assert.Null(anonymous.TenantId);
		Assert.Null(anonymous.ExternalSubjectId);

		Assert.Equal(
			RuntimeIntegrationAccessStatus.Allowed,
			policy.Evaluate(
				RuntimeFormAccessMode.Public,
				anonymous,
				TenantId,
				IntegrationPermissionCodes.SubmissionCreate));
		Assert.Equal(
			RuntimeIntegrationAccessStatus.AuthenticationRequired,
			policy.Evaluate(
				RuntimeFormAccessMode.AuthenticatedIntegration,
				anonymous,
				TenantId,
				IntegrationPermissionCodes.SubmissionCreate));

		var registeredIntegration = CreateIntegrationWithTrust();
		var authenticatedResult = new IntegrationExternalIdentityPolicy().Evaluate(
			registeredIntegration,
			CreateEvidence(registeredIntegration.Id),
			CreateAuthenticatedClient(registeredIntegration),
			"form-platform-runtime",
			IntegrationPermissionCodes.SubmissionCreate,
			Now);
		var authenticated = Assert.IsAssignableFrom<IIntegrationRuntimeContext>(authenticatedResult.Context);
		Assert.Equal(
			RuntimeIntegrationAccessStatus.Allowed,
			policy.Evaluate(
				RuntimeFormAccessMode.AuthenticatedIntegration,
				authenticated,
				TenantId,
				IntegrationPermissionCodes.SubmissionCreate));
		Assert.Equal(
			RuntimeIntegrationAccessStatus.TenantMismatch,
			policy.Evaluate(
				RuntimeFormAccessMode.AuthenticatedIntegration,
				authenticated,
				Guid.NewGuid(),
				IntegrationPermissionCodes.SubmissionCreate));
		Assert.Equal(
			RuntimeIntegrationAccessStatus.PermissionDenied,
			policy.Evaluate(
				RuntimeFormAccessMode.AuthenticatedIntegration,
				authenticated,
				TenantId,
				IntegrationPermissionCodes.SubmissionRead));
		var clientCredentialsContext = new FakeIntegrationRuntimeContext(
			false,
			Guid.NewGuid(),
			TenantId,
			null,
			"https://issuer.example.test",
			IntegrationAuthenticationMethod.ClientCredentials,
			[IntegrationPermissionCodes.SubmissionCreate]);
		Assert.Equal(
			RuntimeIntegrationAccessStatus.ExternalIdentityRequired,
			policy.Evaluate(
				RuntimeFormAccessMode.AuthenticatedIntegration,
				clientCredentialsContext,
				TenantId,
				IntegrationPermissionCodes.SubmissionCreate));
	}

	[Fact]
	public void Integration_modules_do_not_depend_on_identity_or_forms_implementations()
	{
		var domainReferences = typeof(IntegrationAggregate).Assembly.GetReferencedAssemblies();
		var applicationReferences = typeof(IntegrationRegistrationService).Assembly.GetReferencedAssemblies();
		var contractReferences = typeof(IntegrationResponse).Assembly.GetReferencedAssemblies();

		Assert.DoesNotContain(
			domainReferences,
			assembly => assembly.Name!.Contains("EntityFrameworkCore", StringComparison.Ordinal));
		Assert.DoesNotContain(
			domainReferences,
			assembly => assembly.Name!.Contains("Identity", StringComparison.Ordinal));
		Assert.DoesNotContain(
			domainReferences,
			assembly => assembly.Name!.Contains("TenantManagement", StringComparison.Ordinal));
		Assert.DoesNotContain(
			domainReferences,
			assembly => assembly.Name!.Contains("Forms", StringComparison.Ordinal));
		Assert.DoesNotContain(
			applicationReferences,
			assembly => assembly.Name!.Contains("Identity", StringComparison.Ordinal));
		Assert.DoesNotContain(
			applicationReferences,
			assembly => assembly.Name!.Contains("Forms", StringComparison.Ordinal));
		Assert.DoesNotContain(
			applicationReferences,
			assembly => assembly.Name!.Contains("TenantManagement.Domain", StringComparison.Ordinal));
		Assert.DoesNotContain(
			contractReferences,
			assembly => assembly.Name!.Contains("TenantManagement", StringComparison.Ordinal));
		Assert.DoesNotContain(
			contractReferences,
			assembly => assembly.Name!.Contains("Identity", StringComparison.Ordinal));
	}

	private static IntegrationAggregate CreateIntegration()
	{
		return IntegrationAggregate.Create(TenantId, "Connected app", "client-a", Now);
	}

	private static IntegrationAggregate CreateIntegrationWithTrust()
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

	private static AuthenticatedIntegrationClient CreateAuthenticatedClient(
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

	private static TrustedIssuerConfiguration CreateIssuer()
	{
		return TrustedIssuerConfiguration.Create(
			"https://issuer.example.test",
			"form-platform-runtime",
			["RS256"],
			[CreateKey()],
			nowUtc: Now);
	}

	private static TrustedSigningKeyConfiguration CreateKey(string algorithm = "RS256")
	{
		return new TrustedSigningKeyConfiguration("key-1", algorithm, "public-key-material");
	}

	private static ValidatedExternalTokenEvidence CreateEvidence(Guid integrationId)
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

	private sealed class FakeIntegrationRepository : IIntegrationRepository
	{
		public List<IntegrationAggregate> Integrations { get; } = [];
		public List<IntegrationAggregate> AddedIntegrations { get; } = [];
		public int SaveChangesCount { get; private set; }

		public Task<IntegrationAggregate?> FindByIdAsync(Guid integrationId, CancellationToken cancellationToken)
		{
			return Task.FromResult(Integrations.SingleOrDefault(item => item.Id == integrationId));
		}

		public Task<IntegrationAggregate?> FindByIdForTenantAsync(
			Guid integrationId,
			Guid tenantId,
			CancellationToken cancellationToken)
		{
			return Task.FromResult(Integrations
				.Where(item => item.Id == integrationId)
				.Where(item => item.TenantId == tenantId)
				.SingleOrDefault());
		}

		public Task<IReadOnlyList<IntegrationAggregate>> ListByTenantAsync(
			Guid tenantId,
			CancellationToken cancellationToken)
		{
			var integrations = Integrations
				.Where(item => item.TenantId == tenantId)
				.ToArray();
			return Task.FromResult<IReadOnlyList<IntegrationAggregate>>(integrations);
		}

		public Task<IntegrationAggregate?> FindByClientIdentifierAsync(
			string normalizedClientIdentifier,
			CancellationToken cancellationToken)
		{
			return Task.FromResult(Integrations.SingleOrDefault(
				item => item.NormalizedClientIdentifier == normalizedClientIdentifier));
		}

		public Task AddAsync(IntegrationAggregate integration, CancellationToken cancellationToken)
		{
			AddedIntegrations.Add(integration);
			Integrations.Add(integration);
			return Task.CompletedTask;
		}

		public Task SaveChangesAsync(CancellationToken cancellationToken)
		{
			SaveChangesCount++;
			return Task.CompletedTask;
		}
	}

	private sealed class FakeTenantDirectoryReader(TenantAvailabilityStatus status) : ITenantDirectoryReader
	{
		public Task<TenantAvailabilityStatus> ReadAvailabilityAsync(
			Guid tenantId,
			CancellationToken cancellationToken)
		{
			return Task.FromResult(status);
		}
	}

	private sealed class FakeRuntimeAudienceCatalog(params string[] runtimeAudiences)
		: IRuntimeAudienceCatalog
	{
		public IReadOnlySet<string> RuntimeAudiences { get; } = runtimeAudiences
			.ToHashSet(StringComparer.Ordinal);
	}

	private sealed class FakeDirectTrustTokenValidator(
		ValidatedExternalTokenEvidence? evidence) : IDirectTrustTokenValidator
	{
		public IReadOnlyList<TrustedIssuerConfigurationDto> TrustedIssuers { get; private set; } = [];
		public ExternalAccessTokenValidationRequest? Request { get; private set; }

		public Task<ValidatedExternalTokenEvidence?> ValidateAsync(
			ExternalAccessTokenValidationRequest request,
			IReadOnlyList<TrustedIssuerConfigurationDto> trustedIssuers,
			CancellationToken cancellationToken)
		{
			Request = request;
			TrustedIssuers = trustedIssuers;
			return Task.FromResult(evidence);
		}
	}

	private sealed class FixedClock(DateTime utcNow) : IClock
	{
		public DateTime UtcNow
		{
			get
			{
				return utcNow;
			}
		}
	}

	private sealed class FakeIntegrationRuntimeContext : IIntegrationRuntimeContext
	{
		public FakeIntegrationRuntimeContext(
			bool isAnonymous,
			Guid? integrationId,
			Guid? tenantId,
			string? externalSubjectId,
			string? issuer,
			IntegrationAuthenticationMethod? authenticationMethod,
			IReadOnlyList<string> grantedScopes)
		{
			IsAnonymous = isAnonymous;
			IntegrationId = integrationId;
			TenantId = tenantId;
			ExternalSubjectId = externalSubjectId;
			Issuer = issuer;
			AuthenticationMethod = authenticationMethod;
			GrantedScopes = grantedScopes;
		}

		public bool IsAnonymous { get; }
		public Guid? IntegrationId { get; }
		public Guid? TenantId { get; }
		public string? ExternalSubjectId { get; }
		public string? Issuer { get; }
		public IntegrationAuthenticationMethod? AuthenticationMethod { get; }
		public IReadOnlyList<string> GrantedScopes { get; }
		public DateTime? AuthenticatedAtUtc { get; }
	}
}
