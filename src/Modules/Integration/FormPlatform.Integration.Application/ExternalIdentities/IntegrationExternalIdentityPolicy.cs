using FormPlatform.Integration.Application.Common;
using FormPlatform.Integration.Contracts.ExternalIdentities;
using FormPlatform.Integration.Contracts.Integrations;
using FormPlatform.Integration.Contracts.TokenExchange;
using FormPlatform.Integration.Domain.Identities;
using FormPlatform.Integration.Domain.Integrations;
using IntegrationAggregate = FormPlatform.Integration.Domain.Integrations.Integration;

namespace FormPlatform.Integration.Application.ExternalIdentities;

public sealed class IntegrationExternalIdentityPolicy
{
	public ExternalIdentityResolutionResult Evaluate(
		IntegrationAggregate integration,
		ValidatedExternalTokenEvidence evidence,
		AuthenticatedIntegrationClient authenticatedClient,
		string requiredAudience,
		string requiredPermission,
		DateTime nowUtc)
	{
		ArgumentNullException.ThrowIfNull(integration);
		ArgumentNullException.ThrowIfNull(evidence);
		ArgumentNullException.ThrowIfNull(authenticatedClient);

		if (integration.Status != IntegrationStatus.Active)
		{
			return Reject(ExternalAssertionValidationStatus.IntegrationInactive);
		}

		if (integration.DirectTrustEnabled == false)
		{
			return Reject(ExternalAssertionValidationStatus.DirectTrustDisabled);
		}

		if (TryReadPermission(requiredPermission, out var permission) == false
			|| integration.Permissions.Contains(permission) == false
			|| authenticatedClient.Permissions is null
			|| authenticatedClient.Permissions.Contains(requiredPermission) == false)
		{
			return Reject(ExternalAssertionValidationStatus.PermissionDenied);
		}

		if (evidence.IntegrationId != integration.Id
			|| authenticatedClient.IntegrationId != integration.Id
			|| authenticatedClient.TenantId != integration.TenantId)
		{
			return Reject(ExternalAssertionValidationStatus.IntegrationMismatch);
		}

		if (evidence.ExternalTenantId.HasValue == true
			&& evidence.ExternalTenantId.Value != integration.TenantId)
		{
			return Reject(ExternalAssertionValidationStatus.IntegrationMismatch);
		}

		if (evidence.AuthenticationMethod == IntegrationAuthenticationMethod.ClientCredentials)
		{
			return Reject(ExternalAssertionValidationStatus.ClientCredentialsCannotAuthenticateRespondent);
		}

		if (evidence.AuthenticationMethod != IntegrationAuthenticationMethod.SignedExternalAssertion)
		{
			return Reject(ExternalAssertionValidationStatus.InvalidAuthenticationMethod);
		}

		if (string.Equals(evidence.TokenPurpose, "external_respondent", StringComparison.Ordinal) == false)
		{
			return Reject(ExternalAssertionValidationStatus.InvalidTokenPurpose);
		}

		if (Enum.IsDefined(evidence.AuthenticationMethod) == false)
		{
			return Reject(ExternalAssertionValidationStatus.InvalidAuthenticationMethod);
		}

		var issuer = integration.TrustedIssuers.SingleOrDefault(
			item => string.Equals(item.Issuer, evidence.Issuer, StringComparison.Ordinal));
		if (issuer is null)
		{
			return Reject(ExternalAssertionValidationStatus.UntrustedIssuer);
		}

		if (issuer.Status != TrustedIssuerStatus.Active)
		{
			return Reject(ExternalAssertionValidationStatus.UntrustedIssuer);
		}

		if (string.IsNullOrWhiteSpace(requiredAudience) == true
			|| evidence.Audiences is null
			|| evidence.Audiences.Any(audience => issuer.ExpectedAudiences.Contains(audience, StringComparer.Ordinal)) == false
			|| integration.AllowedAudiences.Contains(requiredAudience) == false
			|| evidence.Audiences.Contains(requiredAudience, StringComparer.Ordinal) == false)
		{
			return Reject(ExternalAssertionValidationStatus.InvalidAudience);
		}

		if (evidence.ExpiresAtUtc <= nowUtc)
		{
			return Reject(ExternalAssertionValidationStatus.Expired);
		}

		if (evidence.NotBeforeUtc > nowUtc)
		{
			return Reject(ExternalAssertionValidationStatus.NotYetValid);
		}

		if (evidence.IssuedAtUtc > nowUtc)
		{
			return Reject(ExternalAssertionValidationStatus.InvalidIssuedAt);
		}

		if (evidence.IssuedAtUtc is null)
		{
			return Reject(ExternalAssertionValidationStatus.InvalidIssuedAt);
		}

		if (evidence.SignatureValid == false)
		{
			return Reject(ExternalAssertionValidationStatus.InvalidSignature);
		}

		if (issuer.AllowedAlgorithms.Contains(evidence.SigningAlgorithm, StringComparer.Ordinal) == false)
		{
			return Reject(ExternalAssertionValidationStatus.UnsupportedAlgorithm);
		}

		var signingKey = issuer.TrustedSigningKeys.SingleOrDefault(
			key => string.IsNullOrWhiteSpace(evidence.SigningKeyId) == true
				? evidence.SigningAlgorithm == "HS256"
					&& issuer.TrustedSigningKeys.Count(candidate => candidate.Algorithm == "HS256") == 1
					&& key.Algorithm == "HS256"
				: string.Equals(key.KeyId, evidence.SigningKeyId, StringComparison.Ordinal));
		if (signingKey is null
			&& string.IsNullOrWhiteSpace(issuer.MetadataAddress) == true
			&& string.IsNullOrWhiteSpace(issuer.JwksUri) == true)
		{
			return Reject(ExternalAssertionValidationStatus.UntrustedSigningKey);
		}

		if (signingKey is not null
			&& string.Equals(signingKey.Algorithm, evidence.SigningAlgorithm, StringComparison.Ordinal) == false)
		{
			return Reject(ExternalAssertionValidationStatus.UnsupportedAlgorithm);
		}

		if (evidence.TokenType != "at+jwt"
			&& evidence.TokenType != "application/at+jwt")
		{
			return Reject(ExternalAssertionValidationStatus.InvalidTokenType);
		}

		if (string.IsNullOrWhiteSpace(evidence.ClientIdentifier) == true
			|| string.IsNullOrWhiteSpace(evidence.TokenId) == true)
		{
			return Reject(ExternalAssertionValidationStatus.InvalidTokenClaims);
		}

		if (string.IsNullOrWhiteSpace(evidence.ExternalSubjectId))
		{
			return Reject(ExternalAssertionValidationStatus.ExternalSubjectRequired);
		}

		if (evidence.Scopes is null
			|| evidence.Scopes.Contains(requiredPermission, StringComparer.Ordinal) == false)
		{
			return Reject(ExternalAssertionValidationStatus.ScopeDenied);
		}

		var context = new ValidatedIntegrationRuntimeContext(
			integration.Id,
			integration.TenantId,
			evidence.ExternalSubjectId,
			evidence.Issuer,
			IntegrationAuthenticationMethod.DirectTrust,
			[requiredPermission],
			nowUtc);

		return new ExternalIdentityResolutionResult(
			ExternalAssertionValidationStatus.Valid,
			context,
			evidence);
	}

