using FormPlatform.Identity.Application.Common;

namespace FormPlatform.Identity.Infrastructure.Configuration;

internal sealed class ConfiguredIdentityConfiguration(IdentitySecuritySettings settings) : IIdentityConfiguration
{
	public TimeSpan AccessTokenLifetime
	{
		get
		{
			return TimeSpan.FromMinutes(settings.AccessTokenLifetimeMinutes);
		}
	}

	public TimeSpan RefreshTokenLifetime
	{
		get
		{
			return TimeSpan.FromDays(settings.RefreshTokenLifetimeDays);
		}
	}

	public TimeSpan SelectionTicketLifetime
	{
		get
		{
			return TimeSpan.FromMinutes(settings.SelectionTicketLifetimeMinutes);
		}
	}

	public TimeSpan OtpLifetime
	{
		get
		{
			return TimeSpan.FromMinutes(settings.OtpLifetimeMinutes);
		}
	}

	public TimeSpan LockoutDuration
	{
		get
		{
			return TimeSpan.FromMinutes(settings.LockoutDurationMinutes);
		}
	}

	public int MaximumFailedPasswordAttempts
	{
		get
		{
			return settings.MaximumFailedPasswordAttempts;
		}
	}

	public int MaximumOtpAttempts
	{
		get
		{
			return settings.MaximumOtpAttempts;
		}
	}

	public int MaximumOtpRequestsPerWindow
	{
		get
		{
			return settings.MaximumOtpRequestsPerWindow;
		}
	}

	public TimeSpan OtpRequestWindow
	{
		get
		{
			return TimeSpan.FromMinutes(settings.OtpRequestWindowMinutes);
		}
	}
}
