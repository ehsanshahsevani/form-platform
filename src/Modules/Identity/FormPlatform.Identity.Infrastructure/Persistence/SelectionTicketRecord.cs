namespace FormPlatform.Identity.Infrastructure.Persistence;

public sealed class SelectionTicketRecord
{
	public Guid Id { get; set; }
	public Guid PlatformUserId { get; set; }
	public Guid SessionId { get; set; }
	public string TicketHash { get; set; } = string.Empty;
	public DateTime CreatedAtUtc { get; set; }
	public DateTime ExpiresAtUtc { get; set; }
	public DateTime? ConsumedAtUtc { get; set; }
}
