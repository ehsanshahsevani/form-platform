using FormPlatform.Application.Abstractions;
using FormPlatform.Identity.Application.Authentication;
using FormPlatform.Identity.Application.Passwords;
using FormPlatform.Identity.Contracts.Authentication;
using FormPlatform.Identity.Contracts.Common;
using FormPlatform.Identity.Domain.Users;
using Xunit;

namespace FormPlatform.Modules.Identity.UnitTests;

public sealed class AuthenticationServiceTests
{
	[Fact]
	public async Task Valid_password_login_creates_a_session_and_selection_ticket()
	{
		var dependencies = new AuthenticationServiceTestDependencies();
		var user = CreateUser(dependencies.UtcNow);
		dependencies.User = user;
		dependencies.Credential = new PasswordCredentialState(
			user.Id,
			"password-hash",
			0,
			null);
		var service = dependencies.CreateAuthenticationService();

		var result = await service.LoginAsync(
			new LoginRequest("9172033053", "a-valid-password"),
			CancellationToken.None);

		Assert.True(result.IsSuccess);
		Assert.True(dependencies.SessionWasAdded);
		Assert.True(dependencies.SelectionTicketWasAdded);
		Assert.Equal("test-token", result.Value.SelectionTicket);
	}

	[Fact]
	public async Task Invalid_password_login_records_a_failed_attempt()
	{
		var dependencies = new AuthenticationServiceTestDependencies();
		var user = CreateUser(dependencies.UtcNow);
		dependencies.User = user;
		dependencies.Credential = new PasswordCredentialState(
			user.Id,
			"password-hash",
			2,
			null);
		dependencies.PasswordVerificationResult = PasswordVerification.Failed;
		var service = dependencies.CreateAuthenticationService();

		var result = await service.LoginAsync(
			new LoginRequest("9172033053", "incorrect-password"),
			CancellationToken.None);

		Assert.False(result.IsSuccess);
		Assert.Equal(IdentityErrorCodes.InvalidCredentials, result.Error?.Code);
		Assert.Equal(3, dependencies.PasswordFailedAccessCount);
	}

	[Fact]
	public async Task Otp_login_consumes_the_challenge_and_rejects_reuse()
	{
		var dependencies = new AuthenticationServiceTestDependencies();
		dependencies.User = CreateUser(dependencies.UtcNow);
		var service = dependencies.CreateAuthenticationService();
		var request = await service.RequestLoginOtpAsync(
			new OtpRequest("9172033053"),
			CancellationToken.None);
		Assert.True(request.IsSuccess);
		Assert.NotNull(dependencies.OtpChallenge);
		Assert.NotNull(dependencies.SentOtpCode);

		var verification = new OtpVerificationRequest(
			"9172033053",
			request.Value.ChallengeId,
			dependencies.SentOtpCode);
		var login = await service.LoginWithOtpAsync(verification, CancellationToken.None);
		var replay = await service.LoginWithOtpAsync(verification, CancellationToken.None);

		Assert.True(login.IsSuccess);
		Assert.True(dependencies.OtpWasConsumed);
		Assert.False(replay.IsSuccess);
		Assert.Equal(IdentityErrorCodes.OtpInvalid, replay.Error?.Code);
	}

	[Fact]
	public async Task Reusing_a_consumed_refresh_token_revokes_its_session()
	{
		var dependencies = new AuthenticationServiceTestDependencies();
		dependencies.RefreshTokenSession = new AuthenticationSessionState(
			Guid.NewGuid(),
			Guid.NewGuid(),
			dependencies.UtcNow.AddDays(-1),
			dependencies.UtcNow.AddDays(10),
			null,
			1,
			Guid.NewGuid(),
			"TenantAdmin",
			false,
			true);
		var service = dependencies.CreateAuthenticationService();

		var result = await service.RefreshAsync(
			new RefreshTokenRequest("consumed-refresh-token"),
			CancellationToken.None);

		Assert.False(result.IsSuccess);
		Assert.Equal(IdentityErrorCodes.RefreshTokenReuseDetected, result.Error?.Code);
		Assert.True(dependencies.SessionWasRevoked);
	}

	private static PlatformUser CreateUser(DateTime nowUtc)
	{
		return PlatformUser.Create(
			PlatformPhoneNumber.Create("9172033053"),
			PlatformEmailAddress.Create("test@example.test"),
			nowUtc);
	}
}
