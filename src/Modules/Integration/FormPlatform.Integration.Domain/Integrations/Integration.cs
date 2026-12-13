using FormPlatform.Domain.Abstractions;
using FormPlatform.Integration.Domain.Identities;
using FormPlatform.Integration.Domain.Security;

namespace FormPlatform.Integration.Domain.Integrations;

public sealed class Integration : AggregateRoot<Guid>
{
	private readonly List<IntegrationPermissionGrant> _permissions = [];
	private readonly List<IntegrationClientAuthenticationMethodRecord> _clientAuthenticationMethods = [];
	private readonly List<IntegrationAllowedAudienceRecord> _allowedAudiences = [];
	private readonly List<TrustedIssuerConfiguration> _trustedIssuers = [];
	private readonly List<IntegrationClientSecretRecord> _clientSecrets = [];

	private Integration(
		Guid id,
		Guid tenantId,
		string name,
		string clientIdentifier,
		DateTime createdAtUtc) : base(id)
	{
		TenantId = tenantId;
		Name = name;
		ClientIdentifier = clientIdentifier;
		NormalizedClientIdentifier = clientIdentifier.ToUpperInvariant();
		Status = IntegrationStatus.Active;
		TokenExchangeEnabled = false;
		DirectTrustEnabled = false;
		CreatedAtUtc = createdAtUtc;
		UpdatedAtUtc = createdAtUtc;
	}

	private Integration() : base(Guid.Empty)
	{
		Name = string.Empty;
		ClientIdentifier = string.Empty;
		NormalizedClientIdentifier = string.Empty;
	}

	public Guid TenantId { get; private set; }
	public string Name { get; private set; }
	public string ClientIdentifier { get; private set; }
	public string NormalizedClientIdentifier { get; private set; }
	public IntegrationStatus Status { get; private set; }
	public bool TokenExchangeEnabled { get; private set; }
	public bool DirectTrustEnabled { get; private set; }
	public IReadOnlySet<string> AllowedClientAuthenticationMethods
	{
		get
		{
			return _clientAuthenticationMethods.Select(item => item.Method).ToHashSet(StringComparer.Ordinal);
		}
	}
	public DateTime CreatedAtUtc { get; private set; }
	public DateTime UpdatedAtUtc { get; private set; }
	public IReadOnlySet<IntegrationPermission> Permissions
	{
		get
		{
			return _permissions.Select(item => item.Permission).ToHashSet();
		}
	}
	public IReadOnlySet<string> AllowedAudiences
	{
		get
		{
			return _allowedAudiences.Select(item => item.Audience).ToHashSet(StringComparer.Ordinal);
		}
	}
	public IReadOnlyList<TrustedIssuerConfiguration> TrustedIssuers
	{
		get
		{
			return _trustedIssuers.AsReadOnly();
		}
	}
	public IReadOnlyList<IntegrationClientSecretRecord> ClientSecrets
	{
		get
		{
			return _clientSecrets.AsReadOnly();
		}
	}

	public static Integration Create(
		Guid tenantId,
		string? name,
		string? clientIdentifier,
		DateTime nowUtc)
	{
		if (tenantId == Guid.Empty)
		{
			throw new ArgumentException("Tenant ID must be non-empty.", nameof(tenantId));
		}

		if (string.IsNullOrWhiteSpace(name))
		{
			throw new ArgumentException("Integration name is required.", nameof(name));
		}

		if (string.IsNullOrWhiteSpace(clientIdentifier))
		{
			throw new ArgumentException("Client identifier is required.", nameof(clientIdentifier));
		}

		return new Integration(
			Guid.NewGuid(),
			tenantId,
			name.Trim(),
			clientIdentifier.Trim(),
			nowUtc);
	}

	public IntegrationClientSecretRecord IssueClientSecret(
		string secretHash,
		DateTime nowUtc,
		DateTime? expiresAtUtc = null)
	{
		if (string.IsNullOrWhiteSpace(secretHash) == true)
		{
			throw new ArgumentException("The secret hash is required.", nameof(secretHash));
		}

		if (expiresAtUtc.HasValue == true && expiresAtUtc.Value <= nowUtc)
		{
			throw new ArgumentOutOfRangeException(nameof(expiresAtUtc));
		}

		ValidateUpdateTime(nowUtc);
		var secret = IntegrationClientSecretRecord.Create(Id, secretHash, nowUtc, expiresAtUtc);
		_clientSecrets.Add(secret);
		UpdatedAtUtc = nowUtc;
		return secret;
	}

	public void RevokeClientSecret(Guid credentialId, DateTime nowUtc)
	{
		var credential = _clientSecrets.SingleOrDefault(item => item.Id == credentialId)
			?? throw new InvalidOperationException("The Integration credential was not found.");
		credential.Revoke(nowUtc);
		UpdatedAtUtc = nowUtc;
	}

