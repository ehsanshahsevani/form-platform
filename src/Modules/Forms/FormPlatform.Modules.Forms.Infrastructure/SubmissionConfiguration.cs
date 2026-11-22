using FormPlatform.Modules.Forms.Domain;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace FormPlatform.Modules.Forms.Infrastructure;

internal sealed class SubmissionConfiguration : IEntityTypeConfiguration<Submission>
{
	public void Configure(EntityTypeBuilder<Submission> builder)
	{
		builder.ToTable("Submissions", "submissions");
		builder.HasKey(submission => submission.Id);
		builder.Property(submission => submission.DataJson).HasColumnType("nvarchar(max)").IsRequired();
		builder.HasIndex(submission => new { submission.TenantId, submission.FormId, submission.CreatedAtUtc });
		builder.HasOne<Form>()
			.WithMany()
			.HasForeignKey(submission => new { submission.TenantId, submission.FormId })
			.HasPrincipalKey(form => new { form.TenantId, form.Id })
			.OnDelete(DeleteBehavior.NoAction);
		builder.HasOne<FormVersion>()
			.WithMany()
			.HasForeignKey(submission => new { submission.TenantId, submission.FormId, submission.FormVersionId })
			.HasPrincipalKey(version => new { version.TenantId, version.FormId, version.Id })
			.OnDelete(DeleteBehavior.NoAction);
	}
}
