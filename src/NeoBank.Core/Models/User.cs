namespace NeoBank.Core.Models;

public sealed class User
{
    public Guid Id { get; set; } = Guid.NewGuid();

    public string Login { get; set; } = string.Empty;

    public string FullName { get; set; } = string.Empty;

    public string PasswordHash { get; set; } = string.Empty;

    public string PasswordSalt { get; set; } = string.Empty;

    public string AccountNumber { get; set; } = string.Empty;

    public decimal Balance { get; set; }

    public DateTime CreatedAtUtc { get; set; } = DateTime.UtcNow;
}