	public void Rename(string? name, DateTime nowUtc)
	{
		if (string.IsNullOrWhiteSpace(name))
		{
			throw new ArgumentException("Integration name is required.", nameof(name));
		}

		ValidateUpdateTime(nowUtc);
		Name = name.Trim();
		UpdatedAtUtc = nowUtc;
	}

	public void GrantPermission(IntegrationPermission permission, DateTime nowUtc)
	{
		ValidatePermission(permission);
		if (_permissions.Any(item => item.Permission == permission) == true)
		{
			return;
		}

		ValidateUpdateTime(nowUtc);
		_permissions.Add(new IntegrationPermissionGrant(Id, permission));
		UpdatedAtUtc = nowUtc;
	}

	public void RevokePermission(IntegrationPermission permission, DateTime nowUtc)
	{
		ValidatePermission(permission);
		if (_permissions.Any(item => item.Permission == permission) == false)
		{
			return;
		}

		ValidateUpdateTime(nowUtc);
		_permissions.RemoveAll(item => item.Permission == permission);
		UpdatedAtUtc = nowUtc;
	}

	public void RegisterTrustedIssuer(TrustedIssuerConfiguration configuration, DateTime nowUtc)
	{
		ArgumentNullException.ThrowIfNull(configuration);
		if (_trustedIssuers.Any(issuer => issuer.Issuer == configuration.Issuer) == true)
		{
			throw new InvalidOperationException("The issuer is already registered for this Integration.");
		}

		if (_trustedIssuers.Count > 0)
		{
			throw new InvalidOperationException(
				"An Integration may have one canonical external subject issuer in this phase.");
		}

		ValidateUpdateTime(nowUtc);
		_trustedIssuers.Add(configuration);
		UpdatedAtUtc = nowUtc;
	}

	public void RegisterAudience(string? audience, DateTime nowUtc)
	{
		if (string.IsNullOrWhiteSpace(audience) == true)
		{
			throw new ArgumentException("Audience is required.", nameof(audience));
		}

		var normalizedAudience = audience.Trim();
		if (_allowedAudiences.Any(item => item.Audience == normalizedAudience) == true)
		{
			return;
		}

		ValidateUpdateTime(nowUtc);
		_allowedAudiences.Add(new IntegrationAllowedAudienceRecord(Id, normalizedAudience));
		UpdatedAtUtc = nowUtc;
	}

	public void EnableTokenExchange(DateTime nowUtc)
	{
		ValidateAuthenticationConfiguration("token exchange");

		ChangeAuthenticationCapability(
			true,
			nowUtc,
			true);
	}

	public void EnableDirectTrust(DateTime nowUtc)
	{
		ValidateAuthenticationConfiguration("direct trust");

		ChangeAuthenticationCapability(
			false,
			nowUtc,
			true);
	}

	public void DisableTokenExchange(DateTime nowUtc)
	{
		ChangeAuthenticationCapability(true, nowUtc, false);
	}

	public void DisableDirectTrust(DateTime nowUtc)
	{
		ChangeAuthenticationCapability(false, nowUtc, false);
	}

	public void AllowClientAuthenticationMethod(string? method, DateTime nowUtc)
	{
		if (IntegrationClientAuthenticationMethods.IsSupported(method) == false)
		{
			throw new ArgumentException("Client authentication method is not supported.", nameof(method));
		}

		var normalizedMethod = method ?? throw new ArgumentNullException(nameof(method));
		if (_clientAuthenticationMethods.Any(item => item.Method == normalizedMethod) == true)
		{
			return;
		}

		ValidateUpdateTime(nowUtc);
		_clientAuthenticationMethods.Add(new IntegrationClientAuthenticationMethodRecord(Id, normalizedMethod));
		UpdatedAtUtc = nowUtc;
	}

	public void RevokeClientAuthenticationMethod(string? method, DateTime nowUtc)
	{
		if (IntegrationClientAuthenticationMethods.IsSupported(method) == false)
		{
			throw new ArgumentException("Client authentication method is not supported.", nameof(method));
		}

		var normalizedMethod = method ?? throw new ArgumentNullException(nameof(method));
		if (_clientAuthenticationMethods.Any(item => item.Method == normalizedMethod) == false)
		{
			return;
		}

		ValidateUpdateTime(nowUtc);
		_clientAuthenticationMethods.RemoveAll(item => item.Method == normalizedMethod);
		UpdatedAtUtc = nowUtc;
	}

	public void Disable(DateTime nowUtc)
	{
		ChangeStatus(IntegrationStatus.Disabled, nowUtc);
	}

	public void Activate(DateTime nowUtc)
	{
		if (Status == IntegrationStatus.Revoked)
		{
			throw new InvalidOperationException("A revoked Integration cannot be activated.");
		}

		ChangeStatus(IntegrationStatus.Active, nowUtc);
	}

