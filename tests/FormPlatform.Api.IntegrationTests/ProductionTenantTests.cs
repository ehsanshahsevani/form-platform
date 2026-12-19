using System.Net;
using Microsoft.AspNetCore.Mvc.Testing;
using Xunit;

namespace FormPlatform.Api.IntegrationTests;

public sealed class ProductionTenantTests : IClassFixture<ProductionApiFactory>
{
	private readonly HttpClient _client;

	public ProductionTenantTests(ProductionApiFactory factory)
	{
		_client = factory.CreateClient();
	}

	[Fact]
	public async Task Tenant_header_does_not_make_management_api_anonymous_in_production()
	{
		_client.DefaultRequestHeaders.Add("X-Tenant-Id", Guid.NewGuid().ToString());
		var response = await _client.GetAsync("/api/v1/forms", CancellationToken.None);
		Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
	}

	[Fact]
	public async Task Production_cors_allows_only_configured_origins()
	{
		using var allowedOriginRequest = new HttpRequestMessage(HttpMethod.Options, "/api/v1/forms");
		allowedOriginRequest.Headers.Add("Origin", "https://frontend.example.test");
		allowedOriginRequest.Headers.Add("Access-Control-Request-Method", "GET");

		using var allowedOriginResponse = await _client.SendAsync(
			allowedOriginRequest,
			CancellationToken.None);

		Assert.Equal(HttpStatusCode.NoContent, allowedOriginResponse.StatusCode);
		Assert.Equal(
			"https://frontend.example.test",
			allowedOriginResponse.Headers.GetValues("Access-Control-Allow-Origin").Single());

		using var rejectedOriginRequest = new HttpRequestMessage(HttpMethod.Options, "/api/v1/forms");
		rejectedOriginRequest.Headers.Add("Origin", "https://other.example.test");
		rejectedOriginRequest.Headers.Add("Access-Control-Request-Method", "GET");

		using var rejectedOriginResponse = await _client.SendAsync(
			rejectedOriginRequest,
			CancellationToken.None);

		Assert.Equal(HttpStatusCode.NoContent, rejectedOriginResponse.StatusCode);
		Assert.False(rejectedOriginResponse.Headers.Contains("Access-Control-Allow-Origin"));
	}

	[Fact]
	public async Task Production_cors_allows_any_origin_when_the_allow_list_is_empty()
	{
		using var factory = new ProductionApiFactory
		{
			CorsOrigin = null
		};

		await AssertAnyOriginIsAllowedAsync(factory);
	}

	[Fact]
	public async Task Production_cors_allows_any_origin_when_wildcard_is_configured()
	{
		using var factory = new ProductionApiFactory
		{
			CorsOrigin = "*"
		};

		await AssertAnyOriginIsAllowedAsync(factory);
	}

	private static async Task AssertAnyOriginIsAllowedAsync(ProductionApiFactory factory)
	{
		using var client = factory.CreateClient();
		using var request = new HttpRequestMessage(HttpMethod.Options, "/api/v1/forms");
		request.Headers.Add("Origin", "https://frontend.example.test");
		request.Headers.Add("Access-Control-Request-Method", "GET");

		using var response = await client.SendAsync(request, CancellationToken.None);

		Assert.Equal(HttpStatusCode.NoContent, response.StatusCode);
		Assert.Equal("*", response.Headers.GetValues("Access-Control-Allow-Origin").Single());
	}
}
