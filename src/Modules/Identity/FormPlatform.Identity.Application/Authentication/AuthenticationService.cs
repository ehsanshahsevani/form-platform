using System.Globalization;
using System.Security.Cryptography;
using System.Text;
using FormPlatform.Application.Abstractions;
using FormPlatform.Identity.Application.Common;
using FormPlatform.Identity.Application.Otp;
using FormPlatform.Identity.Application.Passwords;
using FormPlatform.Identity.Application.Tokens;
using FormPlatform.Identity.Application.Users;
using FormPlatform.Identity.Contracts.Authentication;
using FormPlatform.Identity.Contracts.Common;
using FormPlatform.Identity.Contracts.Users;
using FormPlatform.Identity.Domain.Common;
using FormPlatform.Identity.Domain.Credentials;
using FormPlatform.Identity.Domain.Sessions;
using FormPlatform.Identity.Domain.Users;
using Microsoft.Extensions.Logging;

namespace FormPlatform.Identity.Application.Authentication;

public sealed class AuthenticationService : IAuthenticationService
{
	private const string LoginOtpPurpose = "login";
	private const string PasswordRecoveryOtpPurpose = "password_recovery";
	private readonly IPlatformUserStore _users;
	private readonly IPlatformPasswordCredentialStore _credentials;
	private readonly IAuthenticationSessionStore _sessions;
	private readonly IPlatformSessionTicketStore _tickets;
	private readonly IOtpChallengeStore _otpChallenges;
	private readonly IPlatformPasswordHasher _passwordHasher;
	private readonly ISelectionTicketTokenFactory _selectionTicketTokens;
	private readonly IRefreshTokenFactory _refreshTokens;
	private readonly IOtpHashService _otpHashes;
	private readonly IOtpCodeSender _otpSender;
	private readonly IIdentityConfiguration _configuration;
	private readonly IManagementTokenIssuer _managementTokenIssuer;
	private readonly IManagementScopeAccessChecker _scopeAccessChecker;
	private readonly IClock _clock;
	private readonly ILogger<AuthenticationService> _logger;
	private readonly PlatformUser _dummyUser;
	private readonly string _dummyPasswordHash;

	public AuthenticationService(
		IPlatformUserStore users,
		IPlatformPasswordCredentialStore credentials,
		IAuthenticationSessionStore sessions,
		IPlatformSessionTicketStore tickets,
		IOtpChallengeStore otpChallenges,
		IPlatformPasswordHasher passwordHasher,
		ISelectionTicketTokenFactory selectionTicketTokens,
		IRefreshTokenFactory refreshTokens,
		IOtpHashService otpHashes,
		IOtpCodeSender otpSender,
		IIdentityConfiguration configuration,
		IManagementTokenIssuer managementTokenIssuer,
		IManagementScopeAccessChecker scopeAccessChecker,
		IClock clock,
		ILogger<AuthenticationService> logger)
	{
		_users = users;
		_credentials = credentials;
		_sessions = sessions;
		_tickets = tickets;
		_otpChallenges = otpChallenges;
		_passwordHasher = passwordHasher;
		_selectionTicketTokens = selectionTicketTokens;
		_refreshTokens = refreshTokens;
		_otpHashes = otpHashes;
		_otpSender = otpSender;
		_configuration = configuration;
		_managementTokenIssuer = managementTokenIssuer;
		_scopeAccessChecker = scopeAccessChecker;
		_clock = clock;
		_logger = logger;
		_dummyUser = CreateDummyUser(clock.UtcNow);
		_dummyPasswordHash = passwordHasher.Hash(_dummyUser, CreateRandomSecret());
	}

