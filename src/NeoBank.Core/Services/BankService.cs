using NeoBank.Core.Exceptions;
using NeoBank.Core.Models;
using NeoBank.Core.Security;
using NeoBank.Core.Storage;

namespace NeoBank.Core.Services;

public sealed class BankService
{
    public const decimal MaxOperationAmount = 100_000_000m;

    private readonly IBankRepository _repository;
    private readonly BankDatabase _database;
    private User? _currentUser;

    public BankService(IBankRepository repository)
    {
        ArgumentNullException.ThrowIfNull(repository);
        _repository = repository;
        _database = repository.Load();
    }

    public User? CurrentUser => _currentUser;

    public bool IsAuthenticated => _currentUser is not null;

    public User Register(string login, string fullName, string password)
    {
        string normalizedLogin = NormalizeLogin(login);
        string normalizedName = NormalizeFullName(fullName);
        ValidatePassword(password);

        if (_database.Users.Any(user => string.Equals(user.Login, normalizedLogin, StringComparison.OrdinalIgnoreCase)))
        {
            throw new BankException("Пользователь с таким логином уже существует.");
        }

        (string hash, string salt) = PasswordHasher.Hash(password);
        var existingNumbers = _database.Users
            .Select(user => user.AccountNumber)
            .ToHashSet(StringComparer.OrdinalIgnoreCase);

        var newUser = new User
        {
            Login = normalizedLogin,
            FullName = normalizedName,
            PasswordHash = hash,
            PasswordSalt = salt,
            AccountNumber = AccountNumberGenerator.Generate(existingNumbers),
            Balance = 0m,
            CreatedAtUtc = DateTime.UtcNow,
        };

        _database.Users.Add(newUser);
        _repository.Save(_database);
        return newUser;
    }

    public User Login(string login, string password)
    {
        if (string.IsNullOrWhiteSpace(login) || string.IsNullOrEmpty(password))
        {
            throw new BankException("Введите логин и пароль.");
        }

        string normalizedLogin = login.Trim();
        User? user = _database.Users.FirstOrDefault(candidate =>
            string.Equals(candidate.Login, normalizedLogin, StringComparison.OrdinalIgnoreCase));

        if (user is null || !PasswordHasher.Verify(password, user.PasswordHash, user.PasswordSalt))
        {
            throw new BankException("Неверный логин или пароль.");
        }

        _currentUser = user;
        return user;
    }

    public void Logout()
    {
        _currentUser = null;
    }

    public void ChangePassword(string currentPassword, string newPassword)
    {
        User user = RequireUser();
        if (!PasswordHasher.Verify(currentPassword, user.PasswordHash, user.PasswordSalt))
        {
            throw new BankException("Текущий пароль указан неверно.");
        }

        ValidatePassword(newPassword);
        if (PasswordHasher.Verify(newPassword, user.PasswordHash, user.PasswordSalt))
        {
            throw new BankException("Новый пароль должен отличаться от текущего.");
        }

        (string hash, string salt) = PasswordHasher.Hash(newPassword);
        user.PasswordHash = hash;
        user.PasswordSalt = salt;
        _repository.Save(_database);
    }

    public decimal GetBalance()
    {
        return RequireUser().Balance;
    }

    public BankTransaction Deposit(decimal amount, string description = "Пополнение счёта")
    {
        User user = RequireUser();
        ValidateAmount(amount);
        string note = NormalizeDescription(description);

        user.Balance += amount;
        BankTransaction transaction = CreateTransaction(user, TransactionType.Deposit, amount, note, string.Empty);
        _database.Transactions.Add(transaction);
        _repository.Save(_database);
        return transaction;
    }

    public BankTransaction Withdraw(decimal amount, string description = "Снятие наличных")
    {
        User user = RequireUser();
        ValidateAmount(amount);
        EnsureSufficientFunds(user, amount);
        string note = NormalizeDescription(description);

        user.Balance -= amount;
        BankTransaction transaction = CreateTransaction(user, TransactionType.Withdrawal, amount, note, string.Empty);
        _database.Transactions.Add(transaction);
        _repository.Save(_database);
        return transaction;
    }

    public void Transfer(string recipientAccountNumber, decimal amount, string description = "Перевод")
    {
        User sender = RequireUser();
        ValidateAmount(amount);
        string normalizedAccount = NormalizeAccountNumber(recipientAccountNumber);
        User recipient = _database.Users.FirstOrDefault(candidate =>
            string.Equals(candidate.AccountNumber, normalizedAccount, StringComparison.OrdinalIgnoreCase))
            ?? throw new BankException("Счёт получателя не найден.");

        if (recipient.Id == sender.Id)
        {
            throw new BankException("Нельзя перевести средства на собственный счёт.");
        }

        EnsureSufficientFunds(sender, amount);
        string note = NormalizeDescription(description);

        sender.Balance -= amount;
        recipient.Balance += amount;

        _database.Transactions.Add(CreateTransaction(
            sender,
            TransactionType.TransferOut,
            amount,
            note,
            recipient.AccountNumber));
        _database.Transactions.Add(CreateTransaction(
            recipient,
            TransactionType.TransferIn,
            amount,
            note,
            sender.AccountNumber));
        _repository.Save(_database);
    }

