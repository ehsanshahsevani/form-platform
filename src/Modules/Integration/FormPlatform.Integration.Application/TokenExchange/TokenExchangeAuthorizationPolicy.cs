using FormPlatform.Integration.Application.Common;
using FormPlatform.Integration.Contracts.ExternalIdentities;
using FormPlatform.Integration.Contracts.Integrations;
using FormPlatform.Integration.Contracts.TokenExchange;
using FormPlatform.Integration.Domain.Identities;
using FormPlatform.Integration.Domain.Integrations;
using IntegrationAggregate = FormPlatform.Integration.Domain.Integrations.Integration;

namespace FormPlatform.Integration.Application.TokenExchange;

public sealed class TokenExchangeAuthorizationPolicy : ITokenExchangeAuthorizationPolicy
{
	public TokenExchangeAuthorizationResult Evaluate(
		IntegrationAggregate integration,
		TokenExchangeAuthorizationRequest request)
	{
		ArgumentNullException.ThrowIfNull(integration);
		ArgumentNullException.ThrowIfNull(request);
		ArgumentNullException.ThrowIfNull(request.Client);
		ArgumentNullException.ThrowIfNull(request.SubjectEvidence);

		if (integration.Status != IntegrationStatus.Active)
		{
			return Reject(TokenExchangeStatus.IntegrationInactive);
		}

		if (request.Client.IntegrationId != integration.Id
			|| request.Client.TenantId != integration.TenantId)
		{
			return Reject(TokenExchangeStatus.IntegrationMismatch);
		}

		if (integration.TokenExchangeEnabled == false)
		{
			return Reject(TokenExchangeStatus.TokenExchangeDisabled);
		}

		var evidence = request.SubjectEvidence;
		var trustedIssuer = integration.TrustedIssuers.SingleOrDefault(
			issuer => string.Equals(issuer.Issuer, evidence.Issuer, StringComparison.Ordinal));
		if (trustedIssuer is null || trustedIssuer.Status != TrustedIssuerStatus.Active)
		{
			return Reject(TokenExchangeStatus.InvalidSubjectToken);
		}

		if (evidence.IntegrationId != integration.Id
			|| evidence.AuthenticationMethod != IntegrationAuthenticationMethod.SignedExternalAssertion
			|| string.Equals(evidence.TokenPurpose, "external_respondent", StringComparison.Ordinal) == false)
		{
			return Reject(TokenExchangeStatus.InvalidSubjectToken);
		}

		if (evidence.SignatureValid == false
			|| string.IsNullOrWhiteSpace(evidence.ExternalSubjectId) == true
			|| evidence.ExpiresAtUtc <= request.NowUtc
			|| evidence.NotBeforeUtc > request.NowUtc
			|| evidence.IssuedAtUtc > request.NowUtc)
		{
			return Reject(TokenExchangeStatus.InvalidSubjectToken);
		}

		if (evidence.Audiences is null
			|| evidence.Audiences.Any(
			trustedAudience => trustedIssuer.ExpectedAudiences.Contains(trustedAudience, StringComparer.Ordinal)) == false)
		{
			return Reject(TokenExchangeStatus.InvalidSubjectToken);
		}

		if (trustedIssuer.AllowedAlgorithms.Contains(evidence.SigningAlgorithm, StringComparer.Ordinal) == false)
		{
			return Reject(TokenExchangeStatus.InvalidSubjectToken);
		}

		var signingKey = trustedIssuer.TrustedSigningKeys.SingleOrDefault(
			key => string.Equals(key.KeyId, evidence.SigningKeyId, StringComparison.Ordinal));
		if (signingKey is null
			&& string.IsNullOrWhiteSpace(trustedIssuer.MetadataAddress) == true
			&& string.IsNullOrWhiteSpace(trustedIssuer.JwksUri) == true)
		{
			return Reject(TokenExchangeStatus.InvalidSubjectToken);
		}

		if (signingKey is not null
			&& string.Equals(signingKey.Algorithm, evidence.SigningAlgorithm, StringComparison.Ordinal) == false)
		{
			return Reject(TokenExchangeStatus.InvalidSubjectToken);
		}

		if (string.IsNullOrWhiteSpace(request.Audience) == true
			|| request.Client.Permissions is null
			|| evidence.Scopes is null
			|| request.RequestedScopes is null)
		{
			return Reject(TokenExchangeStatus.InvalidRequest);
		}

		if (integration.AllowedAudiences.Contains(request.Audience) == false)
		{
			return Reject(TokenExchangeStatus.InvalidAudience);
		}

		var authorizedScopes = ResolveAuthorizedScopes(
			integration,
			request.Client,
			evidence.Scopes,
			request.RequestedScopes);
		if (authorizedScopes.Count == 0)
		{
			return Reject(TokenExchangeStatus.NoAuthorizedScopes);
		}

		var context = new ValidatedIntegrationRuntimeContext(
			integration.Id,
			integration.TenantId,
			evidence.ExternalSubjectId,
			evidence.Issuer,
			IntegrationAuthenticationMethod.TokenExchange,
			authorizedScopes,
			request.NowUtc);

		return new TokenExchangeAuthorizationResult(
			TokenExchangeStatus.Allowed,
			context,
			request.Audience,
			Array.AsReadOnly(authorizedScopes.ToArray()));
	}

	private static IReadOnlyList<string> ResolveAuthorizedScopes(
		IntegrationAggregate integration,
		AuthenticatedIntegrationClient client,
		IReadOnlyList<string> subjectScopes,
		IReadOnlyList<string> requestedScopes)
	{
		var grantedScopes = integration.Permissions
			.Select(ReadPermissionCode)
			.Where(scope => string.IsNullOrWhiteSpace(scope) == false)
			.ToHashSet(StringComparer.Ordinal);

		return requestedScopes
			.Where(scope => grantedScopes.Contains(scope) == true)
			.Where(scope => client.Permissions.Contains(scope) == true)
			.Where(scope => subjectScopes.Contains(scope, StringComparer.Ordinal) == true)
			.Distinct(StringComparer.Ordinal)
			.ToArray();
	}

	private static string ReadPermissionCode(IntegrationPermission permission)
	{
		return permission switch
		{
			IntegrationPermission.FormMetadataRead => IntegrationPermissionCodes.FormMetadataRead,
			IntegrationPermission.FormRuntimeAccess => IntegrationPermissionCodes.FormRuntimeAccess,
			IntegrationPermission.SubmissionCreate => IntegrationPermissionCodes.SubmissionCreate,
			IntegrationPermission.SubmissionRead => IntegrationPermissionCodes.SubmissionRead,
			IntegrationPermission.TenantFormManagement => IntegrationPermissionCodes.TenantFormManagement,
			IntegrationPermission.PlatformFormManagement => IntegrationPermissionCodes.PlatformFormManagement,
			IntegrationPermission.PlatformAdminProvisioning => IntegrationPermissionCodes.PlatformAdminProvisioning,
			IntegrationPermission.TenantAdminProvisioning => IntegrationPermissionCodes.TenantAdminProvisioning,
			_ => string.Empty
		};
	}

	private static TokenExchangeAuthorizationResult Reject(TokenExchangeStatus status)
	{
		return new TokenExchangeAuthorizationResult(status, null, null, Array.Empty<string>());
	}
}
