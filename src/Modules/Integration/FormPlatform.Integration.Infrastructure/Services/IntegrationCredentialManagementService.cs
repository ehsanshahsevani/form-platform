using FormPlatform.Application.Abstractions;
using FormPlatform.Integration.Application.Integrations;
using FormPlatform.Integration.Contracts.Integrations;
using FormPlatform.Integration.Contracts.TokenExchange;
using FormPlatform.Integration.Domain.Integrations;
using IntegrationAggregate = FormPlatform.Integration.Domain.Integrations.Integration;

namespace FormPlatform.Integration.Infrastructure.Services;

internal sealed class IntegrationCredentialManagementService(
	IIntegrationRepository integrations,
	IntegrationSecretFactory secrets,
	IClock clock) : IIntegrationCredentialManagementService
{
	public async Task<Result<IntegrationCredentialIssue>> IssueAsync(
		Guid tenantId,
		Guid integrationId,
		DateTime? expiresAtUtc,
		CancellationToken cancellationToken)
	{
		var integration = await integrations.FindByIdForTenantAsync(
			integrationId,
			tenantId,
			cancellationToken);
		if (integration is null)
		{
			return NotFoundIssue();
		}

		var issued = CreateSecret(integration, expiresAtUtc);
		if (issued is null)
		{
			return InvalidIssue();
		}

		await integrations.SaveChangesAsync(cancellationToken);
		return Result<IntegrationCredentialIssue>.Success(issued);
	}

	public async Task<Result<IntegrationCredentialIssue>> RotateAsync(
		Guid tenantId,
		Guid integrationId,
		Guid credentialId,
		DateTime? expiresAtUtc,
		CancellationToken cancellationToken)
	{
		var integration = await integrations.FindByIdForTenantAsync(
			integrationId,
			tenantId,
			cancellationToken);
		if (integration is null)
		{
			return NotFoundIssue();
		}

		var currentCredential = integration.ClientSecrets
			.SingleOrDefault(credential => credential.Id == credentialId);
		if (currentCredential is null || currentCredential.RevokedAtUtc is not null)
		{
			return NotFoundIssue();
		}

		var issued = CreateSecret(integration, expiresAtUtc);
		if (issued is null)
		{
			return InvalidIssue();
		}

		integration.RevokeClientSecret(currentCredential.Id, clock.UtcNow);
		await integrations.SaveChangesAsync(cancellationToken);
		return Result<IntegrationCredentialIssue>.Success(issued);
	}

	public async Task<Result> RevokeAsync(
		Guid tenantId,
		Guid integrationId,
		Guid credentialId,
		CancellationToken cancellationToken)
	{
		var integration = await integrations.FindByIdForTenantAsync(
			integrationId,
			tenantId,
			cancellationToken);
		if (integration is null)
		{
			return NotFoundResult();
		}

		var credentialExists = integration.ClientSecrets
			.Any(credential => credential.Id == credentialId);
		if (credentialExists == false)
		{
			return NotFoundResult();
		}

		try
		{
			integration.RevokeClientSecret(credentialId, clock.UtcNow);
		}
		catch (InvalidOperationException)
		{
			return NotFoundResult();
		}

		await integrations.SaveChangesAsync(cancellationToken);
		return Result.Success();
	}

	public async Task<Result<IReadOnlyList<IntegrationCredentialDescriptor>>> ReadAsync(
		Guid tenantId,
		Guid integrationId,
		CancellationToken cancellationToken)
	{
		var integration = await integrations.FindByIdForTenantAsync(
			integrationId,
			tenantId,
			cancellationToken);
		if (integration is null)
		{
			return NotFoundList();
		}

		var nowUtc = clock.UtcNow;
		var credentials = integration.ClientSecrets
			.Select(credential => Map(credential, nowUtc))
			.ToArray();
		return Result<IReadOnlyList<IntegrationCredentialDescriptor>>.Success(credentials);
	}

	private IntegrationCredentialIssue? CreateSecret(
		IntegrationAggregate integration,
		DateTime? expiresAtUtc)
	{
		var secret = secrets.Create();
		try
		{
			var credential = integration.IssueClientSecret(secret.Hash, clock.UtcNow, expiresAtUtc);
			return new IntegrationCredentialIssue(
				credential.Id,
				secret.Secret,
				credential.ExpiresAtUtc);
		}
		catch (ArgumentOutOfRangeException)
		{
			return null;
		}
		catch (ArgumentException)
		{
			return null;
		}
	}

	private static IntegrationCredentialDescriptor Map(
		IntegrationClientSecretRecord credential,
		DateTime nowUtc)
	{
		var status = credential.RevokedAtUtc is not null
			? IntegrationCredentialStatus.Revoked
			: credential.ExpiresAtUtc is not null && credential.ExpiresAtUtc <= nowUtc
				? IntegrationCredentialStatus.Expired
				: IntegrationCredentialStatus.Active;
		return new IntegrationCredentialDescriptor(
			credential.Id,
			status,
			credential.CreatedAtUtc,
			credential.ExpiresAtUtc,
			credential.RevokedAtUtc);
	}

	private static Result<IntegrationCredentialIssue> NotFoundIssue()
	{
		return Result<IntegrationCredentialIssue>.Failure(
			new Error(IntegrationErrorCodes.NotFound, "The Integration or credential was not found."));
	}

	private static Result<IReadOnlyList<IntegrationCredentialDescriptor>> NotFoundList()
	{
		return Result<IReadOnlyList<IntegrationCredentialDescriptor>>.Failure(
			new Error(IntegrationErrorCodes.NotFound, "The Integration was not found."));
	}

	private static Result NotFoundResult()
	{
		return Result.Failure(new Error(IntegrationErrorCodes.NotFound, "The Integration or credential was not found."));
	}

	private static Result<IntegrationCredentialIssue> InvalidIssue()
	{
		return Result<IntegrationCredentialIssue>.Failure(
			new Error(IntegrationErrorCodes.InvalidRegistration, "The credential expiry time is invalid."));
	}
}
