using FormPlatform.Application.Abstractions.Tenancy;
using FormPlatform.Domain.Abstractions;
using FormPlatform.Modules.Forms.Domain.Forms;
using FormPlatform.Modules.Forms.Domain.Submissions;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.ChangeTracking;

namespace FormPlatform.Modules.Forms.Infrastructure.Persistence;

public sealed class FormDbContext(DbContextOptions<FormDbContext> options, ITenantContext tenant) : DbContext(options)
{
	public DbSet<Form> Forms
	{
		get
		{
			return Set<Form>();
		}
	}

	public DbSet<FormVersion> Versions
	{
		get
		{
			return Set<FormVersion>();
		}
	}

	public DbSet<Submission> Submissions
	{
		get
		{
			return Set<Submission>();
		}
	}

	protected override void OnModelCreating(ModelBuilder modelBuilder)
	{
		modelBuilder.ApplyConfiguration(new FormConfiguration());
		modelBuilder.ApplyConfiguration(new FormVersionConfiguration());
		modelBuilder.ApplyConfiguration(new SubmissionConfiguration());
		modelBuilder.Entity<Form>()
			.HasQueryFilter("TenantScope", form => form.TenantId == null || tenant.IsResolved && form.TenantId == tenant.TenantId);
		modelBuilder.Entity<FormVersion>()
			.HasQueryFilter("TenantScope", version => version.TenantId == null || tenant.IsResolved && version.TenantId == tenant.TenantId);
		modelBuilder.Entity<Submission>()
			.HasQueryFilter("ResolvedTenantContext", submission => tenant.IsResolved)
			.HasQueryFilter("TenantScope", submission => submission.TenantId == tenant.TenantId);
	}

	public override int SaveChanges(bool acceptAllChangesOnSuccess)
	{
		ValidateVersionChanges();
		return base.SaveChanges(acceptAllChangesOnSuccess);
	}

	public override Task<int> SaveChangesAsync(bool acceptAllChangesOnSuccess, CancellationToken cancellationToken = default)
	{
		ValidateVersionChanges();
		return base.SaveChangesAsync(acceptAllChangesOnSuccess, cancellationToken);
	}

	private void ValidateVersionChanges()
	{
		foreach (var entry in ChangeTracker.Entries<FormVersion>())
		{
			var currentStatus = entry.Property(version => version.Status).CurrentValue;
			var publishedAt = entry.Property(version => version.PublishedAtUtc).CurrentValue;
			var accessMode = entry.Property(version => version.AccessMode).CurrentValue;
			if (Enum.IsDefined(currentStatus) == false ||
				Enum.IsDefined(accessMode) == false ||
				(currentStatus == FormVersionStatus.Draft && publishedAt is not null) ||
				(currentStatus != FormVersionStatus.Draft && publishedAt is null))
			{
				throw new InvalidOperationException("The version publication state is inconsistent.");
			}

			if (entry.State == EntityState.Added)
			{
				continue;
			}

			if (entry.State != EntityState.Modified)
			{
				continue;
			}

			var originalStatus = entry.Property(version => version.Status).OriginalValue;
			var allowedRetirement = originalStatus == FormVersionStatus.Published && currentStatus == FormVersionStatus.Retired;
			var immutablePropertiesChanged = HasChanged(entry, version => version.FormId) ||
				HasChanged(entry, version => version.TenantId) ||
				HasChanged(entry, version => version.VersionNumber) ||
				HasChanged(entry, version => version.AccessMode) ||
				HasChanged(entry, version => version.SchemaVersion) ||
				HasChanged(entry, version => version.CreatedAtUtc);

			if (immutablePropertiesChanged ||
				(originalStatus != FormVersionStatus.Draft && HasChanged(entry, version => version.Schema)) ||
				(originalStatus != FormVersionStatus.Draft && HasChanged(entry, version => version.PublishedAtUtc)) ||
				(originalStatus != FormVersionStatus.Draft && currentStatus != originalStatus && allowedRetirement == false) ||
				(originalStatus == FormVersionStatus.Draft && currentStatus == FormVersionStatus.Retired))
			{
				throw new InvalidOperationException("Persisted versions can only change while draft, and published versions may only be retired.");
			}
		}
	}

	private static bool HasChanged<TValue>(EntityEntry<FormVersion> entry, System.Linq.Expressions.Expression<Func<FormVersion, TValue>> propertyExpression)
	{
		var property = entry.Property(propertyExpression);
		return EqualityComparer<TValue>.Default.Equals(property.OriginalValue, property.CurrentValue) == false;
	}
}
