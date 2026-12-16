using FormPlatform.Identity.Domain.Users;
using Microsoft.EntityFrameworkCore;

namespace FormPlatform.Identity.Infrastructure.Persistence;

public sealed class IdentityDbContext(DbContextOptions<IdentityDbContext> options) : DbContext(options)
{
	public DbSet<PlatformUser> PlatformUsers
	{
		get
		{
			return Set<PlatformUser>();
		}
	}

	public DbSet<ExternalPlatformIdentityRecord> ExternalPlatformIdentities
	{
		get
		{
			return Set<ExternalPlatformIdentityRecord>();
		}
	}

	public DbSet<PlatformCredentialRecord> Credentials
	{
		get
		{
			return Set<PlatformCredentialRecord>();
		}
	}

	public DbSet<AuthenticationSessionRecord> Sessions
	{
		get
		{
			return Set<AuthenticationSessionRecord>();
		}
	}

	public DbSet<AuthenticationRefreshTokenRecord> RefreshTokens
	{
		get
		{
			return Set<AuthenticationRefreshTokenRecord>();
		}
	}

	public DbSet<SelectionTicketRecord> SelectionTickets
	{
		get
		{
			return Set<SelectionTicketRecord>();
		}

	}

	public DbSet<OtpChallengeRecord> OtpChallenges
	{
		get
		{
			return Set<OtpChallengeRecord>();
		}
	}

	protected override void OnModelCreating(ModelBuilder modelBuilder)
	{
		modelBuilder.ApplyConfigurationsFromAssembly(typeof(IdentityDbContext).Assembly);
	}
}
