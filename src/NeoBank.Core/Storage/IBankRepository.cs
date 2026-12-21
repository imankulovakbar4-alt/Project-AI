using NeoBank.Core.Models;

namespace NeoBank.Core.Storage;

public interface IBankRepository
{
    BankDatabase Load();

    void Save(BankDatabase database);
}
