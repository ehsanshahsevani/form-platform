namespace FormPlatform.Identity.Application;

public interface IOtpCodeSender
{
	Task SendAsync(string phoneNumber, string code, CancellationToken cancellationToken);
}
