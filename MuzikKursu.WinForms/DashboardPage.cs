using MuzikKursu.Infrastructure;

namespace MuzikKursu.WinForms;

internal sealed class DashboardPage : UserControl
{
    public DashboardPage(StoreFactory factory)
    {
        Font = Theme.NormalFont;
        BackColor = Theme.Background;
        using var backend = new BackendSession(factory);
        var summary = backend.Dashboard.GetSummary();

        var layout = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 3, RowCount = 3, BackColor = Theme.Background };
        for (int i = 0; i < 3; i++) layout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100f / 3));
        layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 145));
        layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 145));
        layout.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        layout.Controls.Add(Card("Aktif öğrenci", summary.ActiveStudents.ToString()), 0, 0);
        layout.Controls.Add(Card("Aktif kurs", summary.ActiveCourses.ToString()), 1, 0);
        layout.Controls.Add(Card("Aktif kayıt", summary.ActiveEnrollments.ToString()), 2, 0);
        layout.Controls.Add(Card("Toplam tahsilat", Theme.Money(summary.TotalCollectedCents)), 0, 1);
        layout.Controls.Add(Card("Kalan borç", Theme.Money(summary.OutstandingCents)), 1, 1);
        layout.Controls.Add(Card("Veritabanı", "SQLite"), 2, 1);

        var tip = new Label { Text = "MÜZİK KURSU YÖNETİMİ\n\nSol menüden öğrenci, eğitmen ve kurs kayıtlarını yönetebilir; ödemeleri ve kalan borçları takip edebilirsin. Yapay zekâ sekmesinde enstrüman önerisi alabilirsin.",
            Font = new Font("Segoe UI", 12), ForeColor = Theme.Navy, Padding = new Padding(24), Dock = DockStyle.Fill, BackColor = Color.White };
        layout.Controls.Add(tip, 0, 2);
        layout.SetColumnSpan(tip, 3);
        Controls.Add(layout);
    }

    private static Panel Card(string title, string value)
    {
        var card = new Panel { Dock = DockStyle.Fill, BackColor = Color.White, Margin = new Padding(0, 0, 12, 12), Padding = new Padding(16) };
        var heading = new Label { Text = title, ForeColor = Color.DimGray, Dock = DockStyle.Top, Height = 33 };
        var amount = new Label { Text = value, ForeColor = Theme.Burgundy, Font = new Font("Segoe UI", 21, FontStyle.Bold),
            Dock = DockStyle.Fill, TextAlign = ContentAlignment.MiddleLeft, AutoEllipsis = true };
        card.Controls.Add(amount);
        card.Controls.Add(heading);
        return card;
    }
}
