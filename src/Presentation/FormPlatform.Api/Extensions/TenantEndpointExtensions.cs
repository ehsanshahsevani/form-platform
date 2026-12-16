using FormPlatform.Application.Abstractions.Tenancy;
using FormPlatform.Api.Common;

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
            return ApiProblemResponses.Create(
                StatusCodes.Status400BadRequest,
                "tenant.context.required",
                "The request is invalid.",
                "Tenant context is required.");
        }

        return await next(context);
    }
}
