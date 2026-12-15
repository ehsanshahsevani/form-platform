using FormPlatform.Modules.Forms.Domain.Forms;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace FormPlatform.Modules.Forms.Infrastructure.Persistence;

internal sealed class FormVersionConfiguration : IEntityTypeConfiguration<FormVersion>
{
	public void Configure(EntityTypeBuilder<FormVersion> builder)
	{
		builder.HasKey(version => version.Id);
		builder.HasAlternateKey(version => new { version.FormId, version.Id })
			.HasName("AK_FormVersions_FormId_Id");
		builder.Property(version => version.Schema).IsRequired();
		builder.Property(version => version.AccessMode)
			.HasDefaultValue(FormAccessMode.AuthenticatedIntegration)
			.HasSentinel((FormAccessMode)0)
			.IsRequired();

		builder.Property<uint>("xmin").IsRowVersion();

		builder.HasIndex(version => new { version.FormId, version.VersionNumber }).IsUnique();
		builder.HasOne<Form>()
			.WithMany()
			.HasForeignKey(version => version.FormId)
			.OnDelete(DeleteBehavior.NoAction);
	}
}
