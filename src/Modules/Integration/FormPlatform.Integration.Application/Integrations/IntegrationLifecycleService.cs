using FormPlatform.Application.Abstractions;
using FormPlatform.Integration.Contracts.Integrations;
using FormPlatform.Integration.Domain.Integrations;
using IntegrationAggregate = FormPlatform.Integration.Domain.Integrations.Integration;

namespace FormPlatform.Integration.Application.Integrations;

public sealed class IntegrationLifecycleService(
	IIntegrationRepository integrations,
	IClock clock) : IIntegrationLifecycleService
{
	public Task<Result> DisableAsync(Guid integrationId, CancellationToken cancellationToken)
	{
		return UpdateAsync(integrationId, integration => integration.Disable(clock.UtcNow), cancellationToken);
	}

	public Task<Result> ActivateAsync(Guid integrationId, CancellationToken cancellationToken)
	{
		return UpdateAsync(integrationId, integration => integration.Activate(clock.UtcNow), cancellationToken);
	}

	public Task<Result> RevokeAsync(Guid integrationId, CancellationToken cancellationToken)
	{
		return UpdateAsync(integrationId, integration => integration.Revoke(clock.UtcNow), cancellationToken);
	}

	public Task<Result> GrantPermissionAsync(
		Guid integrationId,
		IntegrationPermission permission,
		CancellationToken cancellationToken)
	{
		return UpdateAsync(integrationId, integration => integration.GrantPermission(permission, clock.UtcNow), cancellationToken);
	}

	public Task<Result> RevokePermissionAsync(
		Guid integrationId,
		IntegrationPermission permission,
		CancellationToken cancellationToken)
	{
		return UpdateAsync(integrationId, integration => integration.RevokePermission(permission, clock.UtcNow), cancellationToken);
	}

	private async Task<Result> UpdateAsync(
		Guid integrationId,
		Action<IntegrationAggregate> change,
		CancellationToken cancellationToken)
	{
		var integration = await integrations.FindByIdAsync(integrationId, cancellationToken);
		if (integration is null)
		{
			return Result.Failure(new Error(IntegrationErrorCodes.NotFound, "The Integration was not found."));
		}

		try
		{
			change(integration);
		}
		catch (ArgumentException)
		{
			return Result.Failure(new Error(IntegrationErrorCodes.InvalidRegistration, "The requested Integration update is invalid."));
		}
		catch (InvalidOperationException)
		{
			return Result.Failure(new Error(IntegrationErrorCodes.InvalidRegistration, "The requested Integration update conflicts with its current state."));
		}

		await integrations.SaveChangesAsync(cancellationToken);
		return Result.Success();
	}
}
