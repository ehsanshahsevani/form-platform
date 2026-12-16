namespace FormPlatform.Integration.Domain.Integrations;

public enum IntegrationPermission
{
	FormMetadataRead = 1,
	FormRuntimeAccess = 2,
	SubmissionCreate = 3,
	SubmissionRead = 4,
	TenantFormManagement = 5,
	PlatformFormManagement = 6,
	PlatformAdminProvisioning = 7,
	TenantAdminProvisioning = 8
}
