using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace FormPlatform.Identity.Infrastructure.Persistence;

internal sealed class SelectionTicketConfiguration : IEntityTypeConfiguration<SelectionTicketRecord>
{
	public void Configure(EntityTypeBuilder<SelectionTicketRecord> builder)
	{
		builder.ToTable("PlatformSessionTickets");
		builder.HasKey(ticket => ticket.Id);
		builder.Property(ticket => ticket.TicketHash).HasMaxLength(64).IsRequired();
		builder.HasIndex(ticket => ticket.TicketHash).IsUnique();
		builder.HasIndex(ticket => ticket.ExpiresAtUtc);
		builder.HasOne<AuthenticationSessionRecord>()
			.WithMany()
			.HasPrincipalKey(session => new
			{
				session.Id,
				session.PlatformUserId
			})
			.HasForeignKey(ticket => new
			{
				ticket.SessionId,
				ticket.PlatformUserId
			})
			.OnDelete(DeleteBehavior.Cascade);
	}
}
