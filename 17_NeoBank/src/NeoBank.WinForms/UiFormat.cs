using System.Globalization;

namespace NeoBank.WinForms;

internal static class UiFormat
{
    private static readonly CultureInfo _moneyCulture = CultureInfo.GetCultureInfo("ru-RU");

    public static string Money(decimal amount)
    {
        return amount.ToString("N2", _moneyCulture) + " KZT";
    }

    public static string Date(DateTime utc)
    {
        return utc.ToLocalTime().ToString("dd.MM.yyyy HH:mm", _moneyCulture);
    }

    public static string AccountNumber(string accountNumber)
    {
        if (accountNumber.Length != 18)
        {
            return accountNumber;
        }

        return $"{accountNumber[..2]} {accountNumber[2..6]} {accountNumber[6..10]} {accountNumber[10..14]} {accountNumber[14..18]}";
    }
}
