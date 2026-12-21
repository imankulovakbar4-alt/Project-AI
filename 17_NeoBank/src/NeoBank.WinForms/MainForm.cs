using System.Globalization;

using NeoBank.Core.Exceptions;
using NeoBank.Core.Models;
using NeoBank.Core.Services;

namespace NeoBank.WinForms;

public sealed class MainForm : Form
{
    private const string AmountHint = "Введите сумму числом, например 1500 или 1500.50.";

    private readonly BankService _service;
    private readonly string _dataPath;

    private readonly GroupBox _authBox;
    private readonly TextBox _loginBox;
    private readonly TextBox _nameBox;
    private readonly TextBox _passwordBox;
    private readonly GroupBox _accountBox;
    private readonly Label _clientLabel;
    private readonly Label _accountLabel;
    private readonly Label _balanceLabel;
    private readonly Label _statusLabel;

    public MainForm(BankService service, string dataPath)
    {
        ArgumentNullException.ThrowIfNull(service);
        _service = service;
        _dataPath = dataPath;

        Text = "NeoBank";
        ClientSize = new Size(480, 452);
        FormBorderStyle = FormBorderStyle.FixedSingle;
        MaximizeBox = false;
        StartPosition = FormStartPosition.CenterScreen;

        _authBox = new GroupBox
        {
            Text = "Вход и регистрация",
            Location = new Point(16, 16),
            Size = new Size(448, 168),
        };
        _loginBox = CreateInput(_authBox, "Логин", 30);
        _nameBox = CreateInput(_authBox, "Имя и фамилия", 64);
        _passwordBox = CreateInput(_authBox, "Пароль", 98, password: true);
        CreateButton(_authBox, "Войти", 16, 134, 110, OnLoginClicked);
        CreateButton(_authBox, "Зарегистрироваться", 134, 134, 170, OnRegisterClicked);
        CreateButton(_authBox, "Выход", 312, 134, 100, OnExitClicked);

        _accountBox = new GroupBox
        {
            Text = "Личный кабинет",
            Location = new Point(16, 192),
            Size = new Size(448, 200),
            Visible = false,
        };
        _clientLabel = CreateInfoLabel(_accountBox, 26);
        _accountLabel = CreateInfoLabel(_accountBox, 50);
        _balanceLabel = CreateInfoLabel(_accountBox, 74);
        CreateButton(_accountBox, "Пополнить", 16, 110, 130, OnDepositClicked);
        CreateButton(_accountBox, "Снять наличные", 159, 110, 130, OnWithdrawClicked);
        CreateButton(_accountBox, "Перевести", 302, 110, 130, OnTransferClicked);
        CreateButton(_accountBox, "История", 16, 150, 130, OnHistoryClicked);
        CreateButton(_accountBox, "Сменить пароль", 159, 150, 130, OnChangePasswordClicked);
        CreateButton(_accountBox, "Выйти", 302, 150, 130, OnLogoutClicked);

        _statusLabel = new Label
        {
            Location = new Point(16, 400),
            Size = new Size(448, 44),
        };

        Controls.Add(_authBox);
        Controls.Add(_accountBox);
        Controls.Add(_statusLabel);

        _statusLabel.Text = $"Файл данных: {_dataPath}";
        UpdateView();
    }

    private static TextBox CreateInput(GroupBox parent, string label, int y, bool password = false)
    {
        Label caption = new()
        {
            Text = label,
            Location = new Point(16, y + 4),
            AutoSize = true,
        };
        TextBox input = new()
        {
            Location = new Point(160, y),
            Width = 270,
            UseSystemPasswordChar = password,
        };
        parent.Controls.Add(caption);
        parent.Controls.Add(input);
        return input;
    }

    private static Button CreateButton(GroupBox parent, string text, int x, int y, int width, EventHandler onClick)
    {
        Button button = new()
        {
            Text = text,
            Location = new Point(x, y),
            Size = new Size(width, 34),
        };
        button.Click += onClick;
        parent.Controls.Add(button);
        return button;
    }

    private static Label CreateInfoLabel(GroupBox parent, int y)
    {
        Label label = new()
        {
            Location = new Point(16, y),
            AutoSize = true,
        };
        parent.Controls.Add(label);
        return label;
    }

    private static bool TryParseAmount(string text, out decimal amount)
    {
        string normalized = text.Trim().Replace(',', '.');
        return decimal.TryParse(normalized, NumberStyles.Number, CultureInfo.InvariantCulture, out amount);
    }

    private void UpdateView()
    {
        bool authenticated = _service.IsAuthenticated;
        _authBox.Visible = !authenticated;
        _accountBox.Visible = authenticated;

        if (authenticated)
        {
            User user = _service.CurrentUser!;
            _clientLabel.Text = $"Клиент: {user.FullName} ({user.Login})";
            _accountLabel.Text = $"Счёт:   {UiFormat.AccountNumber(user.AccountNumber)}";
            _balanceLabel.Text = $"Баланс: {UiFormat.Money(user.Balance)}";
            Text = $"NeoBank - {user.FullName}";
        }
        else
        {
            Text = "NeoBank";
        }
    }

