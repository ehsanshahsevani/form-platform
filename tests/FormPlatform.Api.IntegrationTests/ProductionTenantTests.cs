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
	public async Task Header_tenant_is_not_resolved_outside_development()
	{
		_client.DefaultRequestHeaders.Add("X-Tenant-Id", Guid.NewGuid().ToString());
		var response = await _client.GetAsync("/api/v1/forms", CancellationToken.None);
		Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
	}
}
