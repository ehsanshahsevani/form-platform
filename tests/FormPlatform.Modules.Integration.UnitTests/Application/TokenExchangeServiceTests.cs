using FormPlatform.Application.Abstractions;
using FormPlatform.Integration.Application.Integrations;
using FormPlatform.Integration.Application.TokenExchange;
using Microsoft.Extensions.Logging.Abstractions;
using FormPlatform.Integration.Contracts.ExternalIdentities;
using FormPlatform.Integration.Contracts.Integrations;
using FormPlatform.Integration.Contracts.TokenExchange;
using FormPlatform.Integration.Domain.Integrations;
using FormPlatform.Integration.Domain.Security;
using Xunit;

using IntegrationAggregate = FormPlatform.Integration.Domain.Integrations.Integration;

namespace FormPlatform.Modules.Integration.UnitTests;

public sealed class TokenExchangeServiceTests
{
	private static readonly DateTime Now = new(2026, 1, 1, 0, 0, 0, DateTimeKind.Utc);
	private const string Resource = "https://forms.example.test/runtime";

	[Fact]
	public async Task Registered_resource_is_used_as_the_issued_token_audience()
	{
		var fixture = CreateFixture();
		var request = CreateRequest() with { Audience = null, Resource = Resource };

		var result = await fixture.Service.ExchangeAsync(
			fixture.Client,
			request,
			CancellationToken.None);

		Assert.Null(result.Error);
		Assert.NotNull(fixture.TokenIssuer.LastRequest);
		Assert.Equal(Resource, fixture.TokenIssuer.LastRequest.Authorization.Audience);
	}

	[Fact]
	public async Task Unregistered_resource_is_rejected_without_issuing_a_token()
	{
		var fixture = CreateFixture();
		var request = CreateRequest() with
		{
			Audience = null,
			Resource = "https://unregistered.example.test/runtime"
		};

		var result = await fixture.Service.ExchangeAsync(
			fixture.Client,
			request,
			CancellationToken.None);

		Assert.Equal(OAuthTokenExchangeErrorCodes.InvalidTarget, result.Error?.Error);
		Assert.Null(fixture.TokenIssuer.LastRequest);
	}

	[Fact]
	public async Task Audience_and_resource_must_match_when_both_are_supplied()
	{
		var fixture = CreateFixture();
		var request = CreateRequest() with { Resource = "https://another.example.test/runtime" };

		var result = await fixture.Service.ExchangeAsync(
			fixture.Client,
			request,
			CancellationToken.None);

		Assert.Equal(OAuthTokenExchangeErrorCodes.InvalidTarget, result.Error?.Error);
		Assert.Null(fixture.TokenIssuer.LastRequest);
	}

	private static Fixture CreateFixture()
	{
		var integration = IntegrationAggregate.Create(Guid.NewGuid(), "Forms integration", "forms-client", Now);
		integration.GrantPermission(IntegrationPermission.SubmissionCreate, Now);
		integration.AllowClientAuthenticationMethod(IntegrationClientAuthenticationMethods.ClientSecretBasic, Now);
		integration.RegisterAudience(Resource, Now);
		integration.RegisterTrustedIssuer(
			TrustedIssuerConfiguration.Create(
				"https://issuer.example.test",
				"external-api",
				["RS256"],
				[new TrustedSigningKeyConfiguration("key-1", "RS256", "public-key-material")],
				nowUtc: Now),
			Now);
		integration.EnableTokenExchange(Now);

		var repository = new FakeIntegrationRepository(integration);
		var client = new AuthenticatedIntegrationClient(
			integration.Id,
			integration.TenantId,
			new HashSet<string>(StringComparer.Ordinal)
			{
				IntegrationPermissionCodes.SubmissionCreate
			});
		var tokenIssuer = new FakeFormPlatformAccessTokenIssuer();
		var subjectTokens = new FakeSubjectTokenValidator(CreateEvidence(integration.Id));
		var service = new TokenExchangeService(
			repository,
			subjectTokens,
			new OAuthTokenExchangeRequestValidator(),
			new TokenExchangeAuthorizationPolicy(),
			tokenIssuer,
			new OAuthTokenExchangeErrorMapper(),
			new FixedClock(Now),
			NullLogger<TokenExchangeService>.Instance);

		return new Fixture(service, client, tokenIssuer);
	}

