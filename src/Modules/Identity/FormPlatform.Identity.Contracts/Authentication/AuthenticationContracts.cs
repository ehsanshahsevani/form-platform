using System.Text.Json.Serialization;

namespace FormPlatform.Identity.Contracts.Authentication;

public sealed record LoginRequest(
	[property: JsonPropertyName("phoneNumber")] string PhoneNumber,
	[property: JsonPropertyName("password")] string Password);

public sealed record OtpRequest(
	[property: JsonPropertyName("phoneNumber")] string PhoneNumber);

public sealed record OtpRequestResponse(
	[property: JsonPropertyName("challengeId")] Guid ChallengeId,
	[property: JsonPropertyName("expiresAtUtc")] DateTime ExpiresAtUtc,
	[property: JsonPropertyName("developmentCode"), JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] string? DevelopmentCode);

public sealed record OtpVerificationRequest(
	[property: JsonPropertyName("phoneNumber")] string PhoneNumber,
	[property: JsonPropertyName("challengeId")] Guid ChallengeId,
	[property: JsonPropertyName("code")] string Code);

public sealed record PasswordRecoveryRequest(
	[property: JsonPropertyName("challengeId")] Guid ChallengeId,
	[property: JsonPropertyName("phoneNumber")] string PhoneNumber,
	[property: JsonPropertyName("code")] string Code,
	[property: JsonPropertyName("newPassword")] string NewPassword);

public sealed record PasswordChangeRequest(
	[property: JsonPropertyName("currentPassword")] string CurrentPassword,
	[property: JsonPropertyName("newPassword")] string NewPassword);

public sealed record CurrentPlatformUserResponse(
	[property: JsonPropertyName("platformUserId")] Guid PlatformUserId,
	[property: JsonPropertyName("phoneNumber")] string PhoneNumber,
	[property: JsonPropertyName("email")] string Email);

public sealed record LoginResponse(
	[property: JsonPropertyName("selectionTicket")] string SelectionTicket,
	[property: JsonPropertyName("expiresAtUtc")] DateTime ExpiresAtUtc);

public sealed record RefreshTokenRequest(
	[property: JsonPropertyName("refreshToken")] string RefreshToken);

public sealed record ManagementTokenSet(
	[property: JsonPropertyName("accessToken")] string AccessToken,
	[property: JsonPropertyName("accessTokenExpiresAtUtc")] DateTime AccessTokenExpiresAtUtc,
	[property: JsonPropertyName("refreshToken")] string RefreshToken,
	[property: JsonPropertyName("refreshTokenExpiresAtUtc")] DateTime RefreshTokenExpiresAtUtc,
	[property: JsonPropertyName("activeTenantId")] Guid? ActiveTenantId);

public sealed record AuthenticatedPlatformSession(Guid PlatformUserId, Guid SessionId);

public enum PlatformSessionTicketStatus
{
	Valid = 1,
	Invalid = 2,
	Expired = 3,
	Consumed = 4
}

public sealed record PlatformSessionTicketValidation(
	PlatformSessionTicketStatus Status,
	AuthenticatedPlatformSession? Session);
