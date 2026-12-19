using System.Security.Cryptography;
using FormPlatform.Modules.Forms.Application.Forms;
using FormPlatform.Modules.Forms.Infrastructure.Persistence;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;

namespace FormPlatform.Api.IntegrationTests;

public sealed class ProductionApiFactory : WebApplicationFactory<Program>
{
	public string? CorsOrigin { get; set; } = "https://frontend.example.test";

	protected override void ConfigureWebHost(IWebHostBuilder builder)
	{
		builder.UseEnvironment("Production");
		builder.UseSetting("Cors:AllowedOrigins:0", CorsOrigin ?? string.Empty);

		using var signingKey = RSA.Create(2048);
		var publicKeyPem = signingKey.ExportSubjectPublicKeyInfoPem();
		var privateKeyPem = signingKey.ExportPkcs8PrivateKeyPem();
		builder.UseSetting("Authentication:Jwt:Issuer", "https://issuer.example.test");
		builder.UseSetting("Authentication:Jwt:ManagementAudience", "FormPlatform.Management");
		builder.UseSetting("Authentication:Jwt:RuntimeAudiences:0", "FormPlatform.Runtime");
		builder.UseSetting("Authentication:Jwt:ActiveKeyId", "production-test-key");
		builder.UseSetting("Authentication:Jwt:SigningKeys:0:KeyId", "production-test-key");
		builder.UseSetting("Authentication:Jwt:SigningKeys:0:PublicKeyPem", publicKeyPem);
		builder.UseSetting("Authentication:Jwt:SigningKeys:0:PrivateKeyPem", privateKeyPem);
		builder.UseSetting(
			"Identity:Security:OtpHashKey",
			Convert.ToBase64String(RandomNumberGenerator.GetBytes(32)));
		builder.ConfigureServices(services =>
		{
			services.RemoveAll<FormDbContext>();
			services.RemoveAll<DbContextOptions<FormDbContext>>();
			services.RemoveAll<IFormsRepository>();
			services.AddSingleton<IFormsRepository, MemoryFormsRepository>();
		});
	}
}
