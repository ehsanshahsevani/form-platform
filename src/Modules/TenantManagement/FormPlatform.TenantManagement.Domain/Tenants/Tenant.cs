using FormPlatform.Domain.Abstractions;

namespace FormPlatform.TenantManagement.Domain.Tenants;

public sealed class Tenant : AggregateRoot<Guid>
{
	private Tenant(Guid id, string code, string name, TenantStatus status, DateTime createdAtUtc) : base(id)
	{
		Code = code;
		Name = name;
		Status = status;
		CreatedAtUtc = createdAtUtc;
	}

	private Tenant() : base(Guid.Empty)
	{
		Code = string.Empty;
		Name = string.Empty;
	}

	public string Code { get; private set; }
	public string Name { get; private set; }
	public TenantStatus Status { get; private set; }
	public DateTime CreatedAtUtc { get; private set; }

	public static Tenant Create(string? code, string? name, DateTime createdAtUtc)
	{
		if (string.IsNullOrWhiteSpace(code))
		{
			throw new ArgumentException("Tenant code is required.", nameof(code));
		}

		if (string.IsNullOrWhiteSpace(name))
		{
			throw new ArgumentException("Tenant name is required.", nameof(name));
		}

		return new Tenant(Guid.NewGuid(), code.Trim(), name.Trim(), TenantStatus.Active, createdAtUtc);
	}

	public static Tenant Create(
		Guid id,
		string? code,
		string? name,
		DateTime createdAtUtc)
	{
		if (id == Guid.Empty)
		{
			throw new ArgumentException("Tenant ID must be non-empty.", nameof(id));
		}

		if (string.IsNullOrWhiteSpace(code))
		{
			throw new ArgumentException("Tenant code is required.", nameof(code));
		}

		if (string.IsNullOrWhiteSpace(name))
		{
			throw new ArgumentException("Tenant name is required.", nameof(name));
		}

		return new Tenant(id, code.Trim(), name.Trim(), TenantStatus.Active, createdAtUtc);
	}

	public void ChangeStatus(TenantStatus status)
	{
		if (Enum.IsDefined(status) == false)
		{
			throw new ArgumentOutOfRangeException(nameof(status));
		}

		Status = status;
	}

	public void Rename(string? name)
	{
		if (string.IsNullOrWhiteSpace(name))
		{
			throw new ArgumentException("Tenant name is required.", nameof(name));
		}

		Name = name.Trim();
	}
}
