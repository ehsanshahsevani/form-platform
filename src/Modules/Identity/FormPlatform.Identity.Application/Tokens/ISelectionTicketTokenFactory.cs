namespace FormPlatform.Identity.Application.Tokens;

public interface ISelectionTicketTokenFactory
{
	(string Token, string Hash) Create();
	string Hash(string token);
}
