using FormPlatform.Identity.Application.Otp;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;

namespace FormPlatform.Identity.Infrastructure.Services;

internal sealed class DevelopmentOtpCodeSender(ILogger<DevelopmentOtpCodeSender> logger, IHostEnvironment environment)
	: FormPlatform.Identity.Application.Otp.IOtpCodeSender
{
	public Task SendAsync(string phoneNumber, string code, CancellationToken cancellationToken)
	{
		if (environment.IsDevelopment() == false)
		{
			throw new InvalidOperationException("The development OTP sender is available only in Development.");
		}

		logger.LogInformation(
			"Development OTP for {PhoneNumber}: {OtpCode}",
			phoneNumber,
			code);
			
		return Task.CompletedTask;
	}
}
