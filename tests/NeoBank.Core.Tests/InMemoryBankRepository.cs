using NeoBank.Core.Models;
using NeoBank.Core.Storage;

namespace NeoBank.Core.Tests;

internal sealed class InMemoryBankRepository : IBankRepository
{
    public BankDatabase Database { get; private set; } = new();

    public int SaveCount { get; private set; }

    public BankDatabase Load()
    {
        return Database;
    }

    public void Save(BankDatabase database)
    {
        Database = database;
        SaveCount++;
    }
}
