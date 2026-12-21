using NeoBank.Core.Exceptions;
using NeoBank.Core.Models;
using NeoBank.Core.Security;
using NeoBank.Core.Services;

namespace NeoBank.Core.Tests;

public sealed class BankServiceTests
{
    private static BankService CreateService(out InMemoryBankRepository repository)
    {
        repository = new InMemoryBankRepository();
        return new BankService(repository);
    }

    [Fact]
    public void Register_CreatesUserWithAccountAndHashedPassword()
    {
        BankService service = CreateService(out _);

        User user = service.Register("Alice_01", "  Алиса   Иванова ", "Password1");

        Assert.Equal("alice_01", user.Login);
        Assert.Equal("Алиса Иванова", user.FullName);
        Assert.Equal(0m, user.Balance);
        Assert.StartsWith("KZ", user.AccountNumber, StringComparison.Ordinal);
        Assert.Equal(18, user.AccountNumber.Length);
        Assert.True(user.AccountNumber[2..].All(char.IsAsciiDigit));
        Assert.NotEqual("Password1", user.PasswordHash);
        Assert.False(string.IsNullOrWhiteSpace(user.PasswordSalt));
        Assert.True(PasswordHasher.Verify("Password1", user.PasswordHash, user.PasswordSalt));
    }

    [Fact]
    public void Register_RejectsDuplicateLoginIgnoringCase()
    {
        BankService service = CreateService(out _);
        service.Register("alice", "Алиса Иванова", "Password1");

        BankException exception = Assert.Throws<BankException>(() =>
            service.Register("ALICE", "Другой Клиент", "Password2"));

        Assert.Contains("уже существует", exception.Message, StringComparison.OrdinalIgnoreCase);
    }

    [Theory]
    [InlineData("")]
    [InlineData("ab")]
    [InlineData("bad login")]
    [InlineData("логин")]
    public void Register_RejectsInvalidLogin(string login)
    {
        BankService service = CreateService(out _);

        Assert.Throws<BankException>(() => service.Register(login, "Алиса Иванова", "Password1"));
    }

    [Theory]
    [InlineData("")]
    [InlineData("short1")]
    [InlineData("onlyletters")]
    [InlineData("12345678")]
    public void Register_RejectsWeakPassword(string password)
    {
        BankService service = CreateService(out _);

        Assert.Throws<BankException>(() => service.Register("alice", "Алиса Иванова", password));
    }

    [Fact]
    public void Login_WithCorrectPassword_AuthenticatesUser()
    {
        BankService service = CreateService(out _);
        service.Register("alice", "Алиса Иванова", "Password1");

        User user = service.Login("ALICE", "Password1");

        Assert.Equal("alice", user.Login);
        Assert.True(service.IsAuthenticated);
        Assert.Same(user, service.CurrentUser);
    }

    [Fact]
    public void Login_WithWrongPassword_ThrowsAndStaysGuest()
    {
        BankService service = CreateService(out _);
        service.Register("alice", "Алиса Иванова", "Password1");

        Assert.Throws<BankException>(() => service.Login("alice", "WrongPass1"));
        Assert.False(service.IsAuthenticated);
        Assert.Null(service.CurrentUser);
    }

    [Fact]
    public void Operations_WithoutLogin_Throw()
    {
        BankService service = CreateService(out _);

        Assert.Throws<BankException>(() => service.GetBalance());
        Assert.Throws<BankException>(() => service.Deposit(100m));
        Assert.Throws<BankException>(() => service.Withdraw(100m));
        Assert.Throws<BankException>(() => service.Transfer("KZ0000000000000000", 100m));
        Assert.Throws<BankException>(() => service.GetTransactions());
        Assert.Throws<BankException>(() => service.ChangePassword("Password1", "Password2"));
    }

