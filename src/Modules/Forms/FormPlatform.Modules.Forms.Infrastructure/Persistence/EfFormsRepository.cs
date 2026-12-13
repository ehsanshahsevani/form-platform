using FormPlatform.Application.Abstractions.Tenancy;
using FormPlatform.Domain.Abstractions;
using FormPlatform.Modules.Forms.Application.Common;
using FormPlatform.Modules.Forms.Application.Forms;
using FormPlatform.Modules.Forms.Domain.Forms;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;

namespace FormPlatform.Modules.Forms.Infrastructure.Persistence;

public sealed class EfFormsRepository(FormDbContext db, ITenantContext tenant) : IFormsRepository
{
	public async Task AddAsync(Form form, CancellationToken cancellationToken)
	{
		EnsureTenantOwns(form.TenantId);
		await db.Forms.AddAsync(form, cancellationToken);
	}

	public void AddVersion(FormVersion version)
	{
		EnsureTenantOwns(version.TenantId);
		
		var parentIsTracked = db.Forms.Local
			.Where(form => form.Id == version.FormId)
			.Where(form => form.TenantId == version.TenantId)
			.Any();

		if (parentIsTracked == false)
		{
			throw new InvalidOperationException("The version parent must be loaded for the resolved tenant.");
		}

		db.Versions.Add(version);
	}

	public async Task<Form?> GetAsync(Guid id, Guid tenantId, CancellationToken cancellationToken)
	{
		if (tenant.IsResolved == false || tenant.TenantId == Guid.Empty || tenantId != tenant.TenantId)
		{
			return null;
		}

		return await db.Forms
			.Include(form => form.Versions)
			.Where(form => form.Id == id)
			.Where(form => form.TenantId == tenant.TenantId)
			.SingleOrDefaultAsync(cancellationToken);
	}

	public async Task<FormVersion?> GetPublishedPublicVersionAsync(
		Guid formId,
		Guid versionId,
		CancellationToken cancellationToken)
	{
		var query =
			from version in db.Versions.IgnoreQueryFilters().AsNoTracking()
			join form in db.Forms.IgnoreQueryFilters().AsNoTracking()
				on new { version.TenantId, version.FormId }
				equals new { form.TenantId, FormId = form.Id }
			where version.FormId == formId
			where version.Id == versionId
			where version.Status == FormVersionStatus.Published
			where version.AccessMode == FormAccessMode.Public
			where form.Status == FormStatus.Active
			select version;

		return await query.SingleOrDefaultAsync(cancellationToken);
	}

	public async Task<IReadOnlyList<Form>> ListAsync(Guid tenantId, CancellationToken cancellationToken)
	{
		if (tenant.IsResolved == false || tenant.TenantId == Guid.Empty || tenantId != tenant.TenantId)
		{
			return [];
		}

		return await db.Forms
			.AsNoTracking()
			.Where(form => form.TenantId == tenant.TenantId)
			.ToListAsync(cancellationToken);
	}

	public async Task SaveChangesAsync(CancellationToken cancellationToken)
	{
		var addedVersions = db.ChangeTracker.Entries<FormVersion>()
			.Where(version => version.State == EntityState.Added)
			.ToList();
		var existingParents = db.ChangeTracker.Entries<Form>()
			.Where(parent => parent.State != EntityState.Added)
			.Where(parent => addedVersions.Any(version => version.Entity.FormId == parent.Entity.Id))
			.ToList();

		foreach (var parent in existingParents)
		{
			parent.Property(form => form.UpdatedAtUtc).IsModified = true;
		}

		try
		{
			await db.SaveChangesAsync(cancellationToken);
		}
		catch (DbUpdateConcurrencyException exception)
		{
			throw new PersistenceConcurrencyException("A concurrent update prevented the operation.", exception);
		}
		catch (DbUpdateException exception)
		{
			if (addedVersions.Count > 0 && IsSqlServerUniqueConstraintConflict(exception))
			{
				throw new PersistenceConcurrencyException("A concurrent draft version creation was detected.", exception);
			}

			if (IsSqlServerUniqueConstraintConflict(exception))
			{
				throw new PersistenceConstraintException("A unique persistence constraint was violated.", exception);
			}

			throw;
		}
	}

	private void EnsureTenantOwns(Guid recordTenantId)
	{
		if (tenant.IsResolved == false || tenant.TenantId == Guid.Empty || recordTenantId != tenant.TenantId)
		{
			throw new InvalidOperationException("The record does not belong to the resolved tenant.");
		}
	}

	private static bool IsSqlServerUniqueConstraintConflict(DbUpdateException exception)
	{
		return exception.InnerException is SqlException { Number: 2601 or 2627 };
	}
}
