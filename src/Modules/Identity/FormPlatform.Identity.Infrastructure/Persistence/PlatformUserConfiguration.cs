using FormPlatform.Identity.Domain.Users;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Microsoft.EntityFrameworkCore.Storage.ValueConversion;

namespace FormPlatform.Identity.Infrastructure.Persistence;

internal sealed class PlatformUserConfiguration : IEntityTypeConfiguration<PlatformUser>
{
	public void Configure(EntityTypeBuilder<PlatformUser> builder)
	{
		var phoneConverter = new ValueConverter<PlatformPhoneNumber, string>(
			phoneNumber => phoneNumber.Value,
			value => PlatformPhoneNumber.Create(value));
		var emailConverter = new ValueConverter<PlatformEmailAddress, string>(
			email => email.Value,
			value => PlatformEmailAddress.Create(value));

		builder.ToTable("PlatformUsers");
		builder.HasKey(user => user.Id);
		builder.Property(user => user.PhoneNumber)
			.HasConversion(phoneConverter)
			.HasMaxLength(10)
			.IsRequired();
		builder.Property(user => user.Email)
			.HasConversion(emailConverter)
			.HasMaxLength(320)
			.IsRequired();
		builder.Property(user => user.Status).HasConversion<string>().HasMaxLength(32);
		builder.Property(user => user.CredentialState).HasConversion<string>().HasMaxLength(32);
		builder.HasIndex(user => user.PhoneNumber).IsUnique();
	}
}
