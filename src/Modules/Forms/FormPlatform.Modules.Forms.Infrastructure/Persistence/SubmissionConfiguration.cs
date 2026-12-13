using FormPlatform.Modules.Forms.Domain.Forms;
using FormPlatform.Modules.Forms.Domain.Submissions;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace FormPlatform.Modules.Forms.Infrastructure.Persistence;

internal sealed class SubmissionConfiguration : IEntityTypeConfiguration<Submission>
{
	public void Configure(EntityTypeBuilder<Submission> builder)
	{
		builder.ToTable("Submissions", table => table.HasCheckConstraint(
			"CK_Submissions_RespondentIdentity",
			"([ExternalSubjectId] IS NULL AND [IntegrationId] IS NULL AND [Issuer] IS NULL) OR ([ExternalSubjectId] IS NOT NULL AND [IntegrationId] IS NOT NULL AND [Issuer] IS NOT NULL)"));
		builder.HasKey(submission => submission.Id);
		builder.Property(submission => submission.DataJson).HasColumnType("nvarchar(max)").IsRequired();
		builder.Property(submission => submission.ExternalSubjectId).HasMaxLength(256);
		builder.Property(submission => submission.Issuer).HasMaxLength(512);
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
