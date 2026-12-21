using NeoBank.Core.Services;

namespace NeoBank.Core.Tests;

public sealed class AccountNumberGeneratorTests
{
    [Fact]
    public void Generate_CreatesUniqueKazakhIbanLikeNumber()
    {
        var existing = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

        for (int i = 0; i < 50; i++)
        {
            string number = AccountNumberGenerator.Generate(existing);

            Assert.Equal(18, number.Length);
            Assert.StartsWith("KZ", number, StringComparison.Ordinal);
            Assert.True(number[2..].All(char.IsAsciiDigit));
            Assert.True(existing.Add(number));
        }
    }
}
