namespace NeoBank.Core.Models;

public sealed class BankDatabase
{
    public int SchemaVersion { get; set; } = 1;

    public List<User> Users { get; set; } = [];

    public List<BankTransaction> Transactions { get; set; } = [];
}
