using FormPlatform.Modules.Forms.Domain.Forms;
using FormPlatform.Modules.Forms.Domain.Submissions;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace FormPlatform.Modules.Forms.Infrastructure.Persistence;

internal sealed class SubmissionConfiguration : IEntityTypeConfiguration<Submission>
{
	public void Configure(EntityTypeBuilder<Submission> builder)
	{
		builder.HasKey(submission => submission.Id);
		builder.Property(submission => submission.DataJson).IsRequired();
		builder.Property(submission => submission.ExternalSubjectId).HasMaxLength(256);
		builder.Property(submission => submission.Issuer).HasMaxLength(512);
		builder.HasIndex(submission => new { submission.TenantId, submission.FormId, submission.CreatedAtUtc });
		builder.HasOne<FormVersion>()
			.WithMany()
			.HasForeignKey(submission => new { submission.FormId, submission.FormVersionId })
			.HasPrincipalKey(version => new { version.FormId, version.Id })
			.OnDelete(DeleteBehavior.NoAction);
	}
}
