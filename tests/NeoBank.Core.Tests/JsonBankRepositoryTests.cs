using NeoBank.Core.Exceptions;
using NeoBank.Core.Models;
using NeoBank.Core.Services;
using NeoBank.Core.Storage;

namespace NeoBank.Core.Tests;

public sealed class JsonBankRepositoryTests : IDisposable
{
    private readonly string _directory;
    private readonly string _filePath;

    public JsonBankRepositoryTests()
    {
        _directory = Path.Combine(Path.GetTempPath(), "neobank-tests", Guid.NewGuid().ToString("N"));
        _filePath = Path.Combine(_directory, "bank.json");
    }

    [Fact]
    public void SaveAndLoad_PersistsUsersAndTransactions()
    {
        var repository = new JsonBankRepository(_filePath);
        var service = new BankService(repository);
        User user = service.Register("alice", "Алиса Иванова", "Password1");
        service.Login("alice", "Password1");
        service.Deposit(2500m, "Зарплата");

        var reloadedService = new BankService(new JsonBankRepository(_filePath));
        Assert.Throws<BankException>(() => reloadedService.GetBalance());

        User loggedIn = reloadedService.Login("alice", "Password1");
        Assert.Equal(user.AccountNumber, loggedIn.AccountNumber);
        Assert.Equal(2500m, reloadedService.GetBalance());
        BankTransaction transaction = Assert.Single(reloadedService.GetTransactions());
        Assert.Equal("Зарплата", transaction.Description);
        Assert.True(File.Exists(_filePath));
    }

    [Fact]
    public void Load_WhenFileMissing_ReturnsEmptyDatabase()
    {
        var repository = new JsonBankRepository(_filePath);

        BankDatabase database = repository.Load();

        Assert.Empty(database.Users);
        Assert.Empty(database.Transactions);
    }

    [Fact]
    public void Load_WhenFileCorrupted_ThrowsBankDataException()
    {
        Directory.CreateDirectory(_directory);
        File.WriteAllText(_filePath, "{ not valid json");
        var repository = new JsonBankRepository(_filePath);

        Assert.Throws<BankDataException>(() => repository.Load());
    }

    public void Dispose()
    {
        if (Directory.Exists(_directory))
        {
            Directory.Delete(_directory, recursive: true);
        }
    }
}
