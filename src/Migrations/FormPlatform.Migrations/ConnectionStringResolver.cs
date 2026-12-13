using System.Text.Json;

namespace FormPlatform.Migrations;

public static class ConnectionStringResolver
{
	private const string ConnectionStringEnvironmentVariableName = "FORMPLATFORM_CONNECTION_STRING";
	private const string FormsConnectionStringEnvironmentVariableName = "ConnectionStrings__Forms";
	private const string AppsettingsFileName = "appsettings.json";
	private const string HostAppsettingsRelativePath = "src/Hosts/FormPlatform.Api/appsettings.json";

	public static string Resolve()
	{
		var explicitConnectionString = Environment.GetEnvironmentVariable(
			ConnectionStringEnvironmentVariableName);

		if (string.IsNullOrWhiteSpace(explicitConnectionString) == false)
		{
			return explicitConnectionString;
		}

		var formsConnectionString = Environment.GetEnvironmentVariable(
			FormsConnectionStringEnvironmentVariableName);

		if (string.IsNullOrWhiteSpace(formsConnectionString) == false)
		{
			return formsConnectionString;
		}

		var executableAppsettingsPath = Path.Combine(
			AppContext.BaseDirectory,
			AppsettingsFileName);
		var executableConnectionString = TryResolveFromFile(executableAppsettingsPath);

		if (string.IsNullOrWhiteSpace(executableConnectionString) == false)
		{
			return executableConnectionString;
		}

		var hostConnectionString = TryResolveFromHostAppsettings();

		if (string.IsNullOrWhiteSpace(hostConnectionString) == false)
		{
			return hostConnectionString;
		}

		throw new InvalidOperationException(
			"A database connection string is required. Set the FORMPLATFORM_CONNECTION_STRING " +
			"environment variable, or configure ConnectionStrings:Forms in appsettings.json " +
			"next to the executable (or in the Host appsettings.json during local development).");
	}

	private static string? TryResolveFromHostAppsettings()
	{
		var appsettingsPath = FindHostAppsettingsPath();

		if (appsettingsPath == null)
		{
			return null;
		}

		return TryResolveFromFile(appsettingsPath);
	}

	private static string? TryResolveFromFile(string path)
	{
		return TryReadValue(
			path,
			"ConnectionStrings",
			"Forms");
	}

	internal static string? TryReadValue(
		string path,
		string section,
		string key)
	{
		if (File.Exists(path) == false)
		{
			return null;
		}

		var json = File.ReadAllText(path);
		using var document = JsonDocument.Parse(json);

		if (document.RootElement.TryGetProperty(section, out var sectionElement) == false)
		{
			return null;
		}

		if (sectionElement.TryGetProperty(key, out var value) == false)
		{
			return null;
		}

		return value.GetString();
	}

	internal static string? FindHostAppsettingsPath()
	{
		var starts = new[]
		{
			Directory.GetCurrentDirectory(),
			AppContext.BaseDirectory
		};

		foreach (var start in starts)
		{
			var directory = new DirectoryInfo(start);

			while (directory != null)
			{
				var candidate = Path.Combine(
					directory.FullName,
					HostAppsettingsRelativePath);

				if (File.Exists(candidate) == true)
				{
					return candidate;
				}

				directory = directory.Parent;
			}
		}

		return null;
	}
}
