using FormPlatform.Modules.Forms.Application.Forms;
using FormPlatform.Modules.Forms.Application.Submissions;
using FormPlatform.Modules.Forms.Infrastructure.Persistence;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;

namespace FormPlatform.Api.IntegrationTests;

public sealed class ApiFactory : WebApplicationFactory<Program>
{
	protected override void ConfigureWebHost(IWebHostBuilder builder)
	{
		builder.ConfigureServices(services =>
		{
			services.RemoveAll<FormDbContext>();
			services.RemoveAll<DbContextOptions<FormDbContext>>();
			services.RemoveAll<IFormsRepository>();
			services.AddSingleton<IFormsRepository, MemoryFormsRepository>();

			services.RemoveAll<ISubmissionRepository>();
			services.AddSingleton<ISubmissionRepository, MemorySubmissionRepository>();
		});
	}
}
