namespace FormPlatform.Application.Abstractions;

public sealed class SystemClock : IClock
{
	public DateTime UtcNow
	{
		get
		{
			return DateTime.UtcNow;
		}
	}
}
