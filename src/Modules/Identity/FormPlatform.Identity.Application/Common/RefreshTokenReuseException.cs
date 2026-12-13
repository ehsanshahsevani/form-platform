namespace FormPlatform.Identity.Application.Common;

public sealed class RefreshTokenReuseException : Exception
{
	public RefreshTokenReuseException()
		: base("The refresh token was already used or the session is no longer active.")
	{
	}
}
