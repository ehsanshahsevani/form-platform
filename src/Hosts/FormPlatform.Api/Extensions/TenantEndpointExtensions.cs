using FormPlatform.Application.Abstractions.Tenancy;

namespace FormPlatform.Api.Extensions;

internal static class TenantEndpointExtensions
{
    public static RouteGroupBuilder MapTenantGroup(this IEndpointRouteBuilder endpoints, string prefix)
    {
        var group = endpoints.MapGroup(prefix);
        group.AddEndpointFilter(RequireTenantAsync);

        return group;
    }

    private static async ValueTask<object?> RequireTenantAsync(
        EndpointFilterInvocationContext context,
        EndpointFilterDelegate next)
    {
        var tenant = context.HttpContext.RequestServices.GetRequiredService<ITenantContext>();
        if (tenant.IsResolved == false || tenant.TenantId == Guid.Empty)
        {
            return Results.Problem(statusCode: StatusCodes.Status400BadRequest, title: "Tenant context required");
        }

        return await next(context);
    }
}
