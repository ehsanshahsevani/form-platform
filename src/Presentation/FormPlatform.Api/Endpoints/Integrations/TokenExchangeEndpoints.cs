using System.Text;
using FormPlatform.Application.Abstractions;
using FormPlatform.Integration.Contracts.TokenExchange;
using Microsoft.Extensions.Primitives;

namespace FormPlatform.Api.Endpoints.Integrations;

internal static class TokenExchangeEndpoints
{
	public static IEndpointRouteBuilder MapTokenExchangeEndpoints(this IEndpointRouteBuilder endpoints)
	{
		endpoints.MapPost("/connect/token", ExchangeAsync)
			.AllowAnonymous()
			.RequireRateLimiting("identity-anonymous");
		return endpoints;
	}

	private static async Task<IResult> ExchangeAsync(
		HttpRequest httpRequest,
		IIntegrationClientAuthenticator clients,
		ITokenExchangeService tokenExchange,
		CancellationToken cancellationToken)
	{
		if (httpRequest.HasFormContentType == false)
		{
			return OAuthError(
				StatusCodes.Status400BadRequest,
				OAuthTokenExchangeErrorCodes.InvalidRequest,
				"Token exchange requires application/x-www-form-urlencoded content.");
		}

		var form = await httpRequest.ReadFormAsync(cancellationToken);
		var clientCredentials = ReadClientCredentials(httpRequest.Headers.Authorization);
		if (clientCredentials is null)
		{
			httpRequest.HttpContext.Response.Headers.WWWAuthenticate = "Basic realm=\"FormPlatform Token Exchange\"";
			return OAuthError(
				StatusCodes.Status401Unauthorized,
				OAuthTokenExchangeErrorCodes.UnauthorizedClient,
				"Client authentication failed.");
		}

		var authentication = await clients.AuthenticateAsync(clientCredentials, cancellationToken);
		if (authentication.Status != IntegrationClientAuthenticationStatus.Authenticated
			|| authentication.Client is null)
		{
			httpRequest.HttpContext.Response.Headers.WWWAuthenticate = "Basic realm=\"FormPlatform Token Exchange\"";
			return OAuthError(
				StatusCodes.Status401Unauthorized,
				OAuthTokenExchangeErrorCodes.UnauthorizedClient,
				"Client authentication failed.");
		}

		var request = new OAuthTokenExchangeRequest(
			Read(form, "grant_type"),
			Read(form, "subject_token"),
			Read(form, "subject_token_type"),
			ReadOptional(form, "requested_token_type"),
			ReadOptional(form, "audience"),
			ReadOptional(form, "resource"),
			ReadOptional(form, "scope"));
		var result = await tokenExchange.ExchangeAsync(
			authentication.Client,
			request,
			cancellationToken);
		if (result.Error is not null)
		{
			return Results.Json(result.Error, statusCode: StatusCodes.Status400BadRequest);
		}

		return Results.Ok(result.Response);
	}

	internal static IntegrationClientAuthenticationRequest? ReadClientCredentials(
		StringValues authorizationHeader)
	{
		var authorization = authorizationHeader.ToString();
		if (authorization.StartsWith("Basic ", StringComparison.OrdinalIgnoreCase) == false)
		{
			return null;
		}

		try
		{
			var encodedCredentials = authorization[6..].Trim();
			var decodedCredentials = Encoding.UTF8.GetString(Convert.FromBase64String(encodedCredentials));
			var separatorIndex = decodedCredentials.IndexOf(':');
			if (separatorIndex <= 0 || separatorIndex == decodedCredentials.Length - 1)
			{
				return null;
			}

			var clientIdentifier = DecodeFormComponent(decodedCredentials[..separatorIndex]);
			var clientSecret = DecodeFormComponent(decodedCredentials[(separatorIndex + 1)..]);
			return new IntegrationClientAuthenticationRequest(
				clientIdentifier,
				IntegrationClientAuthenticationMethod.ClientSecretBasic,
				clientSecret,
				null,
				null);
		}
		catch (FormatException)
		{
			return null;
		}
	}

	private static string DecodeFormComponent(string value)
	{
		for (var index = 0; index < value.Length; index++)
		{
			if (value[index] == '%')
			{
				if (index + 2 >= value.Length
					|| Uri.IsHexDigit(value[index + 1]) == false
					|| Uri.IsHexDigit(value[index + 2]) == false)
				{
					throw new FormatException("Basic client credentials contain malformed form encoding.");
				}

				index += 2;
			}
		}

		return Uri.UnescapeDataString(value.Replace('+', ' '));
	}

	private static string Read(IFormCollection form, string key)
	{
		return form.TryGetValue(key, out var value) == true
			? value.ToString()
			: string.Empty;
	}

	private static string? ReadOptional(IFormCollection form, string key)
	{
		return form.TryGetValue(key, out var value) == true
			? value.ToString()
			: null;
	}

	private static IResult OAuthError(int statusCode, string code, string description)
	{
		return Results.Json(
			new OAuthTokenExchangeError(code, description),
			statusCode: statusCode);
	}
}
