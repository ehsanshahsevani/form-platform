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
		var connectionString = configuration.GetConnectionString("Forms")
			?? "Host=localhost;Port=5432;Database=form_platform;Username=postgres;Password=postgres";
		services.AddDbContext<FormDbContext>(
			options => options.UseNpgsql(connectionString));
		services.AddScoped<IFormsRepository, EfFormsRepository>();
		services.AddScoped<ISubmissionRepository, EfSubmissionRepository>();
		return services;
	}
}
