using MuzikKursu.Application;
using MuzikKursu.Domain;
using System.Globalization;

namespace MuzikKursu.WinForms;

internal static class Theme
{
    // SUNUM NOTU: Renkleri tek sınıfta tutuyorum; bütün sayfalarda tutarlı lacivert, bordo ve açık zemin kullanılıyor.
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

    // SUNUM NOTU: Ortak tablo oluşturma metodu, tüm listelerde aynı DevExpress MusicGrid bileşenini kullanır.
    public static MusicGrid Grid(params string[] headers) => new MusicGrid(headers);

    public static int SelectedId(MusicGrid grid) => grid.SelectedId();

    // SUNUM NOTU: Kuruş olarak saklanan parayı TL'ye çevirip Türkçe para biçiminde gösteriyorum.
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

    public static bool IsSmokeTest { get; set; }

    public static void ShowError(Exception ex)
    {
        if (IsSmokeTest) throw new InvalidOperationException("UI test hatası", ex);
        MessageBox.Show(ex is DomainException ? ex.Message : "İşlem yapılamadı: " + ex.Message,
            "Müzik Kursu", MessageBoxButtons.OK, MessageBoxIcon.Warning);
    }

    public static bool Confirm(string question) => MessageBox.Show(question, "Onay",
        MessageBoxButtons.YesNo, MessageBoxIcon.Question) == DialogResult.Yes;
}
