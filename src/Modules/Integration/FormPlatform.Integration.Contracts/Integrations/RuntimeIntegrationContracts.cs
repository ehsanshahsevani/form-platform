using FormPlatform.Integration.Contracts.ExternalIdentities;
using System.Text.Json.Serialization;

namespace FormPlatform.Integration.Contracts.Integrations;

[JsonConverter(typeof(JsonStringEnumConverter<RuntimeFormAccessMode>))]
public enum RuntimeFormAccessMode
{
	Public = 1,
	AuthenticatedIntegration = 2
}

public interface IIntegrationRuntimeContext
{
	bool IsAnonymous { get; }
	Guid? IntegrationId { get; }
	Guid? TenantId { get; }
	string? ExternalSubjectId { get; }
	string? Issuer { get; }
	IntegrationAuthenticationMethod? AuthenticationMethod { get; }
	IReadOnlyList<string> GrantedScopes { get; }
	DateTime? AuthenticatedAtUtc { get; }
}

public interface IIntegrationMachineContext
{
	Guid IntegrationId { get; }
	Guid TenantId { get; }
	IReadOnlySet<string> Permissions { get; }
}

public sealed class AnonymousIntegrationRuntimeContext : IIntegrationRuntimeContext
{
	private AnonymousIntegrationRuntimeContext()
	{
	}

	public static AnonymousIntegrationRuntimeContext Instance
	{
		get
		{
			return InstanceValue;
		}
	}

	private static readonly AnonymousIntegrationRuntimeContext InstanceValue = new();

	public bool IsAnonymous { get; } = true;
	public Guid? IntegrationId { get; }
	public Guid? TenantId { get; }
	public string? ExternalSubjectId { get; }
	public string? Issuer { get; }
	public IntegrationAuthenticationMethod? AuthenticationMethod { get; }
	public IReadOnlyList<string> GrantedScopes { get; } = Array.Empty<string>();
	public DateTime? AuthenticatedAtUtc { get; }
}

[JsonConverter(typeof(JsonStringEnumConverter<RuntimeIntegrationAccessStatus>))]
public enum RuntimeIntegrationAccessStatus
{
	Allowed = 1,
	AuthenticationRequired = 2,
	ExternalIdentityRequired = 3,
	TenantMismatch = 4,
	PermissionDenied = 5
}

public interface IIntegrationRuntimeAccessPolicy
{
	RuntimeIntegrationAccessStatus Evaluate(
		RuntimeFormAccessMode accessMode,
		IIntegrationRuntimeContext context,
		Guid resourceTenantId,
		string requiredPermission);
}

public interface IIntegrationRuntimeContextAccessor
{
	IIntegrationRuntimeContext Current { get; }
}
