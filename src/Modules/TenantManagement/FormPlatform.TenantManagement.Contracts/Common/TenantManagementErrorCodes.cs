namespace FormPlatform.TenantManagement.Contracts.Common;

public static class TenantManagementErrorCodes
{
	public const string NotFound = "tenant_management.not_found";
	public const string InvalidRequest = "tenant_management.invalid_request";
	public const string PlatformAdminRequired = "tenant_management.platform_admin_required";
	public const string TenantAdminRequired = "tenant_management.tenant_admin_required";
	public const string UserNotFound = "tenant_management.user_not_found";
	public const string MembershipConflict = "tenant_management.membership_conflict";
	public const string LastTenantAdminRequired = "tenant_management.last_admin_required";
	public const string TenantCodeConflict = "tenant_management.tenant_code_conflict";
	public const string MembershipTransitionConflict = "tenant_management.membership_transition_conflict";
	public const string MembershipRequired = "tenant_management.membership_required";
	public const string MembershipInactive = "tenant_management.membership_inactive";
	public const string TenantUnavailable = "tenant_management.tenant_unavailable";
	public const string PlatformRoleRequired = "tenant_management.platform_role_required";
}
