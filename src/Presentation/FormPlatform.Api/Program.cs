using System.Diagnostics;
using System.Security.Claims;
using FormPlatform.Api.Authentication;
using FormPlatform.Api.Common;
using FormPlatform.Api.Endpoints;
using FormPlatform.Api.Endpoints.Authentication;
using FormPlatform.Api.Endpoints.Forms;
using FormPlatform.Api.Endpoints.Integrations;
using FormPlatform.Api.Endpoints.Runtime;
using FormPlatform.Api.Endpoints.Tenants;
using FormPlatform.Api.Extensions;
using FormPlatform.Api.Middlewares;
using FormPlatform.Api.Tenancy;
using FormPlatform.Application.Abstractions;
using FormPlatform.Application.Abstractions.Tenancy;
using FormPlatform.Identity.Application;
using FormPlatform.Identity.Application.Users;
using FormPlatform.Identity.Contracts.Users;
using FormPlatform.Identity.Infrastructure;
using FormPlatform.Integration.Application;
using FormPlatform.Integration.Infrastructure;
using FormPlatform.Modules.Forms.Application;
using FormPlatform.Modules.Forms.Infrastructure;
using FormPlatform.TenantManagement.Application;
using FormPlatform.TenantManagement.Application.Roles;
using FormPlatform.TenantManagement.Infrastructure;
using Scalar.AspNetCore;
using Serilog;
using Serilog.Events;

var builder = WebApplication.CreateBuilder(args);
var seqApiKey = builder.Configuration["SEQ_API_KEY"];
if (string.IsNullOrWhiteSpace(seqApiKey) == false)
{
	builder.Configuration["Serilog:WriteTo:1:Args:apiKey"] = seqApiKey;
}

Serilog.Debugging.SelfLog.Enable(TextWriter.Synchronized(Console.Error));
builder.Host.UseSerilog(
	(context, services, loggerConfiguration) =>
	{
		loggerConfiguration
			.ReadFrom.Configuration(context.Configuration)
			.ReadFrom.Services(services)
			.Enrich.FromLogContext();
	});

builder.Services.AddEndpointsApiExplorer();
builder.Services.AddProblemDetails(options =>
{
	options.CustomizeProblemDetails = context =>
	{
		var problem = context.ProblemDetails;
		problem.Instance ??= context.HttpContext.Request.Path.ToString();
		if (problem.Extensions.ContainsKey("code") == false)
		{
			problem.Extensions["code"] = ApiProblemResponses.CodeFor(
				context.HttpContext.Response.StatusCode);
		}

		if (problem.Extensions.ContainsKey("errors") == false)
		{
			problem.Extensions["errors"] = Array.Empty<object>();
		}
	};
});
builder.Services.AddSwaggerGen(options =>
{
	options.AddSecurityDefinition(
		"Bearer",
		new Microsoft.OpenApi.OpenApiSecurityScheme
		{
			Name = "Authorization",
			Type = Microsoft.OpenApi.SecuritySchemeType.Http,
			Scheme = "bearer",
			BearerFormat = "JWT",
			In = Microsoft.OpenApi.ParameterLocation.Header,
			Description = "Management or Integration Runtime Bearer token."
		});
	options.OperationFilter<OpenApiAuthorizationOperationFilter>();
});
builder.Services.AddApiCors(builder.Configuration);
builder.Services.AddApiRateLimiting(builder.Configuration);
builder.Services.AddIdentityJwtAuthentication(builder.Configuration, builder.Environment);
builder.Services.AddAuthentication()
	.AddScheme<Microsoft.AspNetCore.Authentication.AuthenticationSchemeOptions, DirectTrustAuthenticationHandler>(
		DirectTrustAuthenticationHandler.SchemeName,
		options => { });
builder.Services.AddTenancy(builder.Environment);
builder.Services.AddIdentityApplication();
builder.Services.AddIdentityInfrastructure(builder.Configuration, builder.Environment);
builder.Services.AddTenantManagementApplication();
builder.Services.AddTenantManagementInfrastructure(builder.Configuration);
builder.Services.AddIntegrationApplication();
builder.Services.AddIntegrationInfrastructure(builder.Configuration);
builder.Services.AddScoped<ExternalRuntimeTenantResolver>();
builder.Services.AddScoped<FormPlatform.Application.Abstractions.IExternalRespondentContext, HttpExternalRespondentContext>();
builder.Services.AddFormsApplication();
builder.Services.AddFormsInfrastructure(builder.Configuration);

