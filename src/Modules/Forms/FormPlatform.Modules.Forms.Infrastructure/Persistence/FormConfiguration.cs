using FormPlatform.Modules.Forms.Domain.Forms;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace FormPlatform.Modules.Forms.Infrastructure.Persistence;

internal sealed class FormConfiguration(bool isSqlServer) : IEntityTypeConfiguration<Form>
{
	public void Configure(EntityTypeBuilder<Form> builder)
	{
		builder.ToTable("Forms");
		builder.HasKey(form => form.Id);
		builder.HasAlternateKey(form => new { form.TenantId, form.Id })
			.HasName("AK_Forms_TenantId_Id");
		builder.Property(form => form.Code).HasMaxLength(100).IsRequired();
		builder.Property(form => form.Name).HasMaxLength(200).IsRequired();
		builder.Property(form => form.Description).HasMaxLength(2000);

		if (isSqlServer == true)
		{
			builder.Property<byte[]>("RowVersion").IsRowVersion().IsRequired();
		}
		else
		{
			builder.Property<uint>("xmin").IsRowVersion();
		}
		builder.HasIndex(form => new { form.TenantId, form.Code }).IsUnique();
		builder.HasMany(form => form.Versions)
			.WithOne()
			.HasForeignKey(version => new { version.TenantId, version.FormId })
			.HasPrincipalKey(form => new { form.TenantId, form.Id })
			.OnDelete(DeleteBehavior.Cascade);
		builder.Navigation(form => form.Versions)
			.HasField("_versions")
			.UsePropertyAccessMode(PropertyAccessMode.Field);
	}
}
