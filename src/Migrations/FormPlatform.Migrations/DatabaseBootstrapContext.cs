using Microsoft.EntityFrameworkCore;

namespace FormPlatform.Migrations;

internal sealed class DatabaseBootstrapContext(
	DbContextOptions<DatabaseBootstrapContext> options) : DbContext(options)
{
}
