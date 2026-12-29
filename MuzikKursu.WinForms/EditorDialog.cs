using TextEdit = DevExpress.XtraEditors.TextEdit;
using MuzikKursu.Domain;

namespace MuzikKursu.WinForms;

// Aynı küçük pencereyi tüm ekleme/düzenleme işlemleri için kullanıyoruz.
internal sealed class EditorDialog : Form
{
    private readonly TableLayoutPanel fields = new();
    private readonly Button save;

    public EditorDialog(string title)
    {
        Text = title;
        Font = Theme.NormalFont;
        StartPosition = FormStartPosition.CenterParent;
        FormBorderStyle = FormBorderStyle.FixedDialog;
        MaximizeBox = false;
        MinimizeBox = false;
        ShowInTaskbar = false;
        BackColor = Color.White;
        Width = 530;
        Height = 230;
        Padding = new Padding(18);

        var bottom = new FlowLayoutPanel { Dock = DockStyle.Bottom, Height = 46,
            FlowDirection = FlowDirection.RightToLeft, WrapContents = false };
        save = Theme.Button("Kaydet");
        var cancel = Theme.Button("Vazgeç", Theme.Navy);
        cancel.DialogResult = DialogResult.Cancel;
        bottom.Controls.Add(save);
        bottom.Controls.Add(cancel);
        Controls.Add(bottom);

        fields.Dock = DockStyle.Fill;
        fields.ColumnCount = 2;
        fields.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 153));
        fields.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        fields.AutoScroll = true;
        Controls.Add(fields);
        fields.BringToFront();
        AcceptButton = save;
        CancelButton = cancel;
    }

    // SUNUM NOTU: Metin alanlarını DevExpress TextEdit ile oluşturuyorum. Ad, soyad ve diğer girdiler .Text özelliğinden okunur.
    public TextEdit TextField(string label, string? value = null)
    {
        var input = new TextEdit { Text = value ?? "", Dock = DockStyle.Fill, Font = Theme.NormalFont };
        AddField(label, input);
        return input;
    }

    // SUNUM NOTU: Seçenek listesini standart ComboBox ile kuruyorum; görünen ad ve gerçek veritabanı ID'si ayrıdır.
    public ComboBox ChoiceField(string label, IEnumerable<Choice> options, int? selectedValue = null)
    {
        var input = new ComboBox { DropDownStyle = ComboBoxStyle.DropDownList, Dock = DockStyle.Fill,
            DisplayMember = nameof(Choice.Label), ValueMember = nameof(Choice.Value), DataSource = options.ToList() };
        if (selectedValue.HasValue) input.SelectedValue = selectedValue.Value;
        AddField(label, input);
        return input;
    }

    // SUNUM NOTU: Sayısal girişte minimum/maksimum değer ve ondalık basamaklarını sınırlandırıyorum.
    public NumericUpDown NumberField(string label, decimal value, decimal min, decimal max, int decimals = 0)
    {
        var input = new NumericUpDown { Dock = DockStyle.Fill, Minimum = min, Maximum = max, DecimalPlaces = decimals,
            ThousandsSeparator = true, Value = Math.Min(max, Math.Max(min, value)) };
        AddField(label, input);
        return input;
    }

    public DateTimePicker DateField(string label, DateOnly value)
    {
        var input = new DateTimePicker { Format = DateTimePickerFormat.Short, Value = value.ToDateTime(TimeOnly.MinValue), Dock = DockStyle.Fill };
        AddField(label, input);
        return input;
    }

    private void AddField(string label, Control input)
    {
        int row = fields.RowCount++;
        fields.RowStyles.Add(new RowStyle(SizeType.Absolute, 42));
        fields.Controls.Add(new Label { Text = label, Dock = DockStyle.Fill, TextAlign = ContentAlignment.MiddleLeft,
            ForeColor = Theme.Navy }, 0, row);
        input.Margin = new Padding(0, 5, 2, 5);
        fields.Controls.Add(input, 1, row);
        Height = Math.Min(620, 125 + fields.RowCount * 42);
    }

    // Hata olursa pencere kapanmaz; kullanıcı girdisini düzeltebilir.
    // SUNUM NOTU: Kaydet'e basılınca verilen commit işlevi çalışır; hata çıkarsa pencere açık kalıp düzeltme yapılabilir.
    public bool Edit(IWin32Window? owner, Action commit)
    {
        save.Click += (_, _) =>
        {
            try
            {
                commit();
                DialogResult = DialogResult.OK;
                Close();
            }
            catch (Exception ex) { Theme.ShowError(ex); }
        };
        return ShowDialog(owner) == DialogResult.OK;
    }

    public static int SelectedValue(ComboBox input)
    {
        if (input.SelectedItem is not Choice choice)
            throw new DomainException("Listeden bir seçim yapın.");
        return choice.Value;
    }

    public static DateOnly DateValue(DateTimePicker input) => DateOnly.FromDateTime(input.Value);
}

internal record Choice(int Value, string Label);
