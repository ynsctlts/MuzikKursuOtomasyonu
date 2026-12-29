namespace MuzikKursu.WinForms;

// Liste ekranlarında aynı düzen: açıklama, işlem butonları, tablo.
internal class PageBase : UserControl
{
    protected readonly FlowLayoutPanel Toolbar = new();
    protected readonly Panel Body = new();

    // SUNUM NOTU: Her liste ekranına ortak açıklama, araç çubuğu ve içerik paneli veriyorum; tekrar eden kodu azaltıyor.
    protected PageBase(string description)
    {
        BackColor = Theme.Background;
        Font = Theme.NormalFont;
        var layout = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 1, RowCount = 3, Margin = Padding.Empty };
        layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 37));
        layout.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        layout.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        layout.Controls.Add(new Label { Text = description, Dock = DockStyle.Fill, ForeColor = Color.DimGray }, 0, 0);
        Toolbar.Dock = DockStyle.Fill;
        Toolbar.AutoSize = true;
        Toolbar.WrapContents = true;
        Toolbar.Margin = new Padding(0, 0, 0, 10);
        layout.Controls.Add(Toolbar, 0, 1);
        Body.Dock = DockStyle.Fill;
        Body.BackColor = Color.White;
        Body.Margin = Padding.Empty;
        layout.Controls.Add(Body, 0, 2);
        Controls.Add(layout);
    }

    protected void AddButton(string title, Action click, bool primary = false)
    {
        var button = Theme.Button(title, primary ? Theme.Burgundy : Theme.Navy);
        button.Click += (_, _) => Run(click);
        Toolbar.Controls.Add(button);
    }

    // SUNUM NOTU: İşlem sırasında hata çıkarsa tek noktadan Türkçe uyarı gösteriyorum.
    protected void Run(Action action)
    {
        try { action(); }
        catch (Exception ex) { Theme.ShowError(ex); }
    }
}