    [Fact]
    public void Deposit_IncreasesBalanceAndStoresTransaction()
    {
        BankService service = CreateService(out InMemoryBankRepository repository);
        service.Register("alice", "Алиса Иванова", "Password1");
        service.Login("alice", "Password1");

        BankTransaction transaction = service.Deposit(1500.50m);

        Assert.Equal(1500.50m, service.GetBalance());
        Assert.Equal(TransactionType.Deposit, transaction.Type);
        Assert.Equal(1500.50m, transaction.Amount);
        Assert.Equal(1500.50m, transaction.BalanceAfter);
        Assert.Equal(2, repository.SaveCount);
        Assert.Single(service.GetTransactions());
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-10)]
    [InlineData(10.123)]
    [InlineData(100000001)]
    public void Deposit_RejectsInvalidAmount(decimal amount)
    {
        BankService service = CreateService(out _);
        service.Register("alice", "Алиса Иванова", "Password1");
        service.Login("alice", "Password1");

        Assert.Throws<BankException>(() => service.Deposit(amount));
        Assert.Equal(0m, service.GetBalance());
    }

    [Fact]
    public void Withdraw_DecreasesBalanceAndRejectsInsufficientFunds()
    {
        BankService service = CreateService(out _);
        service.Register("alice", "Алиса Иванова", "Password1");
        service.Login("alice", "Password1");
        service.Deposit(1000m);

        BankTransaction transaction = service.Withdraw(250m);
        Assert.Equal(750m, service.GetBalance());
        Assert.Equal(TransactionType.Withdrawal, transaction.Type);

        Assert.Throws<BankException>(() => service.Withdraw(750.01m));
        Assert.Equal(750m, service.GetBalance());
    }

    [Fact]
    public void Transfer_MovesMoneyAndRecordsBothSides()
    {
        BankService service = CreateService(out _);
        User alice = service.Register("alice", "Алиса Иванова", "Password1");
        User bob = service.Register("bob", "Боб Петров", "Password2");
        service.Login("alice", "Password1");
        service.Deposit(1000m);

        service.Transfer(bob.AccountNumber, 400m, "За обед");

        Assert.Equal(600m, alice.Balance);
        Assert.Equal(400m, bob.Balance);

        IReadOnlyList<BankTransaction> aliceHistory = service.GetTransactions();
        Assert.Equal(2, aliceHistory.Count);
        BankTransaction outgoing = Assert.Single(
            aliceHistory,
            transaction => transaction.Type == TransactionType.TransferOut);
        Assert.Equal(TransactionType.TransferOut, outgoing.Type);
        Assert.Equal(bob.AccountNumber, outgoing.CounterpartyAccount);
        Assert.Equal("За обед", outgoing.Description);

        service.Login("bob", "Password2");
        BankTransaction incoming = Assert.Single(service.GetTransactions());
        Assert.Equal(TransactionType.TransferIn, incoming.Type);
        Assert.Equal(alice.AccountNumber, incoming.CounterpartyAccount);
        Assert.Equal(400m, incoming.BalanceAfter);
    }

    [Fact]
    public void Transfer_RejectsOwnAccountUnknownAccountAndInsufficientFunds()
    {
        BankService service = CreateService(out _);
        User alice = service.Register("alice", "Алиса Иванова", "Password1");
        User bob = service.Register("bob", "Боб Петров", "Password2");
        service.Login("alice", "Password1");
        service.Deposit(500m);

        Assert.Throws<BankException>(() => service.Transfer(alice.AccountNumber, 100m));
        Assert.Throws<BankException>(() => service.Transfer("KZ0000000000000000", 100m));
        Assert.Throws<BankException>(() => service.Transfer(bob.AccountNumber, 500.01m));
        Assert.Throws<BankException>(() => service.Transfer("bad-account", 100m));
        Assert.Equal(500m, alice.Balance);
        Assert.Equal(0m, bob.Balance);
    }

    [Fact]
    public void ChangePassword_RequiresCorrectCurrentPasswordAndNewLoginWorks()
    {
        BankService service = CreateService(out _);
        service.Register("alice", "Алиса Иванова", "Password1");
        service.Login("alice", "Password1");

        Assert.Throws<BankException>(() => service.ChangePassword("WrongPass1", "NewPassword2"));
        Assert.Throws<BankException>(() => service.ChangePassword("Password1", "Password1"));
        Assert.Throws<BankException>(() => service.ChangePassword("Password1", "weak"));

        service.ChangePassword("Password1", "NewPassword2");
        service.Logout();

        Assert.Throws<BankException>(() => service.Login("alice", "Password1"));
        User user = service.Login("alice", "NewPassword2");
        Assert.Equal("alice", user.Login);
    }

    [Fact]
    public void GetTransactions_ReturnsNewestFirstWithLimit()
    {
        BankService service = CreateService(out _);
        service.Register("alice", "Алиса Иванова", "Password1");
        service.Login("alice", "Password1");
        service.Deposit(100m, "Первое пополнение");
        service.Deposit(200m, "Второе пополнение");
        service.Withdraw(50m, "Снятие");

        IReadOnlyList<BankTransaction> all = service.GetTransactions();
        Assert.Equal(3, all.Count);
        Assert.Contains(all, transaction => transaction.Description == "Снятие");

        IReadOnlyList<BankTransaction> limited = service.GetTransactions(2);
        Assert.Equal(2, limited.Count);
        Assert.Throws<ArgumentOutOfRangeException>(() => service.GetTransactions(0));
    }

    [Fact]
    public void Logout_ClearsCurrentUser()
    {
        BankService service = CreateService(out _);
        service.Register("alice", "Алиса Иванова", "Password1");
        service.Login("alice", "Password1");

        service.Logout();

        Assert.False(service.IsAuthenticated);
        Assert.Null(service.CurrentUser);
        Assert.Throws<BankException>(() => service.GetBalance());
    }
}
