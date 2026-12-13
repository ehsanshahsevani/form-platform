namespace FormPlatform.Identity.Application.Otp;

public interface IOtpCodeSender
{
	Task SendAsync(string phoneNumber, string code, CancellationToken cancellationToken);
}
