using FormPlatform.Api.Authentication;
using Microsoft.AspNetCore.Authorization;
using Microsoft.OpenApi;
using Swashbuckle.AspNetCore.SwaggerGen;

namespace FormPlatform.Api.Common;

internal sealed class OpenApiAuthorizationOperationFilter : IOperationFilter
{
	public void Apply(OpenApiOperation operation, OperationFilterContext context)
	{
		var endpointMetadata = context.ApiDescription.ActionDescriptor.EndpointMetadata;
		var allowsAnonymous = endpointMetadata?.OfType<IAllowAnonymous>().Any() == true;
		var requiresAuthorization = endpointMetadata?.OfType<IAuthorizeData>().Any() == true;
		if (allowsAnonymous == true || requiresAuthorization == false)
		{
			return;
		}

		operation.Security ??= [];
		operation.Security.Add(
			new OpenApiSecurityRequirement
			{
				[new OpenApiSecuritySchemeReference("Bearer", context.Document)] = []
			});

		operation.Responses ??= new OpenApiResponses();
		operation.Responses.TryAdd("401", new OpenApiResponse { Description = "Unauthorized" });
		operation.Responses.TryAdd("403", new OpenApiResponse { Description = "Forbidden" });

		if (context.ApiDescription.RelativePath?.StartsWith("api/v1/runtime/", StringComparison.Ordinal) == true)
		{
			operation.Parameters ??= [];
			operation.Parameters.Add(new OpenApiParameter
			{
				Name = DirectTrustAuthenticationHandler.IntegrationIdHeader,
				In = ParameterLocation.Header,
				Required = false,
				Description = "Required when using Direct Trust; identifies which registered Integration configuration to validate against.",
				Schema = new OpenApiSchema { Type = JsonSchemaType.String, Format = "uuid" }
			});
			operation.Parameters.Add(new OpenApiParameter
			{
				Name = DirectTrustAuthenticationHandler.AudienceHeader,
				In = ParameterLocation.Header,
				Required = false,
				Description = "Required when using Direct Trust; must match a configured Integration audience and the signed token audience.",
				Schema = new OpenApiSchema { Type = JsonSchemaType.String }
			});
		}
	}
}
