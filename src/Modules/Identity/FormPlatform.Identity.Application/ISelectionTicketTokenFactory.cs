namespace FormPlatform.Identity.Application;

public interface ISelectionTicketTokenFactory
{
	(string Token, string Hash) Create();
	string Hash(string token);
}
