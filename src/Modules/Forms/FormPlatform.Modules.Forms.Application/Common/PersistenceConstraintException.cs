namespace FormPlatform.Modules.Forms.Application.Common;

public sealed class PersistenceConstraintException : Exception
{
	public PersistenceConstraintException(string message, Exception? innerException = null)
		: base(message, innerException)
	{
	}
}
