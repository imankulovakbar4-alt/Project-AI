using NeoBank.Core.Models;
using NeoBank.Core.Services;

namespace NeoBank.WinForms;

internal sealed class HistoryForm : Form
{
    public HistoryForm(BankService service)
    {
        ArgumentNullException.ThrowIfNull(service);

        Text = "История операций";
        ClientSize = new Size(760, 400);
        StartPosition = FormStartPosition.CenterParent;
        MinimizeBox = false;

        IReadOnlyList<BankTransaction> transactions = service.GetTransactions(20);
        if (transactions.Count == 0)
        {
            Label emptyLabel = new()
            {
                Text = "Операций пока нет.",
                Dock = DockStyle.Fill,
                TextAlign = ContentAlignment.MiddleCenter,
            };
            Controls.Add(emptyLabel);
            return;
        }

        ListView list = new()
        {
            Dock = DockStyle.Fill,
            View = View.Details,
            FullRowSelect = true,
            GridLines = true,
        };
        list.Columns.Add("Дата и время", 140);
        list.Columns.Add("Тип", 140);
        list.Columns.Add("Сумма", 110);
        list.Columns.Add("Баланс", 110);
        list.Columns.Add("Описание", 240);

        foreach (BankTransaction transaction in transactions)
        {
            string counterparty = string.IsNullOrEmpty(transaction.CounterpartyAccount)
                ? string.Empty
                : $" [{UiFormat.AccountNumber(transaction.CounterpartyAccount)}]";
            list.Items.Add(new ListViewItem(
            [
                UiFormat.Date(transaction.TimestampUtc),
                BankService.FormatTransactionType(transaction.Type),
                UiFormat.Money(transaction.Amount),
                UiFormat.Money(transaction.BalanceAfter),
                transaction.Description + counterparty,
            ]));
        }

        Controls.Add(list);
    }
}