	public void Revoke(DateTime nowUtc)
	{
		ChangeStatus(IntegrationStatus.Revoked, nowUtc);
	}

	private void ChangeStatus(IntegrationStatus status, DateTime nowUtc)
	{
		if (Status == status)
		{
			return;
		}

		ValidateUpdateTime(nowUtc);
		Status = status;
		UpdatedAtUtc = nowUtc;
	}

	private void ChangeAuthenticationCapability(
		bool tokenExchange,
		DateTime nowUtc,
		bool enabled)
	{
		var currentValue = tokenExchange == true ? TokenExchangeEnabled : DirectTrustEnabled;
		if (currentValue == enabled)
		{
			return;
		}

		ValidateUpdateTime(nowUtc);
		if (tokenExchange == true)
		{
			TokenExchangeEnabled = enabled;
		}
		else
		{
			DirectTrustEnabled = enabled;
		}

		UpdatedAtUtc = nowUtc;
	}

	private void ValidateAuthenticationConfiguration(string authenticationFlow)
	{
		if (_trustedIssuers.Any(issuer => issuer.Status == TrustedIssuerStatus.Active) == false)
		{
			throw new InvalidOperationException(
				$"An active trusted issuer must be configured before enabling {authenticationFlow}.");
		}

		if (_allowedAudiences.Count == 0)
		{
			throw new InvalidOperationException(
				$"At least one FormPlatform audience must be registered before enabling {authenticationFlow}.");
		}

		if (_clientAuthenticationMethods.Count == 0)
		{
			throw new InvalidOperationException(
				$"A client authentication method must be allowed before enabling {authenticationFlow}.");
		}
	}

	private void ValidatePermission(IntegrationPermission permission)
	{
		if (Enum.IsDefined(permission) == false)
		{
			throw new ArgumentOutOfRangeException(nameof(permission));
		}
	}

	private void ValidateUpdateTime(DateTime nowUtc)
	{
		if (nowUtc < UpdatedAtUtc)
		{
			throw new ArgumentOutOfRangeException(nameof(nowUtc), "Update time cannot precede the previous update.");
		}
	}
}

public sealed class IntegrationPermissionGrant
{
	public IntegrationPermissionGrant(Guid integrationId, IntegrationPermission permission)
	{
		IntegrationId = integrationId;
		Permission = permission;
	}

	private IntegrationPermissionGrant()
	{
	}

	public Guid IntegrationId { get; private set; }
	public IntegrationPermission Permission { get; private set; }
}

public sealed class IntegrationClientAuthenticationMethodRecord
{
	public IntegrationClientAuthenticationMethodRecord(Guid integrationId, string method)
	{
		IntegrationId = integrationId;
		Method = method;
	}

	private IntegrationClientAuthenticationMethodRecord()
	{
		Method = string.Empty;
	}

	public Guid IntegrationId { get; private set; }
	public string Method { get; private set; }
}

public sealed class IntegrationAllowedAudienceRecord
{
	public IntegrationAllowedAudienceRecord(Guid integrationId, string audience)
	{
		IntegrationId = integrationId;
		Audience = audience;
	}

	private IntegrationAllowedAudienceRecord()
	{
		Audience = string.Empty;
	}

	public Guid IntegrationId { get; private set; }
	public string Audience { get; private set; }
}

public sealed class IntegrationClientSecretRecord
{
	private IntegrationClientSecretRecord(
		Guid id,
		Guid integrationId,
		string secretHash,
		DateTime createdAtUtc,
		DateTime? expiresAtUtc)
	{
		Id = id;
		IntegrationId = integrationId;
		SecretHash = secretHash;
		CreatedAtUtc = createdAtUtc;
		ExpiresAtUtc = expiresAtUtc;
	}

	private IntegrationClientSecretRecord()
	{
		SecretHash = string.Empty;
	}

	public Guid Id { get; private set; }
	public Guid IntegrationId { get; private set; }
	public string SecretHash { get; private set; }
	public DateTime CreatedAtUtc { get; private set; }
	public DateTime? ExpiresAtUtc { get; private set; }
	public DateTime? RevokedAtUtc { get; private set; }

	internal static IntegrationClientSecretRecord Create(
		Guid integrationId,
		string secretHash,
		DateTime createdAtUtc,
		DateTime? expiresAtUtc)
	{
		return new IntegrationClientSecretRecord(Guid.NewGuid(), integrationId, secretHash, createdAtUtc, expiresAtUtc);
	}

	internal void Revoke(DateTime nowUtc)
	{
		if (nowUtc < CreatedAtUtc)
		{
			throw new ArgumentOutOfRangeException(nameof(nowUtc));
		}

		RevokedAtUtc ??= nowUtc;
	}
}
