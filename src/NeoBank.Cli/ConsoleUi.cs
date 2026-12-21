using System.Globalization;
using System.Text;

namespace NeoBank.Cli;

internal static class ConsoleUi
{
    private static readonly CultureInfo _moneyCulture = CultureInfo.GetCultureInfo("ru-RU");

    public static void WriteBanner()
    {
        Console.WriteLine();
        WriteColor("  ╔══════════════════════════════════════════╗", ConsoleColor.DarkCyan);
        WriteColor("  ║            NeoBank — банк в консоли      ║", ConsoleColor.Cyan);
        WriteColor("  ╚══════════════════════════════════════════╝", ConsoleColor.DarkCyan);
        Console.WriteLine();
    }

    public static void WriteHeader(string title)
    {
        Console.WriteLine();
        WriteColor($"── {title} " + new string('─', Math.Max(4, 48 - title.Length)), ConsoleColor.DarkCyan);
    }

    public static void WriteSuccess(string message)
    {
        WriteColor("[OK] " + message, ConsoleColor.Green);
    }

    public static void WriteError(string message)
    {
        WriteColor("[!] " + message, ConsoleColor.Red);
    }

    public static void WriteInfo(string message)
    {
        WriteColor("[i] " + message, ConsoleColor.DarkGray);
    }

    public static string Prompt(string label)
    {
        Console.Write($"{label}: ");
        string? value = Console.ReadLine();
        if (Console.IsInputRedirected)
        {
            Console.WriteLine(value ?? string.Empty);
        }

        return value ?? string.Empty;
    }

    public static string PromptPassword(string label)
    {
        Console.Write($"{label}: ");
        if (Console.IsInputRedirected)
        {
            string redirected = Console.ReadLine() ?? string.Empty;
            Console.WriteLine(new string('*', redirected.Length));
            return redirected;
        }

        var buffer = new StringBuilder();
        while (true)
        {
            ConsoleKeyInfo key = Console.ReadKey(intercept: true);
            if (key.Key == ConsoleKey.Enter)
            {
                Console.WriteLine();
                return buffer.ToString();
            }

            if (key.Key == ConsoleKey.Backspace)
            {
                if (buffer.Length > 0)
                {
                    buffer.Length--;
                    Console.Write("\b \b");
                }

                continue;
            }

            if (!char.IsControl(key.KeyChar))
            {
                buffer.Append(key.KeyChar);
                Console.Write('*');
            }
        }
    }

    public static decimal PromptAmount(string label)
    {
        while (true)
        {
            string input = Prompt(label).Trim();
            string normalized = input.Replace(',', '.');
            if (decimal.TryParse(normalized, NumberStyles.Number, CultureInfo.InvariantCulture, out decimal amount))
            {
                return amount;
            }

            WriteError("Введите сумму числом, например 1500 или 1500.50.");
        }
    }

    public static int PromptMenuChoice(string title, IReadOnlyList<string> options, bool showExit = true, string exitLabel = "Назад")
    {
        while (true)
        {
            WriteHeader(title);
            for (int i = 0; i < options.Count; i++)
            {
                Console.WriteLine($"  {i + 1}. {options[i]}");
            }

            if (showExit)
            {
                Console.WriteLine($"  0. {exitLabel}");
            }

            Console.Write("Выберите пункт: ");
            string? line = Console.ReadLine();
            if (line is null)
            {
                return 0;
            }

            if (Console.IsInputRedirected)
            {
                Console.WriteLine(line);
            }

            string input = line.Trim();
            if (int.TryParse(input, out int choice))
            {
                if (showExit && choice == 0)
                {
                    return 0;
                }

                if (choice >= 1 && choice <= options.Count)
                {
                    return choice;
                }
            }

            WriteError("Некорректный пункт меню. Попробуйте ещё раз.");
        }
    }

    public static string FormatMoney(decimal amount)
    {
        return $"{amount.ToString("N2", _moneyCulture)} KZT";
    }

    public static string FormatDate(DateTime utc)
    {
        return utc.ToLocalTime().ToString("dd.MM.yyyy HH:mm", _moneyCulture);
    }

    private static void WriteColor(string text, ConsoleColor color)
    {
        if (Console.IsOutputRedirected)
        {
            Console.WriteLine(text);
            return;
        }

        ConsoleColor previous = Console.ForegroundColor;
        Console.ForegroundColor = color;
        Console.WriteLine(text);
        Console.ForegroundColor = previous;
    }
}
