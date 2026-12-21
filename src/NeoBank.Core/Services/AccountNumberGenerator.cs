using System.Security.Cryptography;

using NeoBank.Core.Exceptions;

namespace NeoBank.Core.Services;

public static class AccountNumberGenerator
{
    private const int Length = 18;

    public static string Generate(ISet<string> existingNumbers)
    {
        ArgumentNullException.ThrowIfNull(existingNumbers);

        Span<char> chars = stackalloc char[Length];
        chars[0] = 'K';
        chars[1] = 'Z';

        for (int attempt = 0; attempt < 1000; attempt++)
        {
            for (int i = 2; i < Length; i++)
            {
                chars[i] = (char)('0' + RandomNumberGenerator.GetInt32(10));
            }

            string number = new(chars);
            if (!existingNumbers.Contains(number))
            {
                return number;
            }
        }

        throw new BankException("Не удалось сгенерировать уникальный номер счёта.");
    }
}
