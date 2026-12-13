using FormPlatform.Modules.Forms.Domain.Forms;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace FormPlatform.Modules.Forms.Infrastructure.Persistence;

internal sealed class FormVersionConfiguration : IEntityTypeConfiguration<FormVersion>
{
	public void Configure(EntityTypeBuilder<FormVersion> builder)
	{
		builder.ToTable("FormVersions", table => table.HasCheckConstraint(
			"CK_FormVersions_PublicationState",
			"([Status] = 0 AND [PublishedAtUtc] IS NULL) OR ([Status] IN (1, 2) AND [PublishedAtUtc] IS NOT NULL)"));
		builder.HasKey(version => version.Id);
		builder.Property(version => version.Schema).HasColumnType("nvarchar(max)").IsRequired();
		builder.Property(version => version.AccessMode)
			.HasDefaultValue(FormAccessMode.AuthenticatedIntegration)
			.HasSentinel((FormAccessMode)0)
			.IsRequired();
		builder.Property<byte[]>("RowVersion").IsRowVersion().IsRequired();
		builder.HasIndex(version => new { version.FormId, version.VersionNumber }).IsUnique();
	}
}
