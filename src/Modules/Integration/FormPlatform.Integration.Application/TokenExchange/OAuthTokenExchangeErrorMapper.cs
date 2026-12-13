using FormPlatform.Application.Abstractions;
using FormPlatform.Integration.Contracts.TokenExchange;

namespace FormPlatform.Integration.Application.TokenExchange;

public sealed class OAuthTokenExchangeErrorMapper
{
	public OAuthTokenExchangeError Map(TokenExchangeStatus status)
	{
		return status switch
		{
			TokenExchangeStatus.InvalidGrantType => Error(
				OAuthTokenExchangeErrorCodes.UnsupportedGrantType,
				"The requested grant type is not supported."),
			TokenExchangeStatus.InvalidAudience => Error(
				OAuthTokenExchangeErrorCodes.InvalidTarget,
				"The requested target is not authorized."),
			TokenExchangeStatus.NoAuthorizedScopes => Error(
				OAuthTokenExchangeErrorCodes.InvalidScope,
				"No requested scope is authorized."),
			TokenExchangeStatus.IntegrationAuthenticationRequired => Error(
				OAuthTokenExchangeErrorCodes.UnauthorizedClient,
				"Client authentication is required."),
			TokenExchangeStatus.IntegrationInactive or TokenExchangeStatus.IntegrationMismatch
				or TokenExchangeStatus.TrustedIssuerRequired or TokenExchangeStatus.DirectTrustDisabled
				or TokenExchangeStatus.TokenExchangeDisabled => Error(
				OAuthTokenExchangeErrorCodes.UnauthorizedClient,
				"The client is not authorized for this token exchange."),
			_ => Error(
				OAuthTokenExchangeErrorCodes.InvalidRequest,
				"The token exchange request or subject token is invalid.")
		};
	}

	private static OAuthTokenExchangeError Error(string code, string description)
	{
		return new OAuthTokenExchangeError(code, description);
	}
}
