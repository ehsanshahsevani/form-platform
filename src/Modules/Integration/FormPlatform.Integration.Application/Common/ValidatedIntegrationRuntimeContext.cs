using FormPlatform.Integration.Contracts.ExternalIdentities;
using FormPlatform.Integration.Contracts.Integrations;

namespace FormPlatform.Integration.Application.Common;

internal sealed class ValidatedIntegrationRuntimeContext : IIntegrationRuntimeContext
{
	public ValidatedIntegrationRuntimeContext(
		Guid integrationId,
		Guid tenantId,
		string externalSubjectId,
		string issuer,
		IntegrationAuthenticationMethod authenticationMethod,
		IEnumerable<string> grantedScopes,
		DateTime authenticatedAtUtc)
	{
		if (integrationId == Guid.Empty)
		{
			throw new ArgumentException("Integration ID must be non-empty.", nameof(integrationId));
		}

		if (tenantId == Guid.Empty)
		{
			throw new ArgumentException("Tenant ID must be non-empty.", nameof(tenantId));
		}

		ArgumentException.ThrowIfNullOrWhiteSpace(externalSubjectId);
		ArgumentException.ThrowIfNullOrWhiteSpace(issuer);
		ArgumentNullException.ThrowIfNull(grantedScopes);

		if (authenticationMethod == IntegrationAuthenticationMethod.ClientCredentials)
		{
			throw new ArgumentException(
				"Client Credentials cannot identify an external respondent.",
				nameof(authenticationMethod));
		}

		if (Enum.IsDefined(authenticationMethod) == false)
		{
			throw new ArgumentOutOfRangeException(nameof(authenticationMethod));
		}

		IntegrationId = integrationId;
		TenantId = tenantId;
		ExternalSubjectId = externalSubjectId;
		Issuer = issuer;
		AuthenticationMethod = authenticationMethod;
		AuthenticatedAtUtc = authenticatedAtUtc;
		GrantedScopes = Array.AsReadOnly(grantedScopes
			.Where(scope => string.IsNullOrWhiteSpace(scope) == false)
			.Select(scope => scope.Trim())
			.Distinct(StringComparer.Ordinal)
			.ToArray());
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
