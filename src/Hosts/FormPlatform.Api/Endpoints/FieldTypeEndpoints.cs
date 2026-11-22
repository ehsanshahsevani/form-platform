using FormPlatform.Modules.Forms.Application.Fields;

namespace FormPlatform.Api.Endpoints;

internal static class FieldTypeEndpoints
{
    public static IEndpointRouteBuilder MapFieldTypeEndpoints(this IEndpointRouteBuilder endpoints)
    {
        endpoints.MapGet("/api/v1/field-types", (FieldTypeCatalog catalog) => Results.Ok(catalog.GetAll()));
        return endpoints;
    }
}
