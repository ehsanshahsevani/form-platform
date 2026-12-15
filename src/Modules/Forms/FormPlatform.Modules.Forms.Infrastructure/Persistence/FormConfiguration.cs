using FormPlatform.Modules.Forms.Domain.Forms;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace FormPlatform.Modules.Forms.Infrastructure.Persistence;

internal sealed class FormConfiguration : IEntityTypeConfiguration<Form>
{
	public void Configure(EntityTypeBuilder<Form> builder)
	{
		builder.HasKey(form => form.Id);
		builder.Property(form => form.Code).HasMaxLength(100).IsRequired();
		builder.Property(form => form.Name).HasMaxLength(200).IsRequired();
		builder.Property(form => form.Description).HasMaxLength(2000);
		builder.Property(form => form.Namespace).HasMaxLength(100);
		builder.Property(form => form.LocationKey).HasMaxLength(200);

		builder.Property<uint>("xmin").IsRowVersion();
		builder.HasIndex(form => new { form.TenantId, form.Code }).IsUnique();
		builder.HasIndex(form => new { form.TenantId, form.Namespace, form.LocationKey }).IsUnique();
		builder.HasMany(form => form.Versions)
			.WithOne()
			.HasForeignKey(version => version.FormId)
			.OnDelete(DeleteBehavior.Cascade);
		builder.HasOne<FormVersion>()
			.WithMany()
			.HasForeignKey(form => new { form.BaseFormId, form.BaseFormVersionId })
			.HasPrincipalKey(version => new { version.FormId, version.Id })
			.OnDelete(DeleteBehavior.NoAction);
		builder.Navigation(form => form.Versions)
			.HasField("_versions")
			.UsePropertyAccessMode(PropertyAccessMode.Field);
	}
}
