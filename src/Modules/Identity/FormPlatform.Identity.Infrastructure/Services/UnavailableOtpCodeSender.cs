using FormPlatform.Identity.Application.Otp;

namespace FormPlatform.Identity.Infrastructure.Services;

internal sealed class UnavailableOtpCodeSender : IOtpCodeSender
{
	public Task SendAsync(string phoneNumber, string code, CancellationToken cancellationToken)
	{
		throw new InvalidOperationException("No production SMS provider is configured.");
	}
}
