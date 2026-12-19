using FormPlatform.Application.Abstractions;
using FormPlatform.Identity.Application.Authentication;
using FormPlatform.Identity.Application.Common;
using FormPlatform.Identity.Application.Otp;
using FormPlatform.Identity.Application.Passwords;
using FormPlatform.Identity.Application.Tokens;
using FormPlatform.Identity.Application.Users;
using FormPlatform.Identity.Contracts.Authentication;
using FormPlatform.Identity.Contracts.Users;
using FormPlatform.Identity.Domain.Sessions;
using FormPlatform.Identity.Domain.Users;
using Microsoft.Extensions.Logging.Abstractions;

namespace FormPlatform.Modules.Identity.UnitTests;

internal sealed class AuthenticationServiceTestDependencies :
	IPlatformUserStore,
	IPlatformPasswordCredentialStore,
	IAuthenticationSessionStore,
	IPlatformSessionTicketStore,
	IOtpChallengeStore,
	IPlatformPasswordHasher,
	ISelectionTicketTokenFactory,
	IRefreshTokenFactory,
	IOtpHashService,
	IOtpCodeSender,
	IIdentityConfiguration,
	IManagementTokenIssuer,
	IManagementScopeAccessChecker,
	IClock
{
	public bool SessionWasRevoked { get; private set; }
	public bool SessionWasAdded { get; private set; }
	public bool SelectionTicketWasAdded { get; private set; }
	public bool OtpFailureWasRecorded { get; private set; }
	public bool OtpWasConsumed { get; private set; }
	public bool TenantScopeIsActive { get; set; } = true;
	public bool PlatformScopeIsActive { get; set; } = true;
	public int? PasswordFailedAccessCount { get; private set; }
	public int RecentOtpRequestCount { get; set; }
	public PlatformUser? User { get; set; }
	public PasswordCredentialState? Credential { get; set; }
	public PasswordVerification PasswordVerificationResult { get; set; } = PasswordVerification.Succeeded;
	public OtpChallengeState? OtpChallenge { get; set; }
	public string? SentOtpCode { get; private set; }
	public AuthenticationSessionState? RefreshTokenSession { get; set; }
	public DateTime UtcNow { get; } = new(2026, 1, 1, 0, 0, 0, DateTimeKind.Utc);
	public TimeSpan AccessTokenLifetime { get; } = TimeSpan.FromMinutes(10);
	public TimeSpan RefreshTokenLifetime { get; } = TimeSpan.FromDays(30);
	public TimeSpan SelectionTicketLifetime { get; } = TimeSpan.FromMinutes(5);
	public TimeSpan OtpLifetime { get; } = TimeSpan.FromMinutes(5);
	public TimeSpan LockoutDuration { get; } = TimeSpan.FromMinutes(15);
	public int MaximumFailedPasswordAttempts { get; } = 5;
	public int MaximumOtpAttempts { get; } = 5;
	public int MaximumOtpRequestsPerWindow { get; } = 3;
	public TimeSpan OtpRequestWindow { get; } = TimeSpan.FromMinutes(15);

	public AuthenticationService CreateAuthenticationService()
	{
		return new AuthenticationService(
			this,
			this,
			this,
			this,
			this,
			this,
			this,
			this,
			this,
			this,
			this,
			this,
			this,
			this,
			NullLogger<AuthenticationService>.Instance);
	}

	public Task<AuthenticationSessionState?> FindByRefreshTokenHashAsync(
		string refreshTokenHash,
		DateTime nowUtc,
		CancellationToken cancellationToken)
	{
		return Task.FromResult(RefreshTokenSession);
	}

	public Task RevokeAsync(
		Guid sessionId,
		DateTime revokedAtUtc,
		CancellationToken cancellationToken)
	{
		SessionWasRevoked = true;
		return Task.CompletedTask;
	}

	public string Hash(string token)
	{
		return "test-hash";
	}

	public string Hash(PlatformUser user, string password)
	{
		return "test-password-hash";
	}

	public PasswordVerification Verify(PlatformUser user, string passwordHash, string password)
	{
		return PasswordVerificationResult;
	}

	public Task<PlatformUser?> FindByPhoneNumberAsync(string phoneNumber, CancellationToken cancellationToken)
	{
		return Task.FromResult(User);
	}

	public Task<PlatformUser?> FindByIdAsync(Guid platformUserId, CancellationToken cancellationToken)
	{
		return Task.FromResult(User);
	}

	public Task<IReadOnlyCollection<PlatformUser>> ReadAllAsync(CancellationToken cancellationToken)
	{
		return Task.FromResult<IReadOnlyCollection<PlatformUser>>(Array.Empty<PlatformUser>());
	}

	public Task AddAsync(PlatformUser platformUser, CancellationToken cancellationToken)
	{
		return Task.CompletedTask;
	}

	public Task SaveChangesAsync(CancellationToken cancellationToken)
	{
		return Task.CompletedTask;
	}

	public Task<PasswordCredentialState?> ReadAsync(Guid platformUserId, CancellationToken cancellationToken)
	{
		return Task.FromResult(Credential);
	}

	public Task AddAsync(Guid platformUserId, string passwordHash, DateTime nowUtc, CancellationToken cancellationToken)
	{
		return Task.CompletedTask;
	}

	public Task UpdatePasswordHashAsync(
		Guid platformUserId,
		string passwordHash,
		DateTime nowUtc,
		CancellationToken cancellationToken)
	{
		return Task.CompletedTask;
	}

	public Task UpdateFailureStateAsync(
		Guid platformUserId,
		int failedAccessCount,
		DateTime? lockoutEndUtc,
		DateTime nowUtc,
		CancellationToken cancellationToken)
	{
		PasswordFailedAccessCount = failedAccessCount;
		return Task.CompletedTask;
	}

	public Task AddAsync(AuthenticationSession session, CancellationToken cancellationToken)
	{
		SessionWasAdded = true;
		return Task.CompletedTask;
	}

	public Task<bool> SetScopeAndRefreshTokenAsync(
		Guid sessionId,
		Guid? tenantId,
		string? tenantRole,
		bool isPlatformAdminScope,
		string refreshTokenHash,
		DateTime issuedAtUtc,
		DateTime refreshTokenExpiresAtUtc,
		CancellationToken cancellationToken)
	{
		return Task.FromResult(true);
	}

	public Task<bool> RotateRefreshTokenAsync(
		Guid sessionId,
		string expectedRefreshTokenHash,
		string replacementRefreshTokenHash,
		DateTime replacementExpiresAtUtc,
		DateTime nowUtc,
		CancellationToken cancellationToken)
	{
		RefreshTokenSession = RefreshTokenSession is null
			? null
			: RefreshTokenSession with { IsRefreshTokenReused = false };
		return Task.FromResult(true);
	}

	public Task RevokeAllAsync(Guid platformUserId, DateTime revokedAtUtc, CancellationToken cancellationToken)
	{
		return Task.CompletedTask;
	}

	public Task AddAsync(
		Guid platformUserId,
		Guid sessionId,
		string ticketHash,
		DateTime createdAtUtc,
		DateTime expiresAtUtc,
		CancellationToken cancellationToken)
	{
		SelectionTicketWasAdded = true;
		return Task.CompletedTask;
	}

	public Task<PlatformSessionTicketValidation> ValidateAsync(
		string ticketHash,
		DateTime nowUtc,
		CancellationToken cancellationToken)
	{
		return Task.FromResult(new PlatformSessionTicketValidation(PlatformSessionTicketStatus.Invalid, null));
	}

	public Task<PlatformSessionTicketValidation> ConsumeAsync(
		string ticketHash,
		DateTime nowUtc,
		CancellationToken cancellationToken)
	{
		return Task.FromResult(new PlatformSessionTicketValidation(PlatformSessionTicketStatus.Invalid, null));
	}

	public Task AddAsync(OtpChallengeState challenge, CancellationToken cancellationToken)
	{
		OtpChallenge = challenge;
		return Task.CompletedTask;
	}

	public Task<OtpChallengeState?> FindAsync(Guid challengeId, CancellationToken cancellationToken)
	{
		return Task.FromResult(OtpChallenge);
	}

	public Task<bool> TryConsumeAsync(
		Guid challengeId,
		string expectedCodeHash,
		DateTime nowUtc,
		int maximumAttempts,
		CancellationToken cancellationToken)
	{
		OtpWasConsumed = true;
		if (OtpChallenge is not null)
		{
			OtpChallenge = OtpChallenge with { ConsumedAtUtc = UtcNow };
		}

		return Task.FromResult(true);
	}

	public Task RecordFailureAsync(Guid challengeId, int maximumAttempts, CancellationToken cancellationToken)
	{
		OtpFailureWasRecorded = true;
		return Task.CompletedTask;
	}

	public Task<int> CountRecentAsync(
		string phoneNumber,
		string purpose,
		DateTime notBeforeUtc,
		CancellationToken cancellationToken)
	{
		return Task.FromResult(RecentOtpRequestCount);
	}

	public (string Hash, byte[] Salt) Create(string phoneNumber, string purpose, string code)
	{
		return (code, Array.Empty<byte>());
	}

	public string Hash(string phoneNumber, string purpose, string code, byte[] salt)
	{
		return code;
	}

	public Task SendAsync(string phoneNumber, string code, CancellationToken cancellationToken)
	{
		SentOtpCode = code;
		return Task.CompletedTask;
	}

	public (string Token, string Hash) Create()
	{
		return ("test-token", "test-hash");
	}

	public Task<ManagementTokenSet> IssueTenantScopedAsync(
		AuthenticatedPlatformSession session,
		Guid tenantId,
		string tenantRole,
		CancellationToken cancellationToken)
	{
		throw new NotSupportedException();
	}

	public Task<ManagementTokenSet> IssuePlatformScopedAsync(
		AuthenticatedPlatformSession session,
		CancellationToken cancellationToken)
	{
		throw new NotSupportedException();
	}

	public Task<ManagementTokenSet> RotateTenantScopedAsync(
		AuthenticatedPlatformSession session,
		Guid tenantId,
		string tenantRole,
		string expectedRefreshTokenHash,
		CancellationToken cancellationToken)
	{
		throw new NotSupportedException();
	}

	public Task<ManagementTokenSet> RotatePlatformScopedAsync(
		AuthenticatedPlatformSession session,
		string expectedRefreshTokenHash,
		CancellationToken cancellationToken)
	{
		throw new NotSupportedException();
	}

	public Task<bool> HasActiveTenantScopeAsync(
		Guid platformUserId,
		Guid tenantId,
		string tenantRole,
		CancellationToken cancellationToken)
	{
		return Task.FromResult(TenantScopeIsActive);
	}

	public Task<bool> HasPlatformAdminScopeAsync(Guid platformUserId, CancellationToken cancellationToken)
	{
		return Task.FromResult(PlatformScopeIsActive);
	}
}
