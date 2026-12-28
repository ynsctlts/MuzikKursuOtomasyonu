using MuzikKursu.Application;
using MuzikKursu.Domain;
using System.Globalization;

namespace MuzikKursu.WinForms;

internal static class Theme
{
    public static readonly Color Navy = Color.FromArgb(23, 39, 65);
    public static readonly Color Burgundy = Color.FromArgb(116, 38, 60);
    public static readonly Color Background = Color.FromArgb(245, 247, 250);
    public static readonly Color LightBorder = Color.FromArgb(218, 224, 232);
    public static readonly Font NormalFont = new Font("Segoe UI", 10);
    public static readonly Font BoldFont = new Font("Segoe UI", 10, FontStyle.Bold);

    public static Button Button(string title, Color? color = null)
    {
        var button = new Button { Text = title, BackColor = color ?? Burgundy, ForeColor = Color.White,
            Font = BoldFont, FlatStyle = FlatStyle.Flat, Height = 39, AutoSize = true, Padding = new Padding(9, 0, 9, 0),
            Cursor = Cursors.Hand, Margin = new Padding(0, 0, 8, 6) };
        button.FlatAppearance.BorderSize = 0;
        return button;
    }

    public static DataGridView Grid(params string[] headers)
    {
        var grid = new DataGridView
        {
            Dock = DockStyle.Fill, BackgroundColor = Color.White, BorderStyle = BorderStyle.None,
            AllowUserToAddRows = false, AllowUserToDeleteRows = false, ReadOnly = true,
            RowHeadersVisible = false, MultiSelect = false, SelectionMode = DataGridViewSelectionMode.FullRowSelect,
            AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill, AutoSizeRowsMode = DataGridViewAutoSizeRowsMode.None,
            EnableHeadersVisualStyles = false, ColumnHeadersHeight = 42, RowTemplate = { Height = 34 },
            CellBorderStyle = DataGridViewCellBorderStyle.SingleHorizontal, GridColor = LightBorder
        };
        grid.ColumnHeadersDefaultCellStyle.BackColor = Navy;
        grid.ColumnHeadersDefaultCellStyle.ForeColor = Color.White;
        grid.ColumnHeadersDefaultCellStyle.Font = BoldFont;
        grid.ColumnHeadersDefaultCellStyle.SelectionBackColor = Navy;
        grid.DefaultCellStyle.SelectionBackColor = Color.FromArgb(239, 224, 230);
        grid.DefaultCellStyle.SelectionForeColor = Navy;
        grid.DefaultCellStyle.Font = NormalFont;
        grid.AlternatingRowsDefaultCellStyle.BackColor = Background;
        foreach (string header in headers)
            grid.Columns.Add(new DataGridViewTextBoxColumn { HeaderText = header, Name = header, SortMode = DataGridViewColumnSortMode.NotSortable });
        // ID arka planda işlemleri seçmek için kullanılır.
        if (grid.Columns.Contains("ID")) grid.Columns["ID"]!.Visible = false;
        foreach (string name in new[] { "Öğrenci", "Kurs", "Ad soyad", "E-posta", "Eğitmen" })
            if (grid.Columns.Contains(name)) grid.Columns[name]!.FillWeight = 155;
        return grid;
    }

    public static int SelectedId(DataGridView grid)
    {
        if (grid.SelectedRows.Count == 0) throw new DomainException("Önce listeden bir kayıt seçin.");
        return Convert.ToInt32(grid.SelectedRows[0].Cells[0].Value);
    }

    public static string Money(long cents) => MoneyFormat.ToLira(cents).ToString("N2", CultureInfo.GetCultureInfo("tr-TR")) + " TL";
    public static string Date(DateOnly date) => date.ToString("dd.MM.yyyy");
    public static string Active(bool active) => active ? "Aktif" : "Pasif";
    public static string InstrumentName(Instrument instrument) => instrument switch
    {
        Instrument.Guitar => "Gitar", Instrument.Piano => "Piyano", Instrument.Violin => "Keman",
        Instrument.Drums => "Davul", Instrument.Voice => "Şan", _ => instrument.ToString()
    };
    public static string Status(EnrollmentStatus status) => status switch
    {
        EnrollmentStatus.Active => "Aktif", EnrollmentStatus.Completed => "Tamamlandı",
        EnrollmentStatus.Cancelled => "İptal", _ => status.ToString()
    };
    public static string Method(PaymentMethod method) => method switch
    {
        PaymentMethod.Cash => "Nakit", PaymentMethod.Card => "Kart", PaymentMethod.Transfer => "Havale", _ => method.ToString()
    };

    public static void ShowError(Exception ex) =>
        MessageBox.Show(ex is DomainException ? ex.Message : "İşlem yapılamadı: " + ex.Message,
            "Müzik Kursu", MessageBoxButtons.OK, MessageBoxIcon.Warning);

    public static bool Confirm(string question) => MessageBox.Show(question, "Onay",
        MessageBoxButtons.YesNo, MessageBoxIcon.Question) == DialogResult.Yes;
}
