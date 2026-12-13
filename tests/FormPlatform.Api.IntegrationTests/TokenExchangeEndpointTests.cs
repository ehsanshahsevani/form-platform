using System.Text;
using FormPlatform.Api.Endpoints.Integrations;
using FormPlatform.Integration.Contracts.TokenExchange;
using Microsoft.Extensions.Primitives;
using Xunit;

namespace FormPlatform.Api.IntegrationTests;

public sealed class TokenExchangeEndpointTests
{
	[Theory]
	[InlineData("client+name", "secret+value", "client name", "secret value")]
	[InlineData("client%2Bname", "secret%2Bvalue", "client+name", "secret+value")]
	[InlineData("client%3Aname", "secret%3Avalue", "client:name", "secret:value")]
	public void Basic_client_credentials_use_form_url_decoding(
		string encodedClientIdentifier,
		string encodedClientSecret,
		string expectedClientIdentifier,
		string expectedClientSecret)
	{
		var encodedCredentials = Convert.ToBase64String(
			Encoding.UTF8.GetBytes($"{encodedClientIdentifier}:{encodedClientSecret}"));
		var authorizationHeader = new StringValues($"Basic {encodedCredentials}");

		var result = TokenExchangeEndpoints.ReadClientCredentials(authorizationHeader);

		Assert.NotNull(result);
		Assert.Equal(expectedClientIdentifier, result.ClientIdentifier);
		Assert.Equal(expectedClientSecret, result.ClientSecret);
		Assert.Equal(IntegrationClientAuthenticationMethod.ClientSecretBasic, result.Method);
	}

	[Theory]
	[InlineData("client%ZZ:secret")]
	[InlineData("client%2:secret")]
	[InlineData("client:secret%GG")]
	public void Basic_client_credentials_reject_malformed_form_encoding(string credentials)
	{
		var encodedCredentials = Convert.ToBase64String(Encoding.UTF8.GetBytes(credentials));
		var authorizationHeader = new StringValues($"Basic {encodedCredentials}");

		var result = TokenExchangeEndpoints.ReadClientCredentials(authorizationHeader);

		Assert.Null(result);
	}
}