var app = builder.Build();
app.UseSerilogRequestLogging(
	options =>
	{
		options.GetLevel = (context, elapsed, exception) =>
		{
			if (exception is not null)
			{
				return LogEventLevel.Error;
			}

			if (context.Response.StatusCode >= StatusCodes.Status500InternalServerError)
			{
				return LogEventLevel.Warning;
			}

			if (context.Response.StatusCode >= StatusCodes.Status400BadRequest)
			{
				return LogEventLevel.Warning;
			}

			if (elapsed >= 1000)
			{
				return LogEventLevel.Warning;
			}

			return LogEventLevel.Information;
		};
		options.EnrichDiagnosticContext = (diagnosticContext, httpContext) =>
		{
			var traceId = Activity.Current?.TraceId.ToString() ?? httpContext.TraceIdentifier;
			diagnosticContext.Set("TraceId", traceId);

			var tenantContext = httpContext.RequestServices.GetService<ITenantContext>();
			if (tenantContext?.IsResolved == true)
			{
				diagnosticContext.Set("TenantId", tenantContext.TenantId);
			}

			var userId = httpContext.User.FindFirst(ClaimTypes.NameIdentifier)?.Value
				?? httpContext.User.FindFirst("sub")?.Value;
			if (string.IsNullOrWhiteSpace(userId) == false)
			{
				diagnosticContext.Set("UserId", userId);
			}
		};
	});
app.UseMiddleware<ApiExceptionMiddleware>();
app.UseStatusCodePages(async statusCodeContext =>
{
	var httpContext = statusCodeContext.HttpContext;
	var problem = ApiProblemResponses.ForStatusCode(httpContext.Response.StatusCode);
	await problem.ExecuteAsync(httpContext);
});
app.UseRouting();
app.UseCors();
app.UseRateLimiter();
app.UseAuthentication();
app.UseAuthorization();
app.UseTenantResolution();
app.MapSwagger();
app.MapScalarApiReference(options =>
{
	options.WithOpenApiRoutePattern("/swagger/{documentName}/swagger.json");
});

app.MapGet("/health", HealthEndpoint.GetHealth);
app.MapFormsEndpoints(app.Environment);
app.MapIdentityEndpoints();
app.MapExternalAdministratorProvisioningEndpoints();
app.MapTenantAccessEndpoints();
app.MapTenantManagementEndpoints(app.Environment);
app.MapTokenExchangeEndpoints();
app.MapIntegrationManagementEndpoints();
app.MapRuntimeEndpoints();
app.MapFieldTypeEndpoints();

if (args.Contains("--bootstrap-platform-admin", StringComparer.Ordinal) == true)
{
	await BootstrapPlatformAdminAsync(app);
	return;
}

app.Run();

static async Task BootstrapPlatformAdminAsync(WebApplication app)
{
	var logger = app.Logger;
	var enabled = app.Configuration.GetValue<bool>("Identity:Bootstrap:Enabled");
	if (enabled == false)
	{
		throw new InvalidOperationException("Platform Admin bootstrap is not enabled in configuration.");
	}

	var phoneNumber = app.Configuration["Identity:Bootstrap:PhoneNumber"];
	var email = app.Configuration["Identity:Bootstrap:Email"];
	var password = app.Configuration["Identity:Bootstrap:Password"];
	if (string.IsNullOrWhiteSpace(phoneNumber) == true
		|| string.IsNullOrWhiteSpace(email) == true
		|| string.IsNullOrWhiteSpace(password) == true)
	{
		throw new InvalidOperationException("Enabled Platform Admin bootstrap requires phone, email and password configuration.");
	}

	logger.LogInformation("Initial platform administrator bootstrap started");
	try
	{
		await using var scope = app.Services.CreateAsyncScope();
		var userBootstrapper = scope.ServiceProvider.GetRequiredService<IPlatformAdminBootstrapper>();
		var roleBootstrapper = scope.ServiceProvider.GetRequiredService<IPlatformRoleBootstrapper>();
		var platformUserId = await userBootstrapper.EnsureInitialPlatformAdminAsync(
			phoneNumber,
			email,
			password,
			CancellationToken.None);
		await roleBootstrapper.EnsureRoleAsync(
			platformUserId,
			PlatformRole.PlatformAdmin,
			CancellationToken.None);

		logger.LogInformation(
			"Initial platform administrator bootstrap completed for {PlatformUserId}",
			platformUserId);
	}
	catch (Exception exception)
	{
		logger.LogError(exception, "Initial platform administrator bootstrap failed");
		throw;
	}
}

public partial class Program;
