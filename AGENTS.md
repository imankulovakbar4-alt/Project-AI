# AGENTS.md — правила для ИИ-ассистента

## О проекте

NeoBank — простое учебное банковское консольное приложение на C# (.NET 10).
Пользователь регистрируется, получает номер счёта, пополняет/снимает деньги,
переводит средства другим клиентам и смотрит историю операций.
Данные хранятся локально в JSON-файле `data/bank.json`.

## Технологии

- Язык: C# (последняя версия, `<LangVersion>latest</LangVersion>`), цель `net10.0`.
- Хранение: `System.Text.Json`, `Storage/JsonBankRepository.cs` (атомарная запись через `.tmp`).
- Безопасность: PBKDF2 (SHA-256, 150 000 итераций, случайная соль) в `Security/PasswordHasher.cs`.
- Тесты: xUnit.
- Контроль качества: `.editorconfig` + `dotnet format` (стиль и анализаторы .NET), сборка с `TreatWarningsAsErrors`.

## Структура

```text
NeoBank.slnx
Directory.Build.props          общие настройки сборки (nullable, warnings as errors, анализаторы)
.editorconfig                  правила стиля кода C#
src/
  NeoBank.Core/                бизнес-логика без зависимости от консоли
    Models/                    User, BankTransaction, BankDatabase, TransactionType
    Exceptions/                BankException, BankDataException
    Security/PasswordHasher.cs
    Services/AccountNumberGenerator.cs
    Services/BankService.cs    регистрация, вход, операции, переводы, история
    Storage/                   IBankRepository, JsonBankRepository
  NeoBank.Cli/                 консольный интерфейс (меню, ввод/вывод)
tests/
  NeoBank.Core.Tests/          28 xUnit-тестов логики и хранения
docs/
  screenshots/                 скриншоты для README (PNG)
.opencode/skills/neobank-demo/ навык ИИ-ассистента: как демонстрировать и проверять проект
```

## Команды

```powershell
# Сборка
dotnet build NeoBank.slnx

# Тесты
dotnet test NeoBank.slnx

# Линтер / проверка стиля
dotnet format NeoBank.slnx --verify-no-changes

# Автоисправление стиля
dotnet format NeoBank.slnx

# Запуск приложения
dotnet run --project src/NeoBank.Cli

# Запуск с отдельным файлом данных
dotnet run --project src/NeoBank.Cli -- --data data/test.json
```

## Правила кода

- Файлы в UTF-8, перевод строки LF, отступ 4 пробела, завершающий перевод строки.
- Namespace file-scoped: `namespace NeoBank.Core.Services;`.
- Имена: `PascalCase` для типов/методов/свойств, `_camelCase` для private-полей, `camelCase` для локальных переменных и параметров, константы — `PascalCase`.
- Предпочитать явные типы (`decimal amount = 0m;`), не `var`.
- Всегда использовать фигурные скобки у `if`/`for`/`while`; ранние возвраты и `switch`/`switch`-выражения.
- Явные модификаторы доступа у всех членов класса.
- Публичные методы валидируют вход и бросают `BankException` с понятным русским текстом; ошибки ввода в CLI перехватываются и выводятся пользователю.
- Деньги — только `decimal`, суммы положительные, не более 2 знаков после запятой.
- Бизнес-логика не должна зависеть от `Console`; ввод-вывод — только в `NeoBank.Cli`.
- Не оставлять заглушек, нерабочих пунктов меню и комментариев `TODO`/`FIXME`.
- Не коммитить пароли, реальные ключи, API-токены и файлы данных `data/`.
- Перед завершением задачи обязательно: `dotnet format NeoBank.slnx` → `dotnet build NeoBank.slnx` → `dotnet test NeoBank.slnx`.

## Инварианты предметной области

- Один клиент — один счёт, валюта KZT, номер счёта: `KZ` + 16 цифр (уникальный).
- Пароль: 8–128 символов, содержит букву и цифру; хранится только PBKDF2-хеш и соль.
- Баланс не может уходить в минус; перевод самому себе запрещён; перевод возможен только на существующий счёт.
- Перевод создаёт две транзакции: `TransferOut` у отправителя и `TransferIn` у получателя.
- Каждая успешная операция сохраняет состояние на диск; при ошибке валидации состояние не меняется.
