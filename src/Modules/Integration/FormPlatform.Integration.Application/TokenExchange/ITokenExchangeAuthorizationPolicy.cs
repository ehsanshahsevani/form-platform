using FormPlatform.Integration.Contracts.TokenExchange;
using IntegrationAggregate = FormPlatform.Integration.Domain.Integrations.Integration;

namespace FormPlatform.Integration.Application.TokenExchange;

public interface ITokenExchangeAuthorizationPolicy
{
	TokenExchangeAuthorizationResult Evaluate(
		IntegrationAggregate integration,
		TokenExchangeAuthorizationRequest request);
}
