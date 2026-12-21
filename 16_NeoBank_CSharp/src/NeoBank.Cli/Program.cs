using System.Text;

using NeoBank.Core.Exceptions;
using NeoBank.Core.Models;
using NeoBank.Core.Services;
using NeoBank.Core.Storage;

namespace NeoBank.Cli;

public static class Program
{
    public static int Main(string[] args)
    {
        Console.OutputEncoding = Encoding.UTF8;

        if (args.Any(argument => argument is "--help" or "-h" or "/?"))
        {
            PrintHelp();
            return 0;
        }

        if (!TryResolveDataPath(args, out string dataPath, out string? argumentError))
        {
            ConsoleUi.WriteError(argumentError ?? "Некорректные аргументы командной строки.");
            PrintHelp();
            return 1;
        }

        try
        {
            var service = new BankService(new JsonBankRepository(dataPath));
            Run(service, dataPath);
            return 0;
        }
        catch (BankDataException exception)
        {
            ConsoleUi.WriteError(exception.Message);
            return 1;
        }
        catch (IOException exception)
        {
            ConsoleUi.WriteError($"Ошибка работы с файлом данных: {exception.Message}");
            return 1;
        }
        catch (UnauthorizedAccessException exception)
        {
            ConsoleUi.WriteError($"Нет доступа к файлу данных: {exception.Message}");
            return 1;
        }
    }

    private static void Run(BankService service, string dataPath)
    {
        ConsoleUi.WriteBanner();
        ConsoleUi.WriteInfo($"Файл данных: {dataPath}");

        while (true)
        {
            if (service.IsAuthenticated)
            {
                RunAuthenticatedMenu(service);
            }
            else
            {
                RunGuestMenu(service);
            }
        }
    }

    private static void RunGuestMenu(BankService service)
    {
        int choice = ConsoleUi.PromptMenuChoice(
            "Главное меню",
            ["Войти", "Зарегистрироваться", "Выход"],
            showExit: false);

        try
        {
            switch (choice)
            {
                case 1:
                    Login(service);
                    break;
                case 2:
                    Register(service);
                    break;
                case 3:
                case 0:
                    Console.WriteLine("До встречи в NeoBank!");
                    Environment.Exit(0);
                    break;
            }
        }
        catch (BankException exception)
        {
            ConsoleUi.WriteError(exception.Message);
        }
    }

    private static void RunAuthenticatedMenu(BankService service)
    {
        User user = service.CurrentUser!;
        ConsoleUi.WriteHeader("Личный кабинет");
        Console.WriteLine($"  Клиент: {user.FullName} ({user.Login})");
        Console.WriteLine($"  Счёт:   {FormatAccountNumber(user.AccountNumber)}");
        Console.WriteLine($"  Баланс: {ConsoleUi.FormatMoney(user.Balance)}");

        int choice = ConsoleUi.PromptMenuChoice(
            "Операции",
            [
                "Пополнить счёт",
                "Снять наличные",
                "Перевести средства",
                "История операций",
                "Сменить пароль",
            ],
            exitLabel: "Выйти из аккаунта");

        if (choice == 0)
        {
            service.Logout();
            ConsoleUi.WriteSuccess("Вы вышли из аккаунта.");
            return;
        }

        try
        {
            switch (choice)
            {
                case 1:
                    Deposit(service);
                    break;
                case 2:
                    Withdraw(service);
                    break;
                case 3:
                    Transfer(service);
                    break;
                case 4:
                    ShowHistory(service);
                    break;
                case 5:
                    ChangePassword(service);
                    break;
            }
        }
        catch (BankException exception)
        {
            ConsoleUi.WriteError(exception.Message);
        }
    }

    private static void Login(BankService service)
    {
        ConsoleUi.WriteHeader("Вход");
        string login = ConsoleUi.Prompt("Логин");
        string password = ConsoleUi.PromptPassword("Пароль");
        User user = service.Login(login, password);
        ConsoleUi.WriteSuccess($"Добро пожаловать, {user.FullName}!");
    }

    private static void Register(BankService service)
    {
        ConsoleUi.WriteHeader("Регистрация");
        string login = ConsoleUi.Prompt("Придумайте логин (3–20 символов: a-z, 0-9, _)");
        string fullName = ConsoleUi.Prompt("Имя и фамилия");
        string password = ConsoleUi.PromptPassword("Пароль (минимум 8 символов, буква и цифра)");

        User registered = service.Register(login, fullName, password);
        service.Login(registered.Login, password);
        ConsoleUi.WriteSuccess("Аккаунт создан! Вы вошли в систему.");
        ConsoleUi.WriteInfo($"Ваш номер счёта: {FormatAccountNumber(registered.AccountNumber)}");
        ConsoleUi.WriteInfo("Сохраните номер счёта — он понадобится для переводов.");
    }

    private static void Deposit(BankService service)
    {
        ConsoleUi.WriteHeader("Пополнение счёта");
        decimal amount = ConsoleUi.PromptAmount("Сумма пополнения");
        BankTransaction transaction = service.Deposit(amount);
        ConsoleUi.WriteSuccess($"Счёт пополнен на {ConsoleUi.FormatMoney(transaction.Amount)}.");
        Console.WriteLine($"  Новый баланс: {ConsoleUi.FormatMoney(transaction.BalanceAfter)}");
    }

