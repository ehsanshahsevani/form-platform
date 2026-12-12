using FormPlatform.Application.Abstractions;
using FormPlatform.Integration.Contracts;

namespace FormPlatform.Integration.Application;

public interface IIntegrationRegistrationService
{
	Task<Result<IntegrationResponse>> RegisterAsync(
		Guid authorizedTenantId,
		CreateIntegrationRequest request,
		CancellationToken cancellationToken);
}
