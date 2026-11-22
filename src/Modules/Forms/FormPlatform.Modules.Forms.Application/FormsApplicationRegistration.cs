using FormPlatform.Modules.Forms.Application.Fields;
using FormPlatform.Modules.Forms.Application.Schema;
using FormPlatform.Application.Abstractions;
using Microsoft.Extensions.DependencyInjection;

namespace FormPlatform.Modules.Forms.Application;

public static class FormsApplicationRegistration
{
	public static IServiceCollection AddFormsApplication(this IServiceCollection services)
	{
		services.AddSingleton<IClock, SystemClock>();
		services.AddSingleton<IFieldTypeDefinition, TextFieldTypeDefinition>();
		services.AddSingleton<IFieldTypeDefinition, NumberFieldTypeDefinition>();
		services.AddSingleton<IFieldTypeRegistry, FieldTypeRegistry>();
		services.AddSingleton<FormSchemaSerializer>();
		services.AddSingleton<LegacySchemaMigrator>();
		services.AddSingleton<IFormSchemaValidator, FormSchemaValidator>();
		services.AddSingleton<FieldTypeCatalog>();
		services.AddScoped<FormsService>();
		services.AddScoped<SubmissionManager>();
		return services;
	}
}
