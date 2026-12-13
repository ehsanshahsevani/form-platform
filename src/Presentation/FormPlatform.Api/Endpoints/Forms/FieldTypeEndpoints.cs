using FormPlatform.Modules.Forms.Application.Fields;

namespace FormPlatform.Api.Endpoints.Forms;

internal static class FieldTypeEndpoints
{
    public static IEndpointRouteBuilder MapFieldTypeEndpoints(this IEndpointRouteBuilder endpoints)
    {
        endpoints.MapGet("/api/v1/field-types", GetFieldTypes);
        return endpoints;
    }

    private static IResult GetFieldTypes(IFieldTypeCatalog catalog)
    {
        return Results.Ok(catalog.GetAll());
    }
}
