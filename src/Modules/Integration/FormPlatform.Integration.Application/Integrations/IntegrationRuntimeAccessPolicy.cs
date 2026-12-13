using FormPlatform.Integration.Contracts.ExternalIdentities;
using FormPlatform.Integration.Contracts.Integrations;

namespace FormPlatform.Integration.Application.Integrations;

public sealed class IntegrationRuntimeAccessPolicy : IIntegrationRuntimeAccessPolicy
{
	public RuntimeIntegrationAccessStatus Evaluate(
		RuntimeFormAccessMode accessMode,
		IIntegrationRuntimeContext context,
		Guid resourceTenantId,
		string requiredPermission)
	{
		if (resourceTenantId == Guid.Empty)
		{
			return RuntimeIntegrationAccessStatus.TenantMismatch;
		}

		if (accessMode == RuntimeFormAccessMode.Public)
		{
			return RuntimeIntegrationAccessStatus.Allowed;
		}

		if (accessMode != RuntimeFormAccessMode.AuthenticatedIntegration)
		{
			return RuntimeIntegrationAccessStatus.PermissionDenied;
		}

		if (context.IsAnonymous == true)
		{
			return RuntimeIntegrationAccessStatus.AuthenticationRequired;
		}

		if (context.IntegrationId is null
			|| context.IntegrationId == Guid.Empty
			|| context.TenantId is null
			|| context.TenantId == Guid.Empty
			|| string.IsNullOrWhiteSpace(context.ExternalSubjectId)
			|| string.IsNullOrWhiteSpace(context.Issuer)
			|| context.AuthenticationMethod is null
			|| Enum.IsDefined(context.AuthenticationMethod.Value) == false
			|| context.AuthenticationMethod == IntegrationAuthenticationMethod.ClientCredentials)
		{
			return RuntimeIntegrationAccessStatus.ExternalIdentityRequired;
		}

		if (context.TenantId != resourceTenantId)
		{
			return RuntimeIntegrationAccessStatus.TenantMismatch;
		}

		if (context.GrantedScopes.Contains(requiredPermission, StringComparer.Ordinal) == false)
		{
			return RuntimeIntegrationAccessStatus.PermissionDenied;
		}

		return RuntimeIntegrationAccessStatus.Allowed;
	}
}
