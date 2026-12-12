using FormPlatform.Integration.Contracts;
using IntegrationAggregate = FormPlatform.Integration.Domain.Integration;

namespace FormPlatform.Integration.Application;

public interface ITokenExchangeAuthorizationPolicy
{
	TokenExchangeAuthorizationResult Evaluate(
		IntegrationAggregate integration,
		TokenExchangeAuthorizationRequest request);
}
