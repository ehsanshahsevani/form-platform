namespace FormPlatform.Migrations;

internal static class MigrationSql
{
	internal static DatabaseProvider Current { get; set; } = DatabaseProvider.PostgreSql;

	internal static bool IsSqlServer
	{
		get
		{
			return Current == DatabaseProvider.SqlServer;
		}
	}

	internal static string Quote(string identifier)
	{
		if (IsSqlServer == true)
		{
			return $"[{identifier}]";
		}

		return $"\"{identifier}\"";
	}
}