	private static OAuthTokenExchangeRequest CreateRequest()
	{
		return new OAuthTokenExchangeRequest(
			OAuthTokenExchangeValues.GrantType,
			"signed-external-access-token",
			OAuthTokenExchangeValues.AccessTokenType,
			OAuthTokenExchangeValues.AccessTokenType,
			Resource,
			null,
			IntegrationPermissionCodes.SubmissionCreate);
	}

	private static ValidatedExternalTokenEvidence CreateEvidence(Guid integrationId)
	{
		return new ValidatedExternalTokenEvidence(
			integrationId,
			"https://issuer.example.test",
			["external-api", Resource],
			"RS256",
			"key-1",
			true,
			Now.AddMinutes(5),
			null,
			Now.AddMinutes(-1),
			"external_respondent",
			"subject-1",
			[IntegrationPermissionCodes.SubmissionCreate],
			IntegrationAuthenticationMethod.SignedExternalAssertion,
			"at+jwt",
			"external-client",
			"token-1");
	}

	private sealed record Fixture(
		TokenExchangeService Service,
		AuthenticatedIntegrationClient Client,
		FakeFormPlatformAccessTokenIssuer TokenIssuer);

	private sealed class FakeIntegrationRepository(IntegrationAggregate integration) : IIntegrationRepository
	{
		public Task<IntegrationAggregate?> FindByIdAsync(Guid integrationId, CancellationToken cancellationToken)
		{
			return Task.FromResult(integration.Id == integrationId ? integration : null);
		}

		public Task<IntegrationAggregate?> FindByIdForTenantAsync(
			Guid integrationId,
			Guid tenantId,
			CancellationToken cancellationToken)
		{
			return Task.FromResult(
				integration.Id == integrationId && integration.TenantId == tenantId
					? integration
					: null);
		}

		public Task<IReadOnlyList<IntegrationAggregate>> ListByTenantAsync(
			Guid tenantId,
			CancellationToken cancellationToken)
		{
			IReadOnlyList<IntegrationAggregate> result = integration.TenantId == tenantId
				? [integration]
				: [];
			return Task.FromResult(result);
		}

		public Task<IntegrationAggregate?> FindByClientIdentifierAsync(
			string normalizedClientIdentifier,
			CancellationToken cancellationToken)
		{
			return Task.FromResult(
				integration.NormalizedClientIdentifier == normalizedClientIdentifier
					? integration
					: null);
		}

		public Task AddAsync(IntegrationAggregate value, CancellationToken cancellationToken)
		{
			return Task.CompletedTask;
		}

		public Task SaveChangesAsync(CancellationToken cancellationToken)
		{
			return Task.CompletedTask;
		}
	}

	private sealed class FakeSubjectTokenValidator(ValidatedExternalTokenEvidence evidence) : IExternalSubjectTokenValidator
	{
		public Task<ValidatedExternalTokenEvidence?> ValidateAsync(
			SubjectTokenValidationRequest request,
			IReadOnlyList<TrustedIssuerConfigurationDto> trustedProviders,
			CancellationToken cancellationToken)
		{
			return Task.FromResult<ValidatedExternalTokenEvidence?>(evidence);
		}
	}

	private sealed class FakeFormPlatformAccessTokenIssuer : IFormPlatformAccessTokenIssuer
	{
		public AccessTokenIssueRequest? LastRequest { get; private set; }

		public Task<AccessTokenIssueResult> IssueAsync(
			AccessTokenIssueRequest request,
			CancellationToken cancellationToken)
		{
			LastRequest = request;
			return Task.FromResult(new AccessTokenIssueResult("issued-token", "Bearer", request.ExpiresAtUtc));
		}
	}

	private sealed class FixedClock(DateTime utcNow) : IClock
	{
		public DateTime UtcNow { get; } = utcNow;
	}
}