	public async Task<Result<LoginResponse>> LoginAsync(
		LoginRequest request,
		CancellationToken cancellationToken)
	{
		if (request is null
			|| string.IsNullOrWhiteSpace(request.PhoneNumber) == true
			|| string.IsNullOrEmpty(request.Password) == true)
		{
			VerifyDummyPassword(request?.Password);
			return InvalidCredentials();
		}

		PlatformPhoneNumber phoneNumber;
		try
		{
			phoneNumber = PlatformPhoneNumber.Create(request.PhoneNumber);
		}
		catch (ArgumentException)
		{
			VerifyDummyPassword(request.Password);
			return InvalidCredentials();
		}

		var user = await _users.FindByPhoneNumberAsync(phoneNumber.Value, cancellationToken);
		if (user is null)
		{
			VerifyDummyPassword(request.Password);
			return InvalidCredentials();
		}

		var credential = await _credentials.ReadAsync(user.Id, cancellationToken);
		if (credential is null)
		{
			VerifyDummyPassword(request.Password);
			return InvalidCredentials();
		}

		var nowUtc = _clock.UtcNow;
		var verification = _passwordHasher.Verify(user, credential.PasswordHash, request.Password);
		if (credential.LockoutEndUtc > nowUtc)
		{
			return InvalidCredentials();
		}

		if (verification == PasswordVerification.Failed
			|| user.Status != PlatformUserStatus.Active)
		{
			await RecordPasswordFailureAsync(credential, nowUtc, cancellationToken);
			return InvalidCredentials();
		}

		if (user.CredentialState == PlatformCredentialState.ResetRequired)
		{
			return Result<LoginResponse>.Failure(
				new Error(IdentityErrorCodes.PasswordChangeRequired, "The platform password must be changed."));
		}

		if (verification == PasswordVerification.RehashRequired)
		{
			var replacementHash = _passwordHasher.Hash(user, request.Password);
			await _credentials.UpdatePasswordHashAsync(user.Id, replacementHash, nowUtc, cancellationToken);
		}
		else if (credential.FailedAccessCount != 0 || credential.LockoutEndUtc is not null)
		{
			await _credentials.UpdateFailureStateAsync(user.Id, 0, null, nowUtc, cancellationToken);
		}

		return await CreateLoginTicketAsync(user, cancellationToken);
	}

	public async Task<Result<OtpRequestResponse>> RequestLoginOtpAsync(
		OtpRequest request,
		CancellationToken cancellationToken)
	{
		return await RequestOtpAsync(request, LoginOtpPurpose, cancellationToken);
	}

	public async Task<Result<OtpRequestResponse>> RequestPasswordRecoveryOtpAsync(
		OtpRequest request,
		CancellationToken cancellationToken)
	{
		return await RequestOtpAsync(request, PasswordRecoveryOtpPurpose, cancellationToken);
	}

	public async Task<Result<LoginResponse>> LoginWithOtpAsync(
		OtpVerificationRequest request,
		CancellationToken cancellationToken)
	{
		if (request is null || request.ChallengeId == Guid.Empty || string.IsNullOrWhiteSpace(request.Code) == true)
		{
			return InvalidOtp();
		}

		PlatformPhoneNumber phoneNumber;
		try
		{
			phoneNumber = PlatformPhoneNumber.Create(request.PhoneNumber);
		}
		catch (ArgumentException)
		{
			return InvalidOtp();
		}

		var challenge = await _otpChallenges.FindAsync(request.ChallengeId, cancellationToken);
		if (challenge is null
			|| challenge.PhoneNumber != phoneNumber.Value
			|| challenge.Purpose != LoginOtpPurpose
			|| challenge.ConsumedAtUtc is not null)
		{
			return InvalidOtp();
		}

		var nowUtc = _clock.UtcNow;
		if (challenge.ExpiresAtUtc <= nowUtc)
		{
			return Result<LoginResponse>.Failure(
				new Error(IdentityErrorCodes.OtpExpired, "The one-time code has expired."));
		}

		if (VerifyOtpHash(challenge, request.Code) == false)
		{
			await _otpChallenges.RecordFailureAsync(
				challenge.Id,
				_configuration.MaximumOtpAttempts,
				cancellationToken);
			return InvalidOtp();
		}

		var consumed = await _otpChallenges.TryConsumeAsync(
			challenge.Id,
			challenge.CodeHash,
			nowUtc,
			_configuration.MaximumOtpAttempts,
			cancellationToken);
		if (consumed == false)
		{
			return InvalidOtp();
		}

		var user = await _users.FindByPhoneNumberAsync(phoneNumber.Value, cancellationToken);
		if (user is null || user.Status != PlatformUserStatus.Active)
		{
			return InvalidCredentials();
		}

		return await CreateLoginTicketAsync(user, cancellationToken);
	}

