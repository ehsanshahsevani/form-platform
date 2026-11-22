namespace FormPlatform.Application.Abstractions;

public interface ICurrentUser
{
	Guid UserId { get; }
}
