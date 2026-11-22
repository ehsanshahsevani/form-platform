namespace FormPlatform.Application.Abstractions;

public interface IClock
{
	DateTime UtcNow { get; }
}