    private void ClearInputs()
    {
        _loginBox.Clear();
        _nameBox.Clear();
        _passwordBox.Clear();
    }

    private void ShowStatus(string message, bool error)
    {
        _statusLabel.Text = message;
        _statusLabel.ForeColor = error ? Color.Firebrick : Color.ForestGreen;
    }

    private void OnLoginClicked(object? sender, EventArgs e)
    {
        try
        {
            User user = _service.Login(_loginBox.Text, _passwordBox.Text);
            ClearInputs();
            UpdateView();
            ShowStatus($"Добро пожаловать, {user.FullName}!", error: false);
        }
        catch (BankException exception)
        {
            ShowStatus(exception.Message, error: true);
        }
    }

    private void OnRegisterClicked(object? sender, EventArgs e)
    {
        try
        {
            User registered = _service.Register(_loginBox.Text, _nameBox.Text, _passwordBox.Text);
            _service.Login(registered.Login, _passwordBox.Text);
            ClearInputs();
            UpdateView();
            ShowStatus(
                $"Аккаунт создан! Ваш счёт: {UiFormat.AccountNumber(registered.AccountNumber)}. Сохраните его - он нужен для переводов.",
                error: false);
        }
        catch (BankException exception)
        {
            ShowStatus(exception.Message, error: true);
        }
    }

    private void OnExitClicked(object? sender, EventArgs e)
    {
        Close();
    }

    private void OnDepositClicked(object? sender, EventArgs e)
    {
        decimal? amount = AskAmount("Пополнение счёта", "Сумма пополнения");
        if (amount is null)
        {
            return;
        }

        try
        {
            BankTransaction transaction = _service.Deposit(amount.Value);
            UpdateView();
            ShowStatus(
                $"Счёт пополнен на {UiFormat.Money(transaction.Amount)}. Новый баланс: {UiFormat.Money(transaction.BalanceAfter)}.",
                error: false);
        }
        catch (BankException exception)
        {
            ShowStatus(exception.Message, error: true);
        }
    }

    private void OnWithdrawClicked(object? sender, EventArgs e)
    {
        decimal? amount = AskAmount("Снятие наличных", "Сумма снятия");
        if (amount is null)
        {
            return;
        }

        try
        {
            BankTransaction transaction = _service.Withdraw(amount.Value);
            UpdateView();
            ShowStatus(
                $"Снято {UiFormat.Money(transaction.Amount)}. Новый баланс: {UiFormat.Money(transaction.BalanceAfter)}.",
                error: false);
        }
        catch (BankException exception)
        {
            ShowStatus(exception.Message, error: true);
        }
    }

    private void OnTransferClicked(object? sender, EventArgs e)
    {
        string[]? values = PromptDialog.Ask(
            this,
            "Перевод средств",
            ("Номер счёта получателя (KZ и 16 цифр)", false),
            ("Сумма перевода", false),
            ("Комментарий к переводу (необязательно)", false));
        if (values is null)
        {
            return;
        }

        if (!TryParseAmount(values[1], out decimal amount))
        {
            ShowStatus(AmountHint, error: true);
            return;
        }

        try
        {
            string description = string.IsNullOrWhiteSpace(values[2]) ? "Перевод" : values[2].Trim();
            _service.Transfer(values[0], amount, description);
            UpdateView();
            ShowStatus(
                $"Перевод на {UiFormat.Money(amount)} выполнен. Новый баланс: {UiFormat.Money(_service.GetBalance())}.",
                error: false);
        }
        catch (BankException exception)
        {
            ShowStatus(exception.Message, error: true);
        }
    }

    private void OnHistoryClicked(object? sender, EventArgs e)
    {
        using HistoryForm form = new(_service);
        form.ShowDialog(this);
    }

    private void OnChangePasswordClicked(object? sender, EventArgs e)
    {
        string[]? values = PromptDialog.Ask(
            this,
            "Смена пароля",
            ("Текущий пароль", true),
            ("Новый пароль", true),
            ("Повторите новый пароль", true));
        if (values is null)
        {
            return;
        }

        if (!string.Equals(values[1], values[2], StringComparison.Ordinal))
        {
            ShowStatus("Пароли не совпадают.", error: true);
            return;
        }

        try
        {
            _service.ChangePassword(values[0], values[1]);
            ShowStatus("Пароль успешно изменён.", error: false);
        }
        catch (BankException exception)
        {
            ShowStatus(exception.Message, error: true);
        }
    }

    private void OnLogoutClicked(object? sender, EventArgs e)
    {
        _service.Logout();
        UpdateView();
        ShowStatus("Вы вышли из аккаунта.", error: false);
    }

    private decimal? AskAmount(string title, string label)
    {
        string[]? values = PromptDialog.Ask(this, title, (label, false));
        if (values is null)
        {
            return null;
        }

        if (!TryParseAmount(values[0], out decimal amount))
        {
            ShowStatus(AmountHint, error: true);
            return null;
        }

        return amount;
    }
}
