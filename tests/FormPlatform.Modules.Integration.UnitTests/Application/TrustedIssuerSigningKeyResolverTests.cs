using System.Net;
using System.Security.Cryptography;
using System.Text;
using FormPlatform.Integration.Contracts.ExternalIdentities;
using FormPlatform.Integration.Infrastructure.Services;
using Microsoft.IdentityModel.Tokens;
using Xunit;

namespace FormPlatform.Modules.Integration.UnitTests;

public sealed class TrustedIssuerSigningKeyResolverTests
{
	[Fact]
	public async Task Resolves_a_registered_rsa_key_from_the_configured_jwks_uri()
	{
		using var rsa = RSA.Create(2048);
		var publicParameters = rsa.ExportParameters(false);
		var jwksJson = $$"""
			{
			  "keys": [
			    {
			      "kty": "RSA",
			      "kid": "issuer-key-1",
			      "use": "sig",
			      "key_ops": ["verify"],
			      "alg": "RS256",
			      "n": "{{Base64UrlEncoder.Encode(publicParameters.Modulus)}}",
			      "e": "{{Base64UrlEncoder.Encode(publicParameters.Exponent)}}"
			    }
			  ]
			}
			""";
		var handler = new StubHttpMessageHandler((request, _) =>
		{
			Assert.Equal("https://keys.example.test/jwks", request.RequestUri?.AbsoluteUri);
			var response = new HttpResponseMessage(HttpStatusCode.OK)
			{
				Content = new StringContent(jwksJson, Encoding.UTF8, "application/json")
			};
			return Task.FromResult(response);
		});
		using var httpClient = new HttpClient(handler);
		using var resolver = new TrustedIssuerSigningKeyResolver(httpClient);
		var issuer = CreateIssuer(jwksUri: "https://keys.example.test/jwks");

		var keys = await resolver.ResolveAsync(
			issuer,
			"issuer-key-1",
			"RS256",
			CancellationToken.None);

		var key = Assert.Single(keys);
		Assert.Equal("issuer-key-1", key.KeyId);
		Assert.Equal("RS256", key.Algorithm);
		using var resolvedRsa = RSA.Create();
		resolvedRsa.ImportFromPem(key.PublicKeyMaterial);
		Assert.Equal(2048, resolvedRsa.KeySize);
	}

	[Fact]
	public async Task Rejects_metadata_that_declares_a_different_issuer()
	{
		var handler = new StubHttpMessageHandler((_, _) =>
		{
			var response = new HttpResponseMessage(HttpStatusCode.OK)
			{
				Content = new StringContent(
					"""{"issuer":"https://attacker.example.test","jwks_uri":"https://keys.example.test/jwks"}""",
					Encoding.UTF8,
					"application/json")
			};
			return Task.FromResult(response);
		});
		using var httpClient = new HttpClient(handler);
		using var resolver = new TrustedIssuerSigningKeyResolver(httpClient);
		var issuer = CreateIssuer(metadataAddress: "https://issuer.example.test/.well-known/openid-configuration");

		var keys = await resolver.ResolveAsync(
			issuer,
			"issuer-key-1",
			"RS256",
			CancellationToken.None);

		Assert.Empty(keys);
	}

	[Fact]
	public async Task Rejects_a_jwks_document_with_duplicate_key_ids_and_algorithms()
	{
		using var rsa = RSA.Create(2048);
		var publicParameters = rsa.ExportParameters(false);
		var jwksJson = $$"""
			{
			  "keys": [
			    {
			      "kty": "RSA",
			      "kid": "issuer-key-1",
			      "use": "sig",
			      "key_ops": ["verify"],
			      "alg": "RS256",
			      "n": "{{Base64UrlEncoder.Encode(publicParameters.Modulus)}}",
			      "e": "{{Base64UrlEncoder.Encode(publicParameters.Exponent)}}"
			    },
			    {
			      "kty": "RSA",
			      "kid": "issuer-key-1",
			      "use": "sig",
			      "key_ops": ["verify"],
			      "alg": "RS256",
			      "n": "{{Base64UrlEncoder.Encode(publicParameters.Modulus)}}",
			      "e": "{{Base64UrlEncoder.Encode(publicParameters.Exponent)}}"
			    }
			  ]
			}
			""";
		var handler = new StubHttpMessageHandler((_, _) =>
		{
			var response = new HttpResponseMessage(HttpStatusCode.OK)
			{
				Content = new StringContent(jwksJson, Encoding.UTF8, "application/json")
			};
			return Task.FromResult(response);
		});
		using var httpClient = new HttpClient(handler);
		using var resolver = new TrustedIssuerSigningKeyResolver(httpClient);

		var keys = await resolver.ResolveAsync(
			CreateIssuer(jwksUri: "https://keys.example.test/jwks"),
			"issuer-key-1",
			"RS256",
			CancellationToken.None);

		Assert.Empty(keys);
	}

	private static TrustedIssuerConfigurationDto CreateIssuer(
		string? metadataAddress = null,
		string? jwksUri = null)
	{
		return new TrustedIssuerConfigurationDto(
			"https://issuer.example.test",
			"connected-app",
			["RS256"],
			Array.Empty<TrustedSigningKeyDto>(),
			Guid.NewGuid(),
			metadataAddress,
			jwksUri,
			"Active",
			["connected-app"]);
	}
}
