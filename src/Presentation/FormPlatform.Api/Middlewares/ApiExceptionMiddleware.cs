using System.Diagnostics;
using FormPlatform.Api.Common;

namespace FormPlatform.Api.Middlewares;

internal sealed class ApiExceptionMiddleware(RequestDelegate next, ILogger<ApiExceptionMiddleware> logger)
{
	public async Task InvokeAsync(HttpContext context)
	{
		try
		{
			await next(context);
		}
		catch (Exception exception)
		{
			var traceId = Activity.Current?.TraceId.ToString() ?? context.TraceIdentifier;
			logger.LogError(
				exception,
				"Unhandled API error for trace {TraceId}",
				traceId);

			if (context.Response.HasStarted == false)
			{
				context.Response.Clear();
				await ApiProblemResponses.ForStatusCode(
					StatusCodes.Status500InternalServerError).ExecuteAsync(context);
			}
		}
	}
}
