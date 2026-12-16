using System.Security.Cryptography;
using System.Text;
using FormPlatform.Application.Abstractions;
using FormPlatform.Integration.Application.Integrations;
using FormPlatform.Integration.Contracts.Integrations;
using FormPlatform.Integration.Contracts.TokenExchange;
using FormPlatform.Integration.Domain.Integrations;

namespace FormPlatform.Integration.Infrastructure.Services;

internal sealed class IntegrationClientAuthenticator(
	IIntegrationRepository integrations,
	IntegrationSecretFactory secretFactory,
	IClock clock) : IIntegrationClientAuthenticator
{
	public async Task<IntegrationClientAuthenticationResult> AuthenticateAsync(
		IntegrationClientAuthenticationRequest request,
		CancellationToken cancellationToken)
	{
		if (request is null
			|| string.IsNullOrWhiteSpace(request.ClientIdentifier) == true
			|| string.IsNullOrWhiteSpace(request.ClientSecret) == true)
		{
			return Failure(IntegrationClientAuthenticationStatus.InvalidCredentials);
		}

		var integration = await integrations.FindByClientIdentifierAsync(
			request.ClientIdentifier.Trim().ToUpperInvariant(),
			cancellationToken);
		if (integration is null)
		{
			return Failure(IntegrationClientAuthenticationStatus.InvalidCredentials);
		}

		if (integration.Status != IntegrationStatus.Active)
		{
			return Failure(integration.Status == IntegrationStatus.Revoked
				? IntegrationClientAuthenticationStatus.IntegrationRevoked
				: IntegrationClientAuthenticationStatus.IntegrationDisabled);
		}

		var method = request.Method switch
		{
			IntegrationClientAuthenticationMethod.ClientSecretBasic => IntegrationClientAuthenticationMethods.ClientSecretBasic,
			IntegrationClientAuthenticationMethod.ClientSecretPost => IntegrationClientAuthenticationMethods.ClientSecretPost,
			_ => string.Empty
		};
		if (string.IsNullOrWhiteSpace(method) == true
			|| integration.AllowedClientAuthenticationMethods.Contains(method) == false)
		{
			return Failure(IntegrationClientAuthenticationStatus.InvalidCredentials);
		}

		var providedHash = secretFactory.Hash(request.ClientSecret);
		var hashMatched = false;
		foreach (var credential in integration.ClientSecrets)
		{
			var storedHashBytes = Encoding.ASCII.GetBytes(credential.SecretHash);
			var providedHashBytes = Encoding.ASCII.GetBytes(providedHash);
			var matches = storedHashBytes.Length == providedHashBytes.Length
				&& CryptographicOperations.FixedTimeEquals(storedHashBytes, providedHashBytes);
			var isUsable = credential.RevokedAtUtc is null
				&& (credential.ExpiresAtUtc is null || credential.ExpiresAtUtc > clock.UtcNow);
			hashMatched |= matches && isUsable;
		}

		if (hashMatched == false)
		{
			return Failure(IntegrationClientAuthenticationStatus.InvalidCredentials);
		}

		var permissions = integration.Permissions
			.Select(MapPermission)
			.OfType<string>()
			.ToHashSet(StringComparer.Ordinal);
		var client = new AuthenticatedIntegrationClient(integration.Id, integration.TenantId, permissions);
		return new IntegrationClientAuthenticationResult(IntegrationClientAuthenticationStatus.Authenticated, client);
	}

	private static IntegrationClientAuthenticationResult Failure(IntegrationClientAuthenticationStatus status)
	{
		return new IntegrationClientAuthenticationResult(status, null);
	}

	private static string? MapPermission(IntegrationPermission permission)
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
			_ => null
		};
	}
}
