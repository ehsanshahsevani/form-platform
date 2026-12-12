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
}
