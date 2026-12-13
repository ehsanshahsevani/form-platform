namespace FormPlatform.Identity.Infrastructure.Configuration;

public sealed class IdentitySecuritySettings
{
	public int AccessTokenLifetimeMinutes { get; set; } = 10;
	public int RefreshTokenLifetimeDays { get; set; } = 7;
	public int SelectionTicketLifetimeMinutes { get; set; } = 2;
	public int OtpLifetimeMinutes { get; set; } = 5;
	public int LockoutDurationMinutes { get; set; } = 15;
	public int MaximumFailedPasswordAttempts { get; set; } = 5;
	public int MaximumOtpAttempts { get; set; } = 5;
	public int MaximumOtpRequestsPerWindow { get; set; } = 3;
	public int OtpRequestWindowMinutes { get; set; } = 15;
	public string? OtpHashKey { get; set; }
}
