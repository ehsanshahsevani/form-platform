using FormPlatform.Application.Abstractions;
using FormPlatform.Application.Abstractions.Tenancy;
using FormPlatform.Modules.Forms.Application.Common;
using FormPlatform.Modules.Forms.Application.Schema;
using FormPlatform.Modules.Forms.Contracts.Common;
using FormPlatform.Modules.Forms.Contracts.Forms;
using FormPlatform.Modules.Forms.Domain.Forms;
using Microsoft.Extensions.Logging;

namespace FormPlatform.Modules.Forms.Application.Forms;

public sealed class FormsService(
	IFormsRepository repository,
	ITenantContext tenant,
	IClock clock,
	IFormSchemaValidator schemaValidator,
	ILogger<FormsService> logger) : IFormsService
{
	public async Task<Result<FormResponse>> CreateAsync(CreateFormRequest request, CancellationToken cancellationToken)
	{
		if (tenant.IsResolved == false || tenant.TenantId == Guid.Empty)
		{
			return Result<FormResponse>.Failure(new Error(TenantErrorCodes.Required, "A tenant context is required."));
		}

		Form form;
		try
		{
			form = Form.Create(
				tenant.TenantId,
				request.Code,
				request.Name,
				request.Description,
				FormStatus.Draft,
				clock.UtcNow);
		}
		catch (ArgumentException)
		{
			return Result<FormResponse>.Failure(new Error(FormErrorCodes.Invalid, "The form data is invalid."));
		}

		await repository.AddAsync(form, cancellationToken);

		try
		{
			await repository.SaveChangesAsync(cancellationToken);
		}
		catch (PersistenceConcurrencyException)
		{
			return Result<FormResponse>.Failure(ConcurrencyError());
		}
		catch (PersistenceConstraintException)
		{
			return Result<FormResponse>.Failure(ConflictError());
		}

		logger.LogInformation(
			"Tenant form created {FormId} for {TenantId}",
			form.Id,
			tenant.TenantId);
		return Result<FormResponse>.Success(Map(form));
	}

	public async Task<Result<FormResponse>> GetAsync(Guid id, CancellationToken cancellationToken)
	{
		if (tenant.IsResolved == false || tenant.TenantId == Guid.Empty)
		{
			return Result<FormResponse>.Failure(new Error(TenantErrorCodes.Required, "A tenant context is required."));
		}

		var form = await repository.GetAsync(id, tenant.TenantId, cancellationToken);
		if (form is null)
		{
			return Result<FormResponse>.Failure(NotFoundError());
		}

		return Result<FormResponse>.Success(Map(form));
	}

	public async Task<Result<FormResponse>> CreatePlatformAsync(
		CreatePlatformFormRequest request,
		CancellationToken cancellationToken)
	{
		Form form;
		try
		{
			form = Form.CreatePlatform(
				request.Code,
				request.Name,
				request.Description,
				request.Namespace,
				request.LocationKey,
				clock.UtcNow);
		}
		catch (ArgumentException)
		{
			return Result<FormResponse>.Failure(new Error(FormErrorCodes.Invalid, "The platform form data is invalid."));
		}

		await repository.AddPlatformAsync(form, cancellationToken);

		try
		{
			await repository.SaveChangesAsync(cancellationToken);
		}
		catch (PersistenceConcurrencyException)
		{
			return Result<FormResponse>.Failure(ConcurrencyError());
		}
		catch (PersistenceConstraintException)
		{
			return Result<FormResponse>.Failure(ConflictError());
		}

		logger.LogInformation(
			"Platform form created {FormId} for {Namespace} and {LocationKey}",
			form.Id,
			form.Namespace,
			form.LocationKey);
		return Result<FormResponse>.Success(Map(form));
	}

	public async Task<Result<FormResponse>> CreateCustomizationAsync(
		Guid platformFormId,
		CancellationToken cancellationToken)
	{
		if (tenant.IsResolved == false || tenant.TenantId == Guid.Empty)
		{
			return Result<FormResponse>.Failure(new Error(TenantErrorCodes.Required, "A tenant context is required."));
		}

		var platformForm = await repository.GetPlatformAsync(platformFormId, cancellationToken);
		var sourceVersion = platformForm?.Versions
			.Where(version => version.Status == FormVersionStatus.Published)
			.OrderByDescending(version => version.VersionNumber)
			.FirstOrDefault();
		if (platformForm is null || platformForm.Status != FormStatus.Active || sourceVersion is null)
		{
			return Result<FormResponse>.Failure(NotFoundError());
		}

		var existing = await repository.GetEffectiveByLocationAsync(
			platformForm.Namespace ?? string.Empty,
			platformForm.LocationKey ?? string.Empty,
			tenant.TenantId,
			cancellationToken);
		if (existing is not null && existing.TenantId == tenant.TenantId)
		{
			return Result<FormResponse>.Failure(ConflictError());
		}

		var customization = Form.CreateCustomization(tenant.TenantId, platformForm, sourceVersion, clock.UtcNow);
		await repository.AddAsync(customization, cancellationToken);
		try
		{
			await repository.SaveChangesAsync(cancellationToken);
		}
		catch (PersistenceConcurrencyException)
		{
			return Result<FormResponse>.Failure(ConcurrencyError());
		}
		catch (PersistenceConstraintException)
		{
			return Result<FormResponse>.Failure(ConflictError());
		}

		logger.LogInformation(
			"Tenant form customization created {FormId} from {PlatformFormId} for {TenantId}",
			customization.Id,
			platformFormId,
			tenant.TenantId);
		return Result<FormResponse>.Success(Map(customization));
	}

	public async Task<Result<FormResponse>> GetPlatformAsync(Guid id, CancellationToken cancellationToken)
	{
		var form = await repository.GetPlatformAsync(id, cancellationToken);
		if (form is null)
		{
			return Result<FormResponse>.Failure(NotFoundError());
		}

		return Result<FormResponse>.Success(Map(form));
	}

	public async Task<Result<IReadOnlyList<FormResponse>>> ListAsync(CancellationToken cancellationToken)
	{
		if (tenant.IsResolved == false || tenant.TenantId == Guid.Empty)
		{
			return Result<IReadOnlyList<FormResponse>>.Failure(new Error(TenantErrorCodes.Required, "A tenant context is required."));
		}

		var forms = await repository.ListAsync(tenant.TenantId, cancellationToken);
		var responses = forms.Select(Map).ToList();
		return Result<IReadOnlyList<FormResponse>>.Success(responses);
	}

	public async Task<Result<IReadOnlyList<FormResponse>>> ListPlatformAsync(CancellationToken cancellationToken)
	{
		var forms = await repository.ListPlatformAsync(cancellationToken);
		var responses = forms
			.Where(form => form.Status == FormStatus.Active)
			.Where(form => form.Versions.Any(version => version.Status == FormVersionStatus.Published))
			.Select(Map)
			.ToList();
		return Result<IReadOnlyList<FormResponse>>.Success(responses);
	}

	public async Task<Result<IReadOnlyList<VersionResponse>>> ListPlatformVersionsAsync(
		Guid formId,
		CancellationToken cancellationToken)
	{
		var form = await repository.GetPlatformAsync(formId, cancellationToken);
		if (form is null)
		{
			return Result<IReadOnlyList<VersionResponse>>.Failure(NotFoundError());
		}

		var versions = form.Versions
			.OrderBy(version => version.VersionNumber)
			.Select(Map)
			.ToList();
		return Result<IReadOnlyList<VersionResponse>>.Success(versions);
	}

	public async Task<Result<VersionResponse>> GetVersionAsync(Guid formId, Guid versionId, CancellationToken cancellationToken)
	{
		if (tenant.IsResolved == false || tenant.TenantId == Guid.Empty)
		{
			return Result<VersionResponse>.Failure(new Error(TenantErrorCodes.Required, "A tenant context is required."));
		}

		var form = await repository.GetAsync(formId, tenant.TenantId, cancellationToken);
		var version = form?.Versions.SingleOrDefault(item => item.Id == versionId);
		if (form is null || version is null)
		{
			return Result<VersionResponse>.Failure(NotFoundError());
		}

		return Result<VersionResponse>.Success(Map(version));
	}

	public async Task<Result<VersionResponse>> GetPublicVersionAsync(
		Guid formId,
		Guid versionId,
		CancellationToken cancellationToken)
	{
		var version = await repository.GetPublishedPublicVersionAsync(formId, versionId, cancellationToken);
		if (version is null)
		{
			return Result<VersionResponse>.Failure(NotFoundError());
		}

		return Result<VersionResponse>.Success(Map(version));
	}

	public async Task<Result<VersionResponse>> GetAuthenticatedIntegrationVersionAsync(
		Guid formId,
		Guid versionId,
		CancellationToken cancellationToken)
	{
		if (tenant.IsResolved == false || tenant.TenantId == Guid.Empty)
		{
			return Result<VersionResponse>.Failure(new Error(TenantErrorCodes.Required, "A tenant context is required."));
		}
		var form = await GetRuntimeFormAsync(formId, cancellationToken);
		var version = form?.Versions.SingleOrDefault(item => item.Id == versionId);
		if (form is null
			|| form.Status != FormStatus.Active
			|| version is null
			|| version.Status != FormVersionStatus.Published
			|| version.AccessMode != FormAccessMode.AuthenticatedIntegration)
		{
			return Result<VersionResponse>.Failure(NotFoundError());
		}

		return Result<VersionResponse>.Success(Map(version));
	}

	public async Task<Result<VersionResponse>> GetRuntimeVersionAsync(
		Guid formId,
		CancellationToken cancellationToken)
	{
		if (tenant.IsResolved == false || tenant.TenantId == Guid.Empty)
		{
			return Result<VersionResponse>.Failure(new Error(TenantErrorCodes.Required, "A tenant context is required."));
		}

		var form = await GetRuntimeFormAsync(formId, cancellationToken);
		var version = form?.Versions
			.Where(item => item.Status == FormVersionStatus.Published)
			.Where(item => item.AccessMode == FormAccessMode.AuthenticatedIntegration)
			.OrderByDescending(item => item.VersionNumber)
			.FirstOrDefault();
		if (form is null || form.Status != FormStatus.Active || version is null)
		{
			return Result<VersionResponse>.Failure(NotFoundError());
		}

		return Result<VersionResponse>.Success(Map(version));
	}

	public async Task<Result<VersionResponse>> GetRuntimeVersionByLocationAsync(
		string @namespace,
		string locationKey,
		CancellationToken cancellationToken)
	{
		if (tenant.IsResolved == false || tenant.TenantId == Guid.Empty)
		{
			return Result<VersionResponse>.Failure(new Error(TenantErrorCodes.Required, "A tenant context is required."));
		}

		if (string.IsNullOrWhiteSpace(@namespace) == true || string.IsNullOrWhiteSpace(locationKey) == true)
		{
			return Result<VersionResponse>.Failure(new Error(FormErrorCodes.Invalid, "Namespace and location key are required."));
		}

		var form = await repository.GetEffectiveByLocationAsync(
			@namespace.Trim().ToLowerInvariant(),
			locationKey.Trim().ToLowerInvariant(),
			tenant.TenantId,
			cancellationToken);
		if (form?.BaseFormId is not null)
		{
			var customizationVersion = GetLatestRuntimeVersion(form);
			if (customizationVersion is not null && form.Status == FormStatus.Active)
			{
				return Result<VersionResponse>.Success(Map(customizationVersion));
			}

			form = await repository.GetPlatformAsync(form.BaseFormId.Value, cancellationToken);
		}

		var version = form is null ? null : GetLatestRuntimeVersion(form);
		if (form is null || form.Status != FormStatus.Active || version is null)
		{
			return Result<VersionResponse>.Failure(NotFoundError());
		}

		return Result<VersionResponse>.Success(Map(version));
	}

	public async Task<Result<VersionResponse>> CreateVersionAsync(
		Guid formId,
		string? schema,
		string accessMode,
		CancellationToken cancellationToken)
	{
		if (tenant.IsResolved == false || tenant.TenantId == Guid.Empty)
		{
			return Result<VersionResponse>.Failure(new Error(TenantErrorCodes.Required, "A tenant context is required."));
		}

		var form = await repository.GetAsync(formId, tenant.TenantId, cancellationToken);
		if (form is null)
		{
			return Result<VersionResponse>.Failure(NotFoundError());
		}

		if (Enum.TryParse<FormAccessMode>(accessMode, true, out var parsedAccessMode) == false
			|| Enum.IsDefined(parsedAccessMode) == false)
		{
			return Result<VersionResponse>.Failure(
				new Error(FormErrorCodes.Invalid, "The form access mode is invalid."));
		}

		if (form.BaseFormId.HasValue == true
			&& parsedAccessMode != FormAccessMode.AuthenticatedIntegration)
		{
			return Result<VersionResponse>.Failure(
				new Error(FormErrorCodes.Invalid, "Shared form customizations require authenticated respondent access."));
		}

		if (schema is not null)
		{
			var validation = schemaValidator.ValidateDraft(schema);
			if (validation.IsValid == false)
			{
				return Result<VersionResponse>.Failure(ToSchemaError(validation.Errors));
			}
		}

		var version = form.CreateDraftVersion(clock.UtcNow, parsedAccessMode);
		if (schema is not null)
		{
			version.UpdateSchema(schema);
		}

		repository.AddVersion(version);
		try
		{
			await repository.SaveChangesAsync(cancellationToken);
		}
		catch (PersistenceConcurrencyException)
		{
			return Result<VersionResponse>.Failure(ConcurrencyError());
		}
		catch (PersistenceConstraintException)
		{
			return Result<VersionResponse>.Failure(ConflictError());
		}

		logger.LogInformation(
			"Tenant form version created {FormId} {FormVersionId} for {TenantId}",
			form.Id,
			version.Id,
			tenant.TenantId);
		return Result<VersionResponse>.Success(Map(version));
	}

	public async Task<Result<VersionResponse>> UpdateVersionAsync(
		Guid formId,
		Guid versionId,
		string? schema,
		CancellationToken cancellationToken)
	{
		if (tenant.IsResolved == false || tenant.TenantId == Guid.Empty)
		{
			return Result<VersionResponse>.Failure(new Error(TenantErrorCodes.Required, "A tenant context is required."));
		}

		var form = await repository.GetAsync(formId, tenant.TenantId, cancellationToken);
		var version = form?.Versions.SingleOrDefault(item => item.Id == versionId);
		if (form is null || version is null)
		{
			return Result<VersionResponse>.Failure(NotFoundError());
		}

		if (version.Status != FormVersionStatus.Draft)
		{
			return Result<VersionResponse>.Failure(InvalidTransitionError());
		}

		var validation = schemaValidator.ValidateDraft(schema);
		if (validation.IsValid == false)
		{
			return Result<VersionResponse>.Failure(ToSchemaError(validation.Errors));
		}

		version.UpdateSchema(schema ?? string.Empty);
		try
		{
			await repository.SaveChangesAsync(cancellationToken);
		}
		catch (PersistenceConcurrencyException)
		{
			return Result<VersionResponse>.Failure(VersionConcurrencyError());
		}

		return Result<VersionResponse>.Success(Map(version));
	}

	public async Task<Result<VersionResponse>> PublishAsync(Guid formId, Guid versionId, CancellationToken cancellationToken)
	{
		if (tenant.IsResolved == false || tenant.TenantId == Guid.Empty)
		{
			return Result<VersionResponse>.Failure(new Error(TenantErrorCodes.Required, "A tenant context is required."));
		}

		var form = await repository.GetAsync(formId, tenant.TenantId, cancellationToken);
		var version = form?.Versions.SingleOrDefault(item => item.Id == versionId);
		if (form is null || version is null)
		{
			return Result<VersionResponse>.Failure(NotFoundError());
		}

		var validation = schemaValidator.ValidateForPublish(version.Schema);
		if (validation.IsValid == false)
		{
			return Result<VersionResponse>.Failure(ToSchemaError(validation.Errors));
		}
		try
		{
			var publishedAtUtc = clock.UtcNow;
			version.Publish(publishedAtUtc);
			form.Activate(publishedAtUtc);
			await repository.SaveChangesAsync(cancellationToken);
		}
		catch (InvalidOperationException)
		{
			return Result<VersionResponse>.Failure(InvalidTransitionError());
		}
		catch (PersistenceConcurrencyException)
		{
			return Result<VersionResponse>.Failure(ConcurrencyError());
		}

		logger.LogInformation(
			"Tenant form version published {FormId} {FormVersionId} for {TenantId}",
			form.Id,
			version.Id,
			tenant.TenantId);
		return Result<VersionResponse>.Success(Map(version));
	}

	public async Task<Result<VersionResponse>> CreatePlatformVersionAsync(
		Guid formId,
		string? schema,
		CancellationToken cancellationToken)
	{
		var form = await repository.GetPlatformAsync(formId, cancellationToken);
		if (form is null)
		{
			return Result<VersionResponse>.Failure(NotFoundError());
		}

		if (schema is not null)
		{
			var validation = schemaValidator.ValidateDraft(schema);
			if (validation.IsValid == false)
			{
				return Result<VersionResponse>.Failure(ToSchemaError(validation.Errors));
			}
		}

		var version = form.CreateDraftVersion(clock.UtcNow, FormAccessMode.AuthenticatedIntegration);
		if (schema is not null)
		{
			version.UpdateSchema(schema);
		}

		repository.AddPlatformVersion(version);
		try
		{
			await repository.SaveChangesAsync(cancellationToken);
		}
		catch (PersistenceConcurrencyException)
		{
			return Result<VersionResponse>.Failure(ConcurrencyError());
		}
		catch (PersistenceConstraintException)
		{
			return Result<VersionResponse>.Failure(ConflictError());
		}

		return Result<VersionResponse>.Success(Map(version));
	}

	public async Task<Result<VersionResponse>> UpdatePlatformVersionAsync(
		Guid formId,
		Guid versionId,
		string? schema,
		CancellationToken cancellationToken)
	{
		var form = await repository.GetPlatformAsync(formId, cancellationToken);
		var version = form?.Versions.SingleOrDefault(item => item.Id == versionId);
		if (form is null || version is null)
		{
			return Result<VersionResponse>.Failure(NotFoundError());
		}

		if (version.Status != FormVersionStatus.Draft)
		{
			return Result<VersionResponse>.Failure(InvalidTransitionError());
		}

		var validation = schemaValidator.ValidateDraft(schema);
		if (validation.IsValid == false)
		{
			return Result<VersionResponse>.Failure(ToSchemaError(validation.Errors));
		}

		version.UpdateSchema(schema ?? string.Empty);
		try
		{
			await repository.SaveChangesAsync(cancellationToken);
		}
		catch (PersistenceConcurrencyException)
		{
			return Result<VersionResponse>.Failure(VersionConcurrencyError());
		}

		return Result<VersionResponse>.Success(Map(version));
	}

	public async Task<Result<VersionResponse>> PublishPlatformVersionAsync(
		Guid formId,
		Guid versionId,
		CancellationToken cancellationToken)
	{
		var form = await repository.GetPlatformAsync(formId, cancellationToken);
		var version = form?.Versions.SingleOrDefault(item => item.Id == versionId);
		if (form is null || version is null)
		{
			return Result<VersionResponse>.Failure(NotFoundError());
		}

		var validation = schemaValidator.ValidateForPublish(version.Schema);
		if (validation.IsValid == false)
		{
			return Result<VersionResponse>.Failure(ToSchemaError(validation.Errors));
		}

		try
		{
			var publishedAtUtc = clock.UtcNow;
			version.Publish(publishedAtUtc);
			form.Activate(publishedAtUtc);
			await repository.SaveChangesAsync(cancellationToken);
		}
		catch (InvalidOperationException)
		{
			return Result<VersionResponse>.Failure(InvalidTransitionError());
		}
		catch (PersistenceConcurrencyException)
		{
			return Result<VersionResponse>.Failure(ConcurrencyError());
		}

		logger.LogInformation(
			"Platform form version published {FormId} {FormVersionId}",
			form.Id,
			version.Id);
		return Result<VersionResponse>.Success(Map(version));
	}

	private async Task<Form?> GetRuntimeFormAsync(Guid formId, CancellationToken cancellationToken)
	{
		var form = await repository.GetEffectiveAsync(formId, tenant.TenantId, cancellationToken);
		if (form is null)
		{
			return null;
		}

		if (form.BaseFormId.HasValue == false)
		{
			return form;
		}

		var customizationVersion = GetLatestRuntimeVersion(form);
		if (form.Status == FormStatus.Active && customizationVersion is not null)
		{
			return form;
		}

		return await repository.GetPlatformAsync(form.BaseFormId.Value, cancellationToken);
	}

	private static FormVersion? GetLatestRuntimeVersion(Form form)
	{
		return form.Versions
			.Where(item => item.Status == FormVersionStatus.Published)
			.Where(item => item.AccessMode == FormAccessMode.AuthenticatedIntegration)
			.OrderByDescending(item => item.VersionNumber)
			.FirstOrDefault();
	}

	private static Error NotFoundError()
	{
		return new Error(FormErrorCodes.NotFound, "The requested form or version was not found.");
	}

	private static Error ToSchemaError(IReadOnlyList<SchemaValidationIssue> errors)
	{
		var details = errors
			.Select(error => new ErrorDetail(error.Code, error.Path, error.Message))
			.ToArray();
		return new Error(FormErrorCodes.InvalidSchema, "The form schema is invalid.", details);
	}

	private static Error ConcurrencyError()
	{
		return new Error(FormErrorCodes.ConcurrencyConflict, "The form changed concurrently. Reload and retry.");
	}

	private static Error VersionConcurrencyError()
	{
		return new Error(FormErrorCodes.ConcurrencyConflict, "The form version changed concurrently. Reload and retry.");
	}

	private static Error InvalidTransitionError()
	{
		return new Error(FormErrorCodes.InvalidTransition, "The version cannot be changed in its current state.");
	}

	private static Error ConflictError()
	{
		return new Error(FormErrorCodes.Conflict, "A unique form code or version number is already in use.");
	}

	private static FormResponse Map(Form form)
	{
		return new FormResponse(
			form.Id,
			form.TenantId,
			form.Code,
			form.Name,
			form.Description,
			form.Status.ToString(),
			form.CreatedAtUtc,
			form.UpdatedAtUtc,
			form.Namespace,
			form.LocationKey,
			form.BaseFormId,
			form.BaseFormVersionId);
	}

	private static VersionResponse Map(FormVersion version)
	{
		return new VersionResponse(
			version.Id,
			version.FormId,
			version.VersionNumber,
			version.SchemaVersion,
			version.Status.ToString(),
			version.AccessMode.ToString(),
			version.Schema,
			version.CreatedAtUtc,
			version.PublishedAtUtc);
	}
}
