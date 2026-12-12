using FormPlatform.Identity.Application;

namespace FormPlatform.Identity.Infrastructure;

internal sealed class UnavailableOtpCodeSender : IOtpCodeSender
{
	public Task SendAsync(string phoneNumber, string code, CancellationToken cancellationToken)
	{
		throw new InvalidOperationException("No production SMS provider is configured.");
	}
}
