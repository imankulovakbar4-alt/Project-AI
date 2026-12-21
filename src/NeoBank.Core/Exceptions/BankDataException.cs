namespace NeoBank.Core.Exceptions;

public sealed class BankDataException : BankException
{
    public BankDataException(string message)
        : base(message)
    {
    }

    public BankDataException(string message, Exception innerException)
        : base(message, innerException)
    {
    }
}
