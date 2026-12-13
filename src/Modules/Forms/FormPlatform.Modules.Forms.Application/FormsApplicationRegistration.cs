using FormPlatform.Application.Abstractions;
using FormPlatform.Modules.Forms.Application.Fields;
using FormPlatform.Modules.Forms.Application.Forms;
using FormPlatform.Modules.Forms.Application.Schema;
using FormPlatform.Modules.Forms.Application.Submissions;
using Microsoft.Extensions.DependencyInjection;

namespace FormPlatform.Modules.Forms.Application;

public static class FormsApplicationRegistration
{
	public static IServiceCollection AddFormsApplication(this IServiceCollection services)
	{
		services.AddSingleton<IClock, SystemClock>();
		services.AddSingleton<IFieldTypeDefinition, TextFieldTypeDefinition>();
		services.AddSingleton<IFieldTypeDefinition, NumberFieldTypeDefinition>();
		services.AddSingleton<IFieldTypeDefinition, DropdownFieldTypeDefinition>();
		services.AddSingleton<IFieldTypeRegistry, FieldTypeRegistry>();
		services.AddSingleton<FormSchemaSerializer>();
		services.AddSingleton<LegacySchemaMigrator>();
		services.AddSingleton<IFormSchemaValidator, FormSchemaValidator>();
		services.AddSingleton<SubmissionDataValidator>();
		services.AddSingleton<IFieldTypeCatalog, FieldTypeCatalog>();
		services.AddScoped<IFormsService, FormsService>();
		services.AddScoped<ISubmissionManager, SubmissionManager>();
		return services;
	}
}
