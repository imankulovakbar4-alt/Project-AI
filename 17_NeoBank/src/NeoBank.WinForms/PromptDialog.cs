namespace NeoBank.WinForms;

internal sealed class PromptDialog : Form
{
    private readonly TextBox[] _inputs;

    private PromptDialog(string title, (string Label, bool Password)[] fields)
    {
        Text = title;
        FormBorderStyle = FormBorderStyle.FixedDialog;
        MinimizeBox = false;
        MaximizeBox = false;
        ShowInTaskbar = false;
        StartPosition = FormStartPosition.CenterParent;

        int y = 16;
        _inputs = new TextBox[fields.Length];
        for (int i = 0; i < fields.Length; i++)
        {
            Label caption = new()
            {
                Text = fields[i].Label,
                Location = new Point(16, y),
                AutoSize = true,
            };
            TextBox input = new()
            {
                Location = new Point(16, y + 22),
                Width = 388,
                UseSystemPasswordChar = fields[i].Password,
            };
            Controls.Add(caption);
            Controls.Add(input);
            _inputs[i] = input;
            y += 56;
        }

        Button accept = new()
        {
            Text = "OK",
            DialogResult = DialogResult.OK,
            Location = new Point(224, y + 4),
            Size = new Size(90, 32),
        };
        Button cancel = new()
        {
            Text = "Отмена",
            DialogResult = DialogResult.Cancel,
            Location = new Point(314, y + 4),
            Size = new Size(90, 32),
        };
        Controls.Add(accept);
        Controls.Add(cancel);
        AcceptButton = accept;
        CancelButton = cancel;
        ClientSize = new Size(420, y + 52);
    }

    public static string[]? Ask(IWin32Window owner, string title, params (string Label, bool Password)[] fields)
    {
        ArgumentNullException.ThrowIfNull(fields);
        using PromptDialog dialog = new(title, fields);
        return dialog.ShowDialog(owner) == DialogResult.OK
            ? dialog._inputs.Select(input => input.Text).ToArray()
            : null;
    }
}
