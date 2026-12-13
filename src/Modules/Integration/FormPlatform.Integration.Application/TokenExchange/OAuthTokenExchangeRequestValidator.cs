using FormPlatform.Integration.Contracts.TokenExchange;

namespace FormPlatform.Integration.Application.TokenExchange;

public sealed class OAuthTokenExchangeRequestValidator
{
	public TokenExchangeRequestValidationResult Validate(OAuthTokenExchangeRequest request)
	{
		ArgumentNullException.ThrowIfNull(request);

		if (string.Equals(request.GrantType, OAuthTokenExchangeValues.GrantType, StringComparison.Ordinal) == false)
		{
			return Reject(TokenExchangeStatus.InvalidGrantType);
		}

		if (string.IsNullOrWhiteSpace(request.SubjectToken) == true)
		{
			return Reject(TokenExchangeStatus.InvalidRequest);
		}

		if (string.IsNullOrWhiteSpace(request.SubjectTokenType) == true)
		{
			return Reject(TokenExchangeStatus.InvalidRequest);
		}

		if (string.IsNullOrWhiteSpace(request.Audience) == true
			&& string.IsNullOrWhiteSpace(request.Resource) == true)
		{
			return Reject(TokenExchangeStatus.InvalidRequest);
		}

		if (string.IsNullOrWhiteSpace(request.Resource) == false
			&& (Uri.TryCreate(request.Resource, UriKind.Absolute, out var resourceUri) == false
				|| string.IsNullOrWhiteSpace(resourceUri.Fragment) == false))
		{
			return Reject(TokenExchangeStatus.InvalidRequest);
		}

		if (request.SubjectTokenType != OAuthTokenExchangeValues.AccessTokenType
			&& request.SubjectTokenType != OAuthTokenExchangeValues.JwtBearerTokenType)
		{
			return Reject(TokenExchangeStatus.UnsupportedSubjectTokenType);
		}

		if (request.RequestedTokenType is not null
			&& request.RequestedTokenType != OAuthTokenExchangeValues.AccessTokenType)
		{
			return Reject(TokenExchangeStatus.InvalidRequestedTokenType);
		}

		var requestedScopes = string.IsNullOrWhiteSpace(request.Scope) == true
			? Array.Empty<string>()
			: request.Scope.Split(' ', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
		if (requestedScopes.Any(scope => IsValidScopeToken(scope) == false) == true)
		{
			return Reject(TokenExchangeStatus.InvalidRequest);
		}

		return new TokenExchangeRequestValidationResult(
			TokenExchangeStatus.Allowed,
			Array.AsReadOnly(requestedScopes.Distinct(StringComparer.Ordinal).ToArray()));
	}

	private static TokenExchangeRequestValidationResult Reject(TokenExchangeStatus status)
	{
		return new TokenExchangeRequestValidationResult(status, Array.Empty<string>());
	}

	private static bool IsValidScopeToken(string scope)
	{
		return scope.Length > 0
			&& scope.All(character => character == 0x21
				|| character >= 0x23 && character <= 0x5b
				|| character >= 0x5d && character <= 0x7e);
	}
}