	public async Task<Result> RecoverPasswordAsync(
		PasswordRecoveryRequest request,
		CancellationToken cancellationToken)
	{
		if (request is null || IsPasswordValid(request.NewPassword) == false)
		{
			return PasswordPolicyFailure();
		}

		var verification = await VerifyAndConsumeOtpAsync(
			request.PhoneNumber,
			request.ChallengeId,
			request.Code,
			PasswordRecoveryOtpPurpose,
			cancellationToken);
		if (verification.IsSuccess == false)
		{
			return verification;
		}

		var user = await FindUserByPhoneAsync(request.PhoneNumber, cancellationToken);
		if (user is null || user.Status != PlatformUserStatus.Active)
		{
			return Result.Failure(new Error(IdentityErrorCodes.InvalidCredentials, "The supplied credentials are invalid."));
		}

		var passwordHash = _passwordHasher.Hash(user, request.NewPassword);
		await _credentials.UpdatePasswordHashAsync(user.Id, passwordHash, _clock.UtcNow, cancellationToken);
		user.MarkCredentialConfigured(_clock.UtcNow);
		await _users.SaveChangesAsync(cancellationToken);
		await _sessions.RevokeAllAsync(user.Id, _clock.UtcNow, cancellationToken);
		_logger.LogInformation("Platform user password recovered for {PlatformUserId}", user.Id);
		return Result.Success();
	}

	public async Task<Result> ChangePasswordAsync(
		Guid authenticatedPlatformUserId,
		PasswordChangeRequest request,
		CancellationToken cancellationToken)
	{
		if (authenticatedPlatformUserId == Guid.Empty || request is null)
		{
			return InvalidCredentials();
		}

		if (IsPasswordValid(request.NewPassword) == false)
		{
			return PasswordPolicyFailure();
		}

		var user = await _users.FindByIdAsync(authenticatedPlatformUserId, cancellationToken);
		var credential = await _credentials.ReadAsync(authenticatedPlatformUserId, cancellationToken);
		if (user is null || credential is null || user.Status != PlatformUserStatus.Active)
		{
			return InvalidCredentials();
		}

		var verification = _passwordHasher.Verify(user, credential.PasswordHash, request.CurrentPassword);
		if (verification == PasswordVerification.Failed)
		{
			return InvalidCredentials();
		}

		var passwordHash = _passwordHasher.Hash(user, request.NewPassword);
		await _credentials.UpdatePasswordHashAsync(user.Id, passwordHash, _clock.UtcNow, cancellationToken);
		user.MarkCredentialConfigured(_clock.UtcNow);
		await _users.SaveChangesAsync(cancellationToken);
		await _sessions.RevokeAllAsync(user.Id, _clock.UtcNow, cancellationToken);
		_logger.LogInformation("Platform user password changed for {PlatformUserId}", user.Id);
		return Result.Success();
	}

