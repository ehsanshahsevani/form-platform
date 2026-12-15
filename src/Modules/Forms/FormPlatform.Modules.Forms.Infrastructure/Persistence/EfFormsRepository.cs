using FormPlatform.Application.Abstractions.Tenancy;
using FormPlatform.Domain.Abstractions;
using FormPlatform.Modules.Forms.Application.Common;
using FormPlatform.Modules.Forms.Application.Forms;
using FormPlatform.Modules.Forms.Domain.Forms;
using Microsoft.EntityFrameworkCore;
using Npgsql;

namespace FormPlatform.Modules.Forms.Infrastructure.Persistence;

public sealed class EfFormsRepository(FormDbContext db, ITenantContext tenant) : IFormsRepository
{
	public async Task AddAsync(Form form, CancellationToken cancellationToken)
	{
		EnsureTenantOwns(form.TenantId);
		await db.Forms.AddAsync(form, cancellationToken);
	}

	public async Task AddPlatformAsync(Form form, CancellationToken cancellationToken)
	{
		if (form.TenantId is not null || string.IsNullOrWhiteSpace(form.Namespace) == true
			|| string.IsNullOrWhiteSpace(form.LocationKey) == true)
		{
			throw new InvalidOperationException("A platform form must have a namespace and location key and no tenant owner.");
		}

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

	public void AddPlatformVersion(FormVersion version)
	{
		if (version.TenantId is not null)
		{
			throw new InvalidOperationException("A platform form version cannot have a tenant owner.");
		}

		var parentIsTracked = db.Forms.Local
			.Where(form => form.Id == version.FormId)
			.Where(form => form.TenantId == null)
			.Any();

		if (parentIsTracked == false)
		{
			throw new InvalidOperationException("The platform form parent must be loaded.");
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

	public async Task<Form?> GetPlatformAsync(Guid id, CancellationToken cancellationToken)
	{
		return await db.Forms
			.IgnoreQueryFilters()
			.Include(form => form.Versions)
			.Where(form => form.TenantId == null)
			.Where(form => form.Id == id)
			.SingleOrDefaultAsync(cancellationToken);
	}

	public async Task<Form?> GetPlatformByLocationAsync(
		string @namespace,
		string locationKey,
		CancellationToken cancellationToken)
	{
		return await db.Forms
			.IgnoreQueryFilters()
			.Include(form => form.Versions)
			.Where(form => form.TenantId == null)
			.Where(form => form.Namespace == @namespace)
			.Where(form => form.LocationKey == locationKey)
			.SingleOrDefaultAsync(cancellationToken);
	}

	public async Task<Form?> GetEffectiveAsync(Guid id, Guid tenantId, CancellationToken cancellationToken)
	{
		if (tenant.IsResolved == false || tenant.TenantId != tenantId)
		{
			return null;
		}

		var tenantForm = await db.Forms
			.Include(form => form.Versions)
			.Where(form => form.TenantId == tenantId)
			.Where(form => form.Id == id)
			.SingleOrDefaultAsync(cancellationToken);

		if (tenantForm is not null)
		{
			return tenantForm;
		}

		var platformForm = await db.Forms
			.Include(form => form.Versions)
			.Where(form => form.TenantId == null)
			.Where(form => form.Id == id)
			.SingleOrDefaultAsync(cancellationToken);

		if (platformForm is null)
		{
			return null;
		}

		var customization = await db.Forms
			.Include(form => form.Versions)
			.Where(form => form.TenantId == tenantId)
			.Where(form => form.BaseFormId == id)
			.SingleOrDefaultAsync(cancellationToken);

		return customization ?? platformForm;
	}

	public async Task<Form?> GetEffectiveByLocationAsync(
		string @namespace,
		string locationKey,
		Guid tenantId,
		CancellationToken cancellationToken)
	{
		if (tenant.IsResolved == false || tenant.TenantId != tenantId)
		{
			return null;
		}

		var customization = await db.Forms
			.Include(form => form.Versions)
			.Where(form => form.TenantId == tenantId)
			.Where(form => form.Namespace == @namespace)
			.Where(form => form.LocationKey == locationKey)
			.SingleOrDefaultAsync(cancellationToken);

		if (customization is not null)
		{
			return customization;
		}

		return await db.Forms
			.Include(form => form.Versions)
			.Where(form => form.TenantId == null)
			.Where(form => form.Namespace == @namespace)
			.Where(form => form.LocationKey == locationKey)
			.SingleOrDefaultAsync(cancellationToken);
	}

	public async Task<FormVersion?> GetVersionByIdAsync(
		Guid formId,
		Guid versionId,
		Guid tenantId,
		CancellationToken cancellationToken)
	{
		if (tenant.IsResolved == false || tenant.TenantId != tenantId)
		{
			return null;
		}

		return await db.Versions
			.AsNoTracking()
			.Where(version => version.FormId == formId)
			.Where(version => version.Id == versionId)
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
				on version.FormId
				equals form.Id
			where version.FormId == formId
			where version.Id == versionId
			where version.TenantId != null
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

	public async Task<IReadOnlyList<Form>> ListPlatformAsync(CancellationToken cancellationToken)
	{
		return await db.Forms
			.IgnoreQueryFilters()
			.AsNoTracking()
			.Include(form => form.Versions)
			.Where(form => form.TenantId == null)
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
			if (addedVersions.Count > 0 && IsUniqueConstraintConflict(exception))
			{
				throw new PersistenceConcurrencyException("A concurrent draft version creation was detected.", exception);
			}

			if (IsUniqueConstraintConflict(exception))
			{
				throw new PersistenceConstraintException("A unique persistence constraint was violated.", exception);
			}

			throw;
		}
	}

	private void EnsureTenantOwns(Guid? recordTenantId)
	{
		if (recordTenantId is null || tenant.IsResolved == false || tenant.TenantId == Guid.Empty || recordTenantId != tenant.TenantId)
		{
			throw new InvalidOperationException("The record does not belong to the resolved tenant.");
		}
	}

	private static bool IsUniqueConstraintConflict(DbUpdateException exception)
	{
		return exception.InnerException is PostgresException { SqlState: PostgresErrorCodes.UniqueViolation };
	}
}
