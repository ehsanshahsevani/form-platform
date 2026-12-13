namespace FormPlatform.Identity.Application.Common;

public interface IIdentityConfiguration
{
	TimeSpan AccessTokenLifetime { get; }
	TimeSpan RefreshTokenLifetime { get; }
	TimeSpan SelectionTicketLifetime { get; }
	TimeSpan OtpLifetime { get; }
	TimeSpan LockoutDuration { get; }
	int MaximumFailedPasswordAttempts { get; }
	int MaximumOtpAttempts { get; }
	int MaximumOtpRequestsPerWindow { get; }
	TimeSpan OtpRequestWindow { get; }
}
