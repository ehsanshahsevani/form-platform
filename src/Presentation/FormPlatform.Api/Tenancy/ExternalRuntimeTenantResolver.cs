using System.Security.Claims;
using FormPlatform.Application.Abstractions.Tenancy;
using FormPlatform.Integration.Application.Integrations;
using FormPlatform.Integration.Contracts.ExternalIdentities;
using FormPlatform.Integration.Contracts.Integrations;
using FormPlatform.Integration.Domain.Identities;
using FormPlatform.Integration.Domain.Integrations;
using FormPlatform.TenantManagement.Contracts.Memberships;

namespace FormPlatform.Api.Tenancy;

internal sealed class ExternalRuntimeTenantResolver(
	IIntegrationRepository integrations,
	ITenantDirectoryReader tenants) 
{
	public async Task<TenantResolutionResult> ResolveAsync(
		ClaimsPrincipal principal,
		CancellationToken cancellationToken)
	{
		var tenantId = ReadGuidClaim(principal, "tenant_id");
		var integrationId = ReadGuidClaim(principal, "integration_id");
		var externalSubjectId = principal.FindFirst("sub")?.Value;
		var externalIssuer = principal.FindFirst("external_issuer")?.Value;
		var clientIdentifier = principal.FindFirst("client_id")?.Value;
		var authenticationMethod = principal.FindFirst("auth_method")?.Value;
		var tokenPurpose = principal.FindFirst("token_purpose")?.Value;
		var scopes = (principal.FindFirst("scope")?.Value ?? string.Empty)
			.Split(' ', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
			.ToHashSet(StringComparer.Ordinal);

		if (principal.Identity?.IsAuthenticated != true
			|| tenantId is null
			|| integrationId is null
			|| string.IsNullOrWhiteSpace(externalSubjectId) == true
			|| string.IsNullOrWhiteSpace(externalIssuer) == true
			|| string.IsNullOrWhiteSpace(clientIdentifier) == true
			|| Enum.TryParse<IntegrationAuthenticationMethod>(authenticationMethod, out var parsedAuthenticationMethod) == false
			|| (parsedAuthenticationMethod != IntegrationAuthenticationMethod.TokenExchange
				&& parsedAuthenticationMethod != IntegrationAuthenticationMethod.DirectTrust)
			|| tokenPurpose != "external_respondent"
			|| scopes.Count == 0)
		{
			return TenantResolutionResult.Failure(TenantResolutionFailureReason.UserNotMember);
		}

		var integration = await integrations.FindByIdAsync(integrationId.Value, cancellationToken);
		if (integration is null
			|| integration.Status != IntegrationStatus.Active
			|| integration.TenantId != tenantId.Value
			|| string.Equals(integration.ClientIdentifier, clientIdentifier, StringComparison.Ordinal) == false
			|| IsAuthenticationMethodEnabled(integration, parsedAuthenticationMethod) == false)
		{
			return TenantResolutionResult.Failure(TenantResolutionFailureReason.UserNotMember);
		}

		var issuerIsActive = integration.TrustedIssuers
			.Where(issuer => issuer.Status == TrustedIssuerStatus.Active)
			.Any(issuer => string.Equals(issuer.Issuer, externalIssuer, StringComparison.Ordinal));
		if (issuerIsActive == false)
		{
			return TenantResolutionResult.Failure(TenantResolutionFailureReason.UserNotMember);
		}

		var currentPermissions = integration.Permissions
			.Select(ReadPermissionCode)
			.Where(permission => string.IsNullOrWhiteSpace(permission) == false)
			.ToHashSet(StringComparer.Ordinal);
		if (scopes.Any(scope => currentPermissions.Contains(scope) == false) == true)
		{
			return TenantResolutionResult.Failure(TenantResolutionFailureReason.UserNotMember);
		}

		var tenantAvailability = await tenants.ReadAvailabilityAsync(tenantId.Value, cancellationToken);
		if (tenantAvailability != TenantAvailabilityStatus.Active)
		{
			return TenantResolutionResult.Failure(TenantResolutionFailureReason.TenantInactive);
		}

		return TenantResolutionResult.Success(
			tenantId.Value,
			null,
			TenantResolutionSource.AuthenticatedIntegration);
	}

	private static Guid? ReadGuidClaim(ClaimsPrincipal principal, string claimType)
	{
		var claimValue = principal.FindFirst(claimType)?.Value;
		if (Guid.TryParse(claimValue, out var value) == false || value == Guid.Empty)
		{
			return null;
		}

		return value;
	}

	private static string ReadPermissionCode(IntegrationPermission permission)
	{
		return permission switch
		{
			IntegrationPermission.FormMetadataRead => IntegrationPermissionCodes.FormMetadataRead,
			IntegrationPermission.FormRuntimeAccess => IntegrationPermissionCodes.FormRuntimeAccess,
			IntegrationPermission.SubmissionCreate => IntegrationPermissionCodes.SubmissionCreate,
			IntegrationPermission.SubmissionRead => IntegrationPermissionCodes.SubmissionRead,
			_ => string.Empty
		};
	}

	private static bool IsAuthenticationMethodEnabled(
		FormPlatform.Integration.Domain.Integrations.Integration integration,
		IntegrationAuthenticationMethod authenticationMethod)
	{
		if (authenticationMethod == IntegrationAuthenticationMethod.TokenExchange)
		{
			return integration.TokenExchangeEnabled;
		}

		if (authenticationMethod == IntegrationAuthenticationMethod.DirectTrust)
		{
			return integration.DirectTrustEnabled;
		}

		return false;
	}
}
