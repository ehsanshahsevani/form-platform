using FormPlatform.Domain.Abstractions;
using FormPlatform.Modules.Forms.Domain.Schema;

namespace FormPlatform.Modules.Forms.Domain.Forms;

public enum FormStatus
{
	Draft,
	Active,
	Archived
}

public enum FormVersionStatus
{
	Draft,
	Published,
	Retired
}

public sealed class Form : AggregateRoot<Guid>
{
	private readonly List<FormVersion> _versions = [];

	private Form(
		Guid id,
		Guid? tenantId,
		string code,
		string name,
		string? description,
		FormStatus status,
		DateTime now,
		string? @namespace = null,
		string? locationKey = null,
		Guid? baseFormId = null,
		Guid? baseFormVersionId = null) : base(id)
	{
		TenantId = tenantId;
		Code = code;
		Name = name;
		Description = description;
		Status = status;
		CreatedAtUtc = now;
		UpdatedAtUtc = now;
		Namespace = @namespace;
		LocationKey = locationKey;
		BaseFormId = baseFormId;
		BaseFormVersionId = baseFormVersionId;
	}

	private Form() : base(Guid.Empty)
	{
		Code = string.Empty;
		Name = string.Empty;
	}

	public Guid? TenantId { get; private set; }
	public string Code { get; private set; }
	public string Name { get; private set; }
	public string? Description { get; private set; }
	public FormStatus Status { get; private set; }
	public DateTime CreatedAtUtc { get; private set; }
	public DateTime UpdatedAtUtc { get; private set; }
	public string? Namespace { get; private set; }
	public string? LocationKey { get; private set; }
	public Guid? BaseFormId { get; private set; }
	public Guid? BaseFormVersionId { get; private set; }
	public IReadOnlyCollection<FormVersion> Versions
	{
		get
		{
			return _versions.AsReadOnly();
		}
	}

	public static Form Create(Guid tenantId, string? code, string? name, string? description, FormStatus status, DateTime now)
	{
		if (tenantId == Guid.Empty)
		{
			throw new ArgumentException("A valid tenant is required.", nameof(tenantId));
		}

		if (string.IsNullOrWhiteSpace(code))
		{
			throw new ArgumentException("Code cannot be empty.", nameof(code));
		}

		if (string.IsNullOrWhiteSpace(name))
		{
			throw new ArgumentException("Name cannot be empty.", nameof(name));
		}

		if (Enum.IsDefined(status) == false)
		{
			throw new ArgumentOutOfRangeException(nameof(status));
		}

		return new Form(Guid.NewGuid(), tenantId, code.Trim(), name.Trim(), description?.Trim(), status, now);
	}

	public static Form CreatePlatform(
		string? code,
		string? name,
		string? description,
		string? @namespace,
		string? locationKey,
		DateTime now)
	{
		if (string.IsNullOrWhiteSpace(code))
		{
			throw new ArgumentException("Code cannot be empty.", nameof(code));
		}

		if (string.IsNullOrWhiteSpace(name))
		{
			throw new ArgumentException("Name cannot be empty.", nameof(name));
		}

		if (string.IsNullOrWhiteSpace(@namespace))
		{
			throw new ArgumentException("Namespace cannot be empty.", nameof(@namespace));
		}

		if (string.IsNullOrWhiteSpace(locationKey))
		{
			throw new ArgumentException("Location key cannot be empty.", nameof(locationKey));
		}

		if (code.Trim().Length > 100 || name.Trim().Length > 200
			|| @namespace.Trim().Length > 100 || locationKey.Trim().Length > 200)
		{
			throw new ArgumentException("A platform form field exceeds its maximum length.");
		}

		return new Form(
			Guid.NewGuid(),
			null,
			code.Trim(),
			name.Trim(),
			description?.Trim(),
			FormStatus.Draft,
			now,
			@namespace.Trim().ToLowerInvariant(),
			locationKey.Trim().ToLowerInvariant());
	}

