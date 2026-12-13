namespace FormPlatform.TenantManagement.Infrastructure.Persistence;

public sealed class PlatformRoleRecord
{
	public Guid PlatformUserId { get; set; }
	public int Role { get; set; }
}
