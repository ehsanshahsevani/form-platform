using FormPlatform.Application.Abstractions;
using FormPlatform.Integration.Contracts.Integrations;

namespace FormPlatform.Integration.Application.Integrations;

public interface IIntegrationRegistrationService
{
	Task<Result<IntegrationResponse>> RegisterAsync(
		Guid authorizedTenantId,
		CreateIntegrationRequest request,
		CancellationToken cancellationToken);
}