	public async Task<Result<ManagementTokenSet>> RefreshAsync(
		RefreshTokenRequest request,
		CancellationToken cancellationToken)
	{
		if (request is null || string.IsNullOrWhiteSpace(request.RefreshToken) == true)
		{
			return InvalidRefreshToken();
		}

		var nowUtc = _clock.UtcNow;
		var refreshTokenHash = _refreshTokens.Hash(request.RefreshToken);
		var session = await _sessions.FindByRefreshTokenHashAsync(
			refreshTokenHash,
			nowUtc,
			cancellationToken);
		if (session is null)
		{
			return InvalidRefreshToken();
		}

		if (session.IsRefreshTokenReused == true)
		{
			await _sessions.RevokeAsync(session.SessionId, nowUtc, cancellationToken);
			return Result<ManagementTokenSet>.Failure(
				new Error(
					IdentityErrorCodes.RefreshTokenReuseDetected,
					"Refresh-token reuse was detected and the session was revoked."));
		}

		if (session.ActiveTenantId is null && session.IsPlatformAdminScope == false)
		{
			return InvalidRefreshToken();
		}

		var user = await _users.FindByIdAsync(session.PlatformUserId, cancellationToken);
		if (user is null || user.Status != PlatformUserStatus.Active)
		{
			await _sessions.RevokeAsync(session.SessionId, nowUtc, cancellationToken);
			return InvalidRefreshToken();
		}

		var authenticatedSession = new AuthenticatedPlatformSession(user.Id, session.SessionId);
		try
		{
			if (session.ActiveTenantId.HasValue == true)
			{
				var tenantRole = session.ActiveTenantRole ?? string.Empty;
				var hasActiveScope = await _scopeAccessChecker.HasActiveTenantScopeAsync(
					user.Id,
					session.ActiveTenantId.Value,
					tenantRole,
					cancellationToken);
				if (hasActiveScope == false)
				{
					await _sessions.RevokeAsync(session.SessionId, nowUtc, cancellationToken);
					return Result<ManagementTokenSet>.Failure(
						new Error(IdentityErrorCodes.ManagementScopeUnavailable, "The selected Tenant access is no longer active."));
				}

				var rotated = await _managementTokenIssuer.RotateTenantScopedAsync(
					authenticatedSession,
					session.ActiveTenantId.Value,
					tenantRole,
					refreshTokenHash,
					cancellationToken);
				return Result<ManagementTokenSet>.Success(rotated);
			}

			var isPlatformAdmin = await _scopeAccessChecker.HasPlatformAdminScopeAsync(
				user.Id,
				cancellationToken);
			if (isPlatformAdmin == false)
			{
				await _sessions.RevokeAsync(session.SessionId, nowUtc, cancellationToken);
				return Result<ManagementTokenSet>.Failure(
					new Error(IdentityErrorCodes.ManagementScopeUnavailable, "The platform access is no longer active."));
			}

			var rotatedPlatformScope = await _managementTokenIssuer.RotatePlatformScopedAsync(
				authenticatedSession,
				refreshTokenHash,
				cancellationToken);
			return Result<ManagementTokenSet>.Success(rotatedPlatformScope);
		}
		catch (RefreshTokenReuseException)
		{
			return Result<ManagementTokenSet>.Failure(
				new Error(
					IdentityErrorCodes.RefreshTokenReuseDetected,
					"Refresh-token reuse was detected and the session was revoked."));
		}
	}

	public async Task<Result> LogoutAsync(
		Guid authenticatedSessionId,
		CancellationToken cancellationToken)
	{
		if (authenticatedSessionId == Guid.Empty)
		{
			return Result.Failure(new Error(IdentityErrorCodes.SessionRevoked, "The authentication session is invalid."));
		}

		await _sessions.RevokeAsync(authenticatedSessionId, _clock.UtcNow, cancellationToken);
		return Result.Success();
	}

	public async Task<Result> LogoutAllAsync(
		Guid authenticatedPlatformUserId,
		CancellationToken cancellationToken)
	{
		if (authenticatedPlatformUserId == Guid.Empty)
		{
			return Result.Failure(new Error(IdentityErrorCodes.InvalidCredentials, "The authenticated user is invalid."));
		}

		await _sessions.RevokeAllAsync(authenticatedPlatformUserId, _clock.UtcNow, cancellationToken);
		return Result.Success();
	}