	public static Form CreateCustomization(
		Guid tenantId,
		Form platformForm,
		FormVersion sourceVersion,
		DateTime now)
	{
		if (tenantId == Guid.Empty || platformForm.TenantId is not null || sourceVersion.TenantId is not null
			|| sourceVersion.FormId != platformForm.Id || sourceVersion.Status != FormVersionStatus.Published)
		{
			throw new ArgumentException("A published platform form version and valid tenant are required.");
		}

		var form = new Form(
			Guid.NewGuid(),
			tenantId,
			$"base-{platformForm.Id:N}",
			platformForm.Name,
			platformForm.Description,
			FormStatus.Draft,
			now,
			platformForm.Namespace,
			platformForm.LocationKey,
			platformForm.Id,
			sourceVersion.Id);

		var version =
			form.CreateDraftVersion(now, sourceVersion.AccessMode);

		version.UpdateSchema(sourceVersion.Schema);

		return form;
	}

	public FormVersion CreateDraftVersion(
		DateTime now,
		FormAccessMode accessMode = FormAccessMode.AuthenticatedIntegration)
	{
		if (Enum.IsDefined(accessMode) == false)
		{
			throw new ArgumentOutOfRangeException(nameof(accessMode));
		}

		var nextVersionNumber = _versions.Count == 0
			? 1
			: _versions.Max(version => version.VersionNumber) + 1;

		var version = FormVersion.Create(Id, TenantId, nextVersionNumber, accessMode, now);

		_versions.Add(version);

		UpdatedAtUtc = now;

		return version;
	}

	public void Activate(DateTime now)
	{
		if (Status == FormStatus.Archived)
		{
			throw new InvalidOperationException("An archived form cannot be activated.");
		}

		Status = FormStatus.Active;
		UpdatedAtUtc = now;
	}
}

public sealed class FormVersion : Entity<Guid>
{
	private FormVersion(
		Guid id,
		Guid formId,
		Guid? tenantId,
		int number,
		FormAccessMode accessMode,
		DateTime now) : base(id)
	{
		FormId = formId;
		TenantId = tenantId;
		VersionNumber = number;
		AccessMode = accessMode;
		SchemaVersion = SchemaDocument.CurrentSchemaVersion;
		Status = FormVersionStatus.Draft;
		Schema = "{\"schemaVersion\":2,\"metadata\":{},\"pages\":[]}";
		CreatedAtUtc = now;
	}

	private FormVersion() : base(Guid.Empty)
	{
		Schema = string.Empty;
	}

	public Guid FormId { get; private set; }
	public Guid? TenantId { get; private set; }
	public int VersionNumber { get; private set; }
	public FormAccessMode AccessMode { get; private set; }
	public int SchemaVersion { get; private set; }
	public FormVersionStatus Status { get; private set; }
	public string Schema { get; private set; }
	public DateTime CreatedAtUtc { get; private set; }
	public DateTime? PublishedAtUtc { get; private set; }

	internal static FormVersion Create(
		Guid formId,
		Guid? tenantId,
		int number,
		FormAccessMode accessMode,
		DateTime now)
	{
		return new FormVersion(Guid.NewGuid(), formId, tenantId, number, accessMode, now);
	}

	public void UpdateSchema(string schema)
	{
		if (Status != FormVersionStatus.Draft)
		{
			throw new InvalidOperationException("Only draft versions can be modified.");
		}

		if (SchemaDocument.IsValid(schema) == false)
		{
			throw new ArgumentException("The schema is invalid.", nameof(schema));
		}

		SchemaVersion = SchemaDocument.TryGetVersion(schema, out var schemaVersion)
			? schemaVersion
			: throw new ArgumentException("The schema version is unsupported.", nameof(schema));
		Schema = schema;
	}

	public void Publish(DateTime now)
	{
		if (Status != FormVersionStatus.Draft)
		{
			throw new InvalidOperationException("Only draft versions can be published.");
		}

		if (SchemaDocument.IsValid(Schema) == false)
		{
			throw new InvalidOperationException("The schema is invalid.");
		}

		Status = FormVersionStatus.Published;
		PublishedAtUtc = now;
	}

	public void Retire()
	{
		if (Status != FormVersionStatus.Published)
		{
			throw new InvalidOperationException("Only published versions can be retired.");
		}

		Status = FormVersionStatus.Retired;
	}
}
