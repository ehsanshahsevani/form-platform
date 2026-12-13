using FormPlatform.Application.Abstractions;
using FormPlatform.Identity.Contracts.Authentication;

namespace FormPlatform.Identity.Application.Authentication;

public interface IAuthenticationService
{
	Task<Result<LoginResponse>> LoginAsync(
		LoginRequest request,
		CancellationToken cancellationToken);

	Task<Result<LoginResponse>> LoginWithOtpAsync(
		OtpVerificationRequest request,
		CancellationToken cancellationToken);

	Task<Result<OtpRequestResponse>> RequestLoginOtpAsync(
		OtpRequest request,
		CancellationToken cancellationToken);

	Task<Result<OtpRequestResponse>> RequestPasswordRecoveryOtpAsync(
		OtpRequest request,
		CancellationToken cancellationToken);

	Task<Result> RecoverPasswordAsync(
		PasswordRecoveryRequest request,
		CancellationToken cancellationToken);

	Task<Result> ChangePasswordAsync(
		Guid authenticatedPlatformUserId,
		PasswordChangeRequest request,
		CancellationToken cancellationToken);

	Task<Result<ManagementTokenSet>> RefreshAsync(
		RefreshTokenRequest request,
		CancellationToken cancellationToken);

	Task<Result> LogoutAsync(
		Guid authenticatedSessionId,
		CancellationToken cancellationToken);

	Task<Result> LogoutAllAsync(
		Guid authenticatedPlatformUserId,
		CancellationToken cancellationToken);
}