	private async Task<Result<OtpRequestResponse>> RequestOtpAsync(
		OtpRequest request,
		string purpose,
		CancellationToken cancellationToken)
	{
		if (request is null)
		{
			return Result<OtpRequestResponse>.Failure(
				new Error(IdentityErrorCodes.OtpInvalid, "The phone number is invalid."));
		}

		PlatformPhoneNumber phoneNumber;
		try
		{
			phoneNumber = PlatformPhoneNumber.Create(request.PhoneNumber);
		}
		catch (ArgumentException)
		{
			return Result<OtpRequestResponse>.Failure(
				new Error(IdentityErrorCodes.OtpInvalid, "The phone number is invalid."));
		}

		var nowUtc = _clock.UtcNow;
		var windowStart = nowUtc.Subtract(_configuration.OtpRequestWindow);
		var recentCount = await _otpChallenges.CountRecentAsync(
			phoneNumber.Value,
			purpose,
			windowStart,
			cancellationToken);
		if (recentCount >= _configuration.MaximumOtpRequestsPerWindow)
		{
			return Result<OtpRequestResponse>.Failure(
				new Error(IdentityErrorCodes.OtpRateLimited, "Too many one-time-code requests. Try again later."));
		}

		var user = await _users.FindByPhoneNumberAsync(phoneNumber.Value, cancellationToken);
		var canSend = user is not null && user.Status == PlatformUserStatus.Active;
		if (purpose == PasswordRecoveryOtpPurpose
			&& user is not null
			&& user.Status == PlatformUserStatus.Active)
		{
			var credential = await _credentials.ReadAsync(user.Id, cancellationToken);
			canSend = credential is not null;
		}

		var challengeId = Guid.NewGuid();
		var expiresAtUtc = nowUtc.Add(_configuration.OtpLifetime);
		if (canSend == false)
		{
			return Result<OtpRequestResponse>.Success(
				new OtpRequestResponse(challengeId, expiresAtUtc, null));
		}

		var code = RandomNumberGenerator.GetInt32(0, 1_000_000)
			.ToString("D6", CultureInfo.InvariantCulture);
		var (hash, salt) = _otpHashes.Create(phoneNumber.Value, purpose, code);
		var challenge = new OtpChallengeState(
			challengeId,
			phoneNumber.Value,
			purpose,
			hash,
			salt,
			nowUtc,
			expiresAtUtc,
			null,
			0);

		await _otpChallenges.AddAsync(challenge, cancellationToken);
		try
		{
			await _otpSender.SendAsync(phoneNumber.Value, code, cancellationToken);
		}
		catch (InvalidOperationException)
		{
			await _otpChallenges.TryConsumeAsync(
				challenge.Id,
				challenge.CodeHash,
				nowUtc,
				_configuration.MaximumOtpAttempts,
				cancellationToken);
			return Result<OtpRequestResponse>.Failure(
				new Error(IdentityErrorCodes.OtpDeliveryUnavailable, "One-time-code delivery is not configured."));
		}

		return Result<OtpRequestResponse>.Success(new OtpRequestResponse(challengeId, expiresAtUtc, null));
	}

	private async Task<Result> VerifyAndConsumeOtpAsync(
		string phoneNumberValue,
		Guid challengeId,
		string code,
		string purpose,
		CancellationToken cancellationToken)
	{
		if (challengeId == Guid.Empty || string.IsNullOrWhiteSpace(code) == true)
		{
			return Result.Failure(new Error(IdentityErrorCodes.OtpInvalid, "The one-time code is invalid."));
		}

		PlatformPhoneNumber phoneNumber;
		try
		{
			phoneNumber = PlatformPhoneNumber.Create(phoneNumberValue);
		}
		catch (ArgumentException)
		{
			return Result.Failure(new Error(IdentityErrorCodes.OtpInvalid, "The one-time code is invalid."));
		}

		var challenge = await _otpChallenges.FindAsync(challengeId, cancellationToken);
		if (challenge is null
			|| challenge.PhoneNumber != phoneNumber.Value
			|| challenge.Purpose != purpose
			|| challenge.ConsumedAtUtc is not null)
		{
			return Result.Failure(new Error(IdentityErrorCodes.OtpInvalid, "The one-time code is invalid."));
		}

		var nowUtc = _clock.UtcNow;
		if (challenge.ExpiresAtUtc <= nowUtc)
		{
			return Result.Failure(new Error(IdentityErrorCodes.OtpExpired, "The one-time code has expired."));
		}

		if (VerifyOtpHash(challenge, code) == false)
		{
			await _otpChallenges.RecordFailureAsync(
				challenge.Id,
				_configuration.MaximumOtpAttempts,
				cancellationToken);
			return Result.Failure(new Error(IdentityErrorCodes.OtpInvalid, "The one-time code is invalid."));
		}

		var consumed = await _otpChallenges.TryConsumeAsync(
			challenge.Id,
			challenge.CodeHash,
			nowUtc,
			_configuration.MaximumOtpAttempts,
			cancellationToken);
		if (consumed == false)
		{
			return Result.Failure(new Error(IdentityErrorCodes.OtpInvalid, "The one-time code is invalid."));
		}

		return Result.Success();
	}