    private static void Withdraw(BankService service)
    {
        ConsoleUi.WriteHeader("Снятие наличных");
        decimal amount = ConsoleUi.PromptAmount("Сумма снятия");
        BankTransaction transaction = service.Withdraw(amount);
        ConsoleUi.WriteSuccess($"Снято {ConsoleUi.FormatMoney(transaction.Amount)}.");
        Console.WriteLine($"  Новый баланс: {ConsoleUi.FormatMoney(transaction.BalanceAfter)}");
    }

    private static void Transfer(BankService service)
    {
        ConsoleUi.WriteHeader("Перевод средств");
        string account = ConsoleUi.Prompt("Номер счёта получателя (KZ и 16 цифр)");
        decimal amount = ConsoleUi.PromptAmount("Сумма перевода");
        string description = ConsoleUi.Prompt("Комментарий к переводу (необязательно)");
        service.Transfer(account, amount, string.IsNullOrWhiteSpace(description) ? "Перевод" : description);
        ConsoleUi.WriteSuccess($"Перевод на {ConsoleUi.FormatMoney(amount)} выполнен.");
        Console.WriteLine($"  Новый баланс: {ConsoleUi.FormatMoney(service.GetBalance())}");
    }

    private static void ShowHistory(BankService service)
    {
        ConsoleUi.WriteHeader("История операций");
        IReadOnlyList<BankTransaction> transactions = service.GetTransactions();
        if (transactions.Count == 0)
        {
            ConsoleUi.WriteInfo("Операций пока нет.");
            return;
        }

        Console.WriteLine($"  {"Дата и время",-17} {"Тип",-18} {"Сумма",14} {"Баланс",14}  Описание");
        Console.WriteLine($"  {new string('─', 17)} {new string('─', 18)} {new string('─', 14)} {new string('─', 14)}  {new string('─', 24)}");
        foreach (BankTransaction transaction in transactions)
        {
            string counterparty = string.IsNullOrEmpty(transaction.CounterpartyAccount)
                ? string.Empty
                : $" [{FormatAccountNumber(transaction.CounterpartyAccount)}]";
            Console.WriteLine(
                $"  {ConsoleUi.FormatDate(transaction.TimestampUtc),-17} " +
                $"{BankService.FormatTransactionType(transaction.Type),-18} " +
                $"{ConsoleUi.FormatMoney(transaction.Amount),14} " +
                $"{ConsoleUi.FormatMoney(transaction.BalanceAfter),14}  " +
                $"{transaction.Description}{counterparty}");
        }
    }

    private static void ChangePassword(BankService service)
    {
        ConsoleUi.WriteHeader("Смена пароля");
        string current = ConsoleUi.PromptPassword("Текущий пароль");
        string newPassword = ConsoleUi.PromptPassword("Новый пароль");
        string confirmation = ConsoleUi.PromptPassword("Повторите новый пароль");
        if (!string.Equals(newPassword, confirmation, StringComparison.Ordinal))
        {
            ConsoleUi.WriteError("Пароли не совпадают.");
            return;
        }

        service.ChangePassword(current, newPassword);
        ConsoleUi.WriteSuccess("Пароль успешно изменён.");
    }

    private static bool TryResolveDataPath(string[] args, out string dataPath, out string? error)
    {
        dataPath = string.Empty;
        error = null;

        for (int i = 0; i < args.Length; i++)
        {
            if (args[i] is "--data" or "-d")
            {
                if (i + 1 >= args.Length || string.IsNullOrWhiteSpace(args[i + 1]))
                {
                    error = "После --data нужно указать путь к файлу данных.";
                    return false;
                }

                dataPath = args[i + 1];
                return true;
            }
        }

        string? environmentPath = Environment.GetEnvironmentVariable("NEOBANK_DATA_FILE");
        dataPath = !string.IsNullOrWhiteSpace(environmentPath)
            ? environmentPath
            : Path.Combine("data", "bank.json");
        return true;
    }

    private static string FormatAccountNumber(string accountNumber)
    {
        if (accountNumber.Length != 18)
        {
            return accountNumber;
        }

        return $"{accountNumber[..2]} {accountNumber[2..6]} {accountNumber[6..10]} {accountNumber[10..14]} {accountNumber[14..18]}";
    }

    private static void PrintHelp()
    {
        Console.WriteLine("NeoBank — простое банковское консольное приложение.");
        Console.WriteLine();
        Console.WriteLine("Использование:");
        Console.WriteLine("  dotnet run --project src/NeoBank.Cli");
        Console.WriteLine("  dotnet run --project src/NeoBank.Cli -- --data <путь к bank.json>");
        Console.WriteLine();
        Console.WriteLine("Параметры:");
        Console.WriteLine("  -d, --data <file>  путь к JSON-файлу с данными (по умолчанию ./data/bank.json)");
        Console.WriteLine("  -h, --help         показать эту справку");
        Console.WriteLine();
        Console.WriteLine("Переменные окружения:");
        Console.WriteLine("  NEOBANK_DATA_FILE  альтернативный путь к JSON-файлу с данными");
    }
}
