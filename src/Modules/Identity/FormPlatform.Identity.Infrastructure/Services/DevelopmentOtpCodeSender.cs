using FormPlatform.Identity.Application.Otp;
using Microsoft.Extensions.Hosting;

namespace FormPlatform.Identity.Infrastructure.Services;

internal sealed class DevelopmentOtpCodeSender(IHostEnvironment environment)
	: FormPlatform.Identity.Application.Otp.IOtpCodeSender
{
	public Task SendAsync(string phoneNumber, string code, CancellationToken cancellationToken)
	{
		if (environment.IsDevelopment() == false)
		{
			throw new InvalidOperationException("The development OTP sender is available only in Development.");
		}

		Console.WriteLine("Development OTP code: {0}", code);

		return Task.CompletedTask;
	}
}