	private async Task<Result<LoginResponse>> CreateLoginTicketAsync(
		PlatformUser user,
		CancellationToken cancellationToken)
	{
		var nowUtc = _clock.UtcNow;
		var sessionExpiresAtUtc = nowUtc.Add(_configuration.RefreshTokenLifetime);
		var session = AuthenticationSession.Create(user.Id, nowUtc, sessionExpiresAtUtc);
		await _sessions.AddAsync(session, cancellationToken);

		var ticket = _selectionTicketTokens.Create();
		var ticketExpiresAtUtc = nowUtc.Add(_configuration.SelectionTicketLifetime);
		try
		{
			await _tickets.AddAsync(
				user.Id,
				session.Id,
				ticket.Hash,
				nowUtc,
				ticketExpiresAtUtc,
				cancellationToken);
		}
		catch
		{
			await _sessions.RevokeAsync(session.Id, nowUtc, cancellationToken);
			throw;
		}

		_logger.LogInformation(
			"Platform user authentication succeeded for {PlatformUserId}",
			user.Id);
		return Result<LoginResponse>.Success(new LoginResponse(ticket.Token, ticketExpiresAtUtc));
	}

	private async Task RecordPasswordFailureAsync(
		PasswordCredentialState credential,
		DateTime nowUtc,
		CancellationToken cancellationToken)
	{
		var failedAccessCount = credential.FailedAccessCount + 1;
		DateTime? lockoutEndUtc = null;
		if (failedAccessCount >= _configuration.MaximumFailedPasswordAttempts)
		{
			lockoutEndUtc = nowUtc.Add(_configuration.LockoutDuration);
			failedAccessCount = 0;
		}

		await _credentials.UpdateFailureStateAsync(
			credential.PlatformUserId,
			failedAccessCount,
			lockoutEndUtc,
			nowUtc,
			cancellationToken);
	}

	private async Task<PlatformUser?> FindUserByPhoneAsync(
		string phoneNumber,
		CancellationToken cancellationToken)
	{
		try
		{
			var normalizedPhone = PlatformPhoneNumber.Create(phoneNumber);
			return await _users.FindByPhoneNumberAsync(normalizedPhone.Value, cancellationToken);
		}
		catch (ArgumentException)
		{
			return null;
		}
	}

	private bool VerifyOtpHash(OtpChallengeState challenge, string code)
	{
		try
		{
			var actualHash = _otpHashes.Hash(
				challenge.PhoneNumber,
				challenge.Purpose,
				code,
				challenge.Salt);
			var expectedBytes = Convert.FromHexString(challenge.CodeHash);
			var actualBytes = Convert.FromHexString(actualHash);
			return CryptographicOperations.FixedTimeEquals(expectedBytes, actualBytes);
		}
		catch (FormatException)
		{
			return false;
		}
	}

	private void VerifyDummyPassword(string? password)
	{
		_passwordHasher.Verify(
			_dummyUser,
			_dummyPasswordHash,
			password ?? CreateRandomSecret());
	}

	private static PlatformUser CreateDummyUser(DateTime nowUtc)
	{
		return PlatformUser.Create(
			PlatformPhoneNumber.Create("9000000000"),
			PlatformEmailAddress.Create("auth-placeholder@example.invalid"),
			nowUtc);
	}

	private static string CreateRandomSecret()
	{
		return Convert.ToBase64String(RandomNumberGenerator.GetBytes(32));
	}

	private static bool IsPasswordValid(string? password)
	{
		return string.IsNullOrWhiteSpace(password) == false
			&& password.Length >= 12
			&& password.Length <= 128;
	}

	private static Result<LoginResponse> InvalidCredentials()
	{
		return Result<LoginResponse>.Failure(
			new Error(IdentityErrorCodes.InvalidCredentials, "The supplied credentials are invalid."));
	}

	private static Result<LoginResponse> InvalidOtp()
	{
		return Result<LoginResponse>.Failure(
			new Error(IdentityErrorCodes.OtpInvalid, "The one-time code is invalid."));
	}

	private static Result<ManagementTokenSet> InvalidRefreshToken()
	{
		return Result<ManagementTokenSet>.Failure(
			new Error(IdentityErrorCodes.InvalidRefreshToken, "The refresh token is invalid or expired."));
	}

	private static Result PasswordPolicyFailure()
	{
		return Result.Failure(
			new Error(IdentityErrorCodes.PasswordPolicyFailed, "The password must contain between 12 and 128 characters."));
	}
}
