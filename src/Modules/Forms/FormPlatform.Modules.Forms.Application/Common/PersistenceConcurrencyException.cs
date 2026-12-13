namespace FormPlatform.Modules.Forms.Application.Common;

/// <summary>Signals a persistence conflict that callers may resolve by reloading and retrying.</summary>
public sealed class PersistenceConcurrencyException : Exception
{
	public PersistenceConcurrencyException(string message, Exception? innerException = null)
		: base(message, innerException)
	{
	}
}
