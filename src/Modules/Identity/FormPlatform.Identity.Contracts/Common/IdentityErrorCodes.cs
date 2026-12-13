namespace FormPlatform.Identity.Contracts.Common;

public static class IdentityErrorCodes
{
	public const string InvalidCredentials = "identity.invalid_credentials";
	public const string PlatformUserDisabled = "identity.platform_user_disabled";
	public const string AccountLocked = "identity.account_locked";
	public const string InvalidSelectionTicket = "identity.invalid_selection_ticket";
	public const string ExpiredSelectionTicket = "identity.expired_selection_ticket";
	public const string InvalidRefreshToken = "identity.invalid_refresh_token";
	public const string RefreshTokenReuseDetected = "identity.refresh_token_reuse_detected";
	public const string SessionRevoked = "identity.session_revoked";
	public const string OtpInvalid = "identity.otp_invalid";
	public const string OtpExpired = "identity.otp_expired";
	public const string OtpRateLimited = "identity.otp_rate_limited";
	public const string PasswordPolicyFailed = "identity.password_policy_failed";
	public const string PasswordChangeRequired = "identity.password_change_required";
	public const string OtpDeliveryUnavailable = "identity.otp_delivery_unavailable";
	public const string ManagementScopeUnavailable = "identity.management_scope_unavailable";
}