	private static ExternalIdentityResolutionResult Reject(ExternalAssertionValidationStatus status)
	{
		return new ExternalIdentityResolutionResult(status, null);
	}

	private static bool TryReadPermission(
		string permissionCode,
		out IntegrationPermission permission)
	{
		permission = permissionCode switch
		{
			IntegrationPermissionCodes.FormMetadataRead => IntegrationPermission.FormMetadataRead,
			IntegrationPermissionCodes.FormRuntimeAccess => IntegrationPermission.FormRuntimeAccess,
			IntegrationPermissionCodes.SubmissionCreate => IntegrationPermission.SubmissionCreate,
			IntegrationPermissionCodes.SubmissionRead => IntegrationPermission.SubmissionRead,
			IntegrationPermissionCodes.TenantFormManagement => IntegrationPermission.TenantFormManagement,
			IntegrationPermissionCodes.PlatformFormManagement => IntegrationPermission.PlatformFormManagement,
			IntegrationPermissionCodes.PlatformAdminProvisioning => IntegrationPermission.PlatformAdminProvisioning,
			IntegrationPermissionCodes.TenantAdminProvisioning => IntegrationPermission.TenantAdminProvisioning,
			_ => (IntegrationPermission)0
		};

		return Enum.IsDefined(permission);
	}
}