    public IReadOnlyList<BankTransaction> GetTransactions(int limit = 20)
    {
        User user = RequireUser();
        if (limit <= 0)
        {
            throw new ArgumentOutOfRangeException(nameof(limit), "Лимит должен быть положительным.");
        }

        return _database.Transactions
            .Where(transaction => transaction.UserId == user.Id)
            .OrderByDescending(transaction => transaction.TimestampUtc)
            .Take(limit)
            .ToList();
    }

    public static string FormatTransactionType(TransactionType type)
    {
        return type switch
        {
            TransactionType.Deposit => "Пополнение",
            TransactionType.Withdrawal => "Снятие",
            TransactionType.TransferOut => "Перевод (расход)",
            TransactionType.TransferIn => "Перевод (приход)",
            _ => type.ToString(),
        };
    }

    private User RequireUser()
    {
        return _currentUser ?? throw new BankException("Сначала войдите в систему.");
    }

    private static BankTransaction CreateTransaction(
        User user,
        TransactionType type,
        decimal amount,
        string description,
        string counterpartyAccount)
    {
        return new BankTransaction
        {
            UserId = user.Id,
            Type = type,
            Amount = amount,
            BalanceAfter = user.Balance,
            Description = description,
            CounterpartyAccount = counterpartyAccount,
            TimestampUtc = DateTime.UtcNow,
        };
    }

    private static void EnsureSufficientFunds(User user, decimal amount)
    {
        if (user.Balance < amount)
        {
            throw new BankException(
                $"Недостаточно средств на счёте. Доступно: {user.Balance:N2} KZT, требуется: {amount:N2} KZT.");
        }
    }

    private static void ValidateAmount(decimal amount)
    {
        if (amount <= 0m)
        {
            throw new BankException("Сумма операции должна быть больше нуля.");
        }

        if (amount > MaxOperationAmount)
        {
            throw new BankException($"Сумма операции не может превышать {MaxOperationAmount:N0} KZT.");
        }

        if (decimal.Round(amount, 2) != amount)
        {
            throw new BankException("Сумма операции может содержать не более двух знаков после запятой.");
        }
    }

    private static string NormalizeLogin(string login)
    {
        if (string.IsNullOrWhiteSpace(login))
        {
            throw new BankException("Логин не может быть пустым.");
        }

        string normalized = login.Trim().ToLowerInvariant();
        bool valid = normalized.Length is >= 3 and <= 20
            && normalized.All(character => char.IsAsciiLetterOrDigit(character) || character == '_');
        if (!valid)
        {
            throw new BankException("Логин должен содержать 3–20 символов: латинские буквы, цифры и «_».");
        }

        return normalized;
    }

    private static string NormalizeFullName(string fullName)
    {
        if (string.IsNullOrWhiteSpace(fullName))
        {
            throw new BankException("Укажите имя и фамилию.");
        }

        string normalized = string.Join(
            ' ',
            fullName.Trim().Split(' ', StringSplitOptions.RemoveEmptyEntries));
        if (normalized.Length is < 2 or > 80 || normalized.Any(char.IsControl))
        {
            throw new BankException("Имя и фамилия должны содержать от 2 до 80 символов.");
        }

        return normalized;
    }

    private static void ValidatePassword(string password)
    {
        bool valid = !string.IsNullOrWhiteSpace(password)
            && password.Length is >= 8 and <= 128
            && password.Any(char.IsLetter)
            && password.Any(char.IsDigit);
        if (!valid)
        {
            throw new BankException("Пароль должен быть не короче 8 символов и содержать букву и цифру.");
        }
    }

    private static string NormalizeDescription(string description)
    {
        string normalized = string.IsNullOrWhiteSpace(description) ? "Операция" : description.Trim();
        if (normalized.Length > 80 || normalized.Any(char.IsControl))
        {
            throw new BankException("Описание операции должно быть не длиннее 80 символов.");
        }

        return normalized;
    }

    private static string NormalizeAccountNumber(string accountNumber)
    {
        if (string.IsNullOrWhiteSpace(accountNumber))
        {
            throw new BankException("Укажите номер счёта получателя.");
        }

        string normalized = accountNumber
            .Trim()
            .Replace(" ", string.Empty, StringComparison.Ordinal)
            .ToUpperInvariant();
        bool valid = normalized.Length == 18
            && normalized.StartsWith("KZ", StringComparison.Ordinal)
            && normalized[2..].All(char.IsAsciiDigit);
        if (!valid)
        {
            throw new BankException("Некорректный номер счёта. Формат: KZ и 16 цифр.");
        }

        return normalized;
    }
}
