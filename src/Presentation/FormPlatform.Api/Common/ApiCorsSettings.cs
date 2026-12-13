namespace FormPlatform.Api.Common;

public sealed class ApiCorsSettings
{
	public const string SectionName = "Cors";

	public List<string> AllowedOrigins { get; set; } = [];
}
