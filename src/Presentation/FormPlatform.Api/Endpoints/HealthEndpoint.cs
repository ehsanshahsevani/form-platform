namespace FormPlatform.Api.Endpoints;

internal static class HealthEndpoint
{
	public static IResult GetHealth()
	{
		return Results.Ok(new { status = "healthy" });
	}
}
