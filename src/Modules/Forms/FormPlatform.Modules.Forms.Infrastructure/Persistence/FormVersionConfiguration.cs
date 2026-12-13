using FormPlatform.Modules.Forms.Domain.Forms;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace FormPlatform.Modules.Forms.Infrastructure.Persistence;

internal sealed class FormVersionConfiguration(bool isSqlServer) : IEntityTypeConfiguration<FormVersion>
{
	public void Configure(EntityTypeBuilder<FormVersion> builder)
	{
		var publicationStateConstraintSql = isSqlServer == true
			? "([Status] = 0 AND [PublishedAtUtc] IS NULL) OR ([Status] IN (1, 2) AND [PublishedAtUtc] IS NOT NULL)"
			: "(\"Status\" = 0 AND \"PublishedAtUtc\" IS NULL) OR (\"Status\" IN (1, 2) AND \"PublishedAtUtc\" IS NOT NULL)";
		builder.ToTable("FormVersions", table => table.HasCheckConstraint(
			"CK_FormVersions_PublicationState",
			publicationStateConstraintSql));
		builder.HasKey(version => version.Id);
		builder.Property(version => version.Schema)
			.HasColumnType(isSqlServer == true ? "nvarchar(max)" : "text")
			.IsRequired();
		builder.Property(version => version.AccessMode)
			.HasDefaultValue(FormAccessMode.AuthenticatedIntegration)
			.HasSentinel((FormAccessMode)0)
			.IsRequired();

		if (isSqlServer == true)
		{
			builder.Property<byte[]>("RowVersion").IsRowVersion().IsRequired();
		}
		else
		{
			builder.Property<uint>("xmin").IsRowVersion();
		}

		builder.HasIndex(version => new { version.FormId, version.VersionNumber }).IsUnique();
	}
}
