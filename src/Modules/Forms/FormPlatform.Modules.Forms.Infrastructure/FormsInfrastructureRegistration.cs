using FormPlatform.Modules.Forms.Application.Forms;
using FormPlatform.Modules.Forms.Application.Submissions;
using FormPlatform.Modules.Forms.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace FormPlatform.Modules.Forms.Infrastructure;

public static class FormsInfrastructureRegistration
{
	public static IServiceCollection AddFormsInfrastructure(this IServiceCollection services, IConfiguration configuration)
	{
		var databaseProvider = configuration["Database:Provider"] ?? "PostgreSql";
		var isSqlServer = string.Equals(
			databaseProvider,
			"SqlServer",
			StringComparison.OrdinalIgnoreCase) == true;
		var connectionString = configuration.GetConnectionString("Forms")
			?? (isSqlServer == true
				? "Server=(localdb)\\MSSQLLocalDB;Database=FormPlatform;Trusted_Connection=True;TrustServerCertificate=True"
				: "Host=localhost;Port=5432;Database=form_platform;Username=postgres;Password=postgres");
		services.AddDbContext<FormDbContext>(
			options =>
			{
				if (isSqlServer == true)
				{
					options.UseSqlServer(connectionString);
				}
				else
				{
					options.UseNpgsql(connectionString);
				}
			});
		services.AddScoped<IFormsRepository, EfFormsRepository>();
		services.AddScoped<ISubmissionRepository, EfSubmissionRepository>();
		return services;
	}
}
