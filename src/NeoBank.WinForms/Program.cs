using NeoBank.Core.Exceptions;
using NeoBank.Core.Services;
using NeoBank.Core.Storage;

namespace NeoBank.WinForms;

internal static class Program
{
    [STAThread]
    private static void Main()
    {
        ApplicationConfiguration.Initialize();

        string dataPath = ResolveDataPath();
        try
        {
            BankService service = new(new JsonBankRepository(dataPath));
            Application.Run(new MainForm(service, dataPath));
        }
        catch (BankDataException exception)
        {
            MessageBox.Show(exception.Message, "NeoBank", MessageBoxButtons.OK, MessageBoxIcon.Error);
        }
        catch (IOException exception)
        {
            MessageBox.Show($"Ошибка работы с файлом данных: {exception.Message}", "NeoBank", MessageBoxButtons.OK, MessageBoxIcon.Error);
        }
        catch (UnauthorizedAccessException exception)
        {
            MessageBox.Show($"Нет доступа к файлу данных: {exception.Message}", "NeoBank", MessageBoxButtons.OK, MessageBoxIcon.Error);
        }
    }

    private static string ResolveDataPath()
    {
        string? environmentPath = Environment.GetEnvironmentVariable("NEOBANK_DATA_FILE");
        return !string.IsNullOrWhiteSpace(environmentPath)
            ? environmentPath
            : Path.Combine("data", "bank.json");
    }
}
