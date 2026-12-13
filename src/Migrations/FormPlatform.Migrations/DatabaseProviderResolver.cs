namespace FormPlatform.Migrations;

public static class DatabaseProviderResolver
{
	private const string ProviderEnvironmentVariableName = "FORMPLATFORM_DATABASE_PROVIDER";
	private const string ProviderConfigurationEnvironmentVariableName = "Database__Provider";
	private const string AppsettingsFileName = "appsettings.json";
	private const string SectionName = "Database";
	private const string KeyName = "Provider";

	public static DatabaseProvider Resolve()
	{
		var explicitProvider = Environment.GetEnvironmentVariable(
			ProviderEnvironmentVariableName);

		if (string.IsNullOrWhiteSpace(explicitProvider) == false)
		{
			return Parse(explicitProvider);
		}

		var configuredProvider = Environment.GetEnvironmentVariable(
			ProviderConfigurationEnvironmentVariableName);

		if (string.IsNullOrWhiteSpace(configuredProvider) == false)
		{
			return Parse(configuredProvider);
		}

		var executableAppsettingsPath = Path.Combine(
			AppContext.BaseDirectory,
			AppsettingsFileName);
		var executableProvider = ConnectionStringResolver.TryReadValue(
			executableAppsettingsPath,
			SectionName,
			KeyName);

		if (string.IsNullOrWhiteSpace(executableProvider) == false)
		{
			return Parse(executableProvider);
		}

		var presentationAppsettingsPath = ConnectionStringResolver.FindPresentationAppsettingsPath();
		string? presentationProvider = null;

		if (presentationAppsettingsPath != null)
		{
			presentationProvider = ConnectionStringResolver.TryReadValue(
				presentationAppsettingsPath,
				SectionName,
				KeyName);
		}

		if (string.IsNullOrWhiteSpace(presentationProvider) == false)
		{
			return Parse(presentationProvider);
		}

		return DatabaseProvider.PostgreSql;
	}

	private static DatabaseProvider Parse(string value)
	{
		if (string.Equals(value, "SqlServer", StringComparison.OrdinalIgnoreCase) == true)
		{
			return DatabaseProvider.SqlServer;
		}

		if (string.Equals(value, "PostgreSql", StringComparison.OrdinalIgnoreCase) == true)
		{
			return DatabaseProvider.PostgreSql;
		}

		throw new InvalidOperationException(
			$"Unknown database provider '{value}'. Supported values are 'PostgreSql' (default) and 'SqlServer'.");
	}
}
