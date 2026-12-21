using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;

using NeoBank.Core.Exceptions;
using NeoBank.Core.Models;

namespace NeoBank.Core.Storage;

public sealed class JsonBankRepository : IBankRepository
{
    private static readonly JsonSerializerOptions _serializerOptions = new()
    {
        WriteIndented = true,
        PropertyNameCaseInsensitive = true,
        Converters = { new JsonStringEnumConverter() },
    };

    private readonly string _filePath;
    private readonly object _sync = new();

    public JsonBankRepository(string filePath)
    {
        if (string.IsNullOrWhiteSpace(filePath))
        {
            throw new ArgumentException("Путь к файлу данных не может быть пустым.", nameof(filePath));
        }

        _filePath = Path.GetFullPath(filePath);
    }

    public string FilePath => _filePath;

    public BankDatabase Load()
    {
        lock (_sync)
        {
            if (!File.Exists(_filePath))
            {
                return new BankDatabase();
            }

            try
            {
                string json = File.ReadAllText(_filePath, Encoding.UTF8);
                if (string.IsNullOrWhiteSpace(json))
                {
                    return new BankDatabase();
                }

                BankDatabase database = JsonSerializer.Deserialize<BankDatabase>(json, _serializerOptions)
                    ?? throw new BankDataException("Файл данных банка повреждён.");
                database.Users ??= [];
                database.Transactions ??= [];
                return database;
            }
            catch (JsonException exception)
            {
                throw new BankDataException("Файл данных банка повреждён и не может быть прочитан.", exception);
            }
        }
    }

    public void Save(BankDatabase database)
    {
        ArgumentNullException.ThrowIfNull(database);

        lock (_sync)
        {
            string? directory = Path.GetDirectoryName(_filePath);
            if (!string.IsNullOrEmpty(directory))
            {
                Directory.CreateDirectory(directory);
            }

            string json = JsonSerializer.Serialize(database, _serializerOptions);
            string temporaryPath = _filePath + ".tmp";
            File.WriteAllText(temporaryPath, json, new UTF8Encoding(encoderShouldEmitUTF8Identifier: false));
            File.Move(temporaryPath, _filePath, overwrite: true);
        }
    }
}
