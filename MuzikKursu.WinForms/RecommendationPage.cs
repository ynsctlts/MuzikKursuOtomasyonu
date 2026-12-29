using MuzikKursu.AI;
using MuzikKursu.Application;
using MuzikKursu.Infrastructure;

namespace MuzikKursu.WinForms;

internal sealed class RecommendationPage : PageBase
{
    private readonly StoreFactory factory;
    private MlCourseRecommendationService? model;
    private readonly ComboBox goal = new() { DropDownStyle = ComboBoxStyle.DropDownList, Dock = DockStyle.Fill };
    private readonly ComboBox style = new() { DropDownStyle = ComboBoxStyle.DropDownList, Dock = DockStyle.Fill };
    private readonly NumericUpDown experience = new() { Minimum = 0, Maximum = 60, Dock = DockStyle.Fill };
    private readonly NumericUpDown hours = new() { Minimum = 1, Maximum = 40, Value = 3, Dock = DockStyle.Fill };
    private readonly Label result = new() { Text = "Henüz öneri yapılmadı.", Dock = DockStyle.Fill,
        ForeColor = Theme.Navy, BackColor = Theme.Background, Padding = new Padding(18), Font = new Font("Segoe UI", 12) };

    public RecommendationPage(StoreFactory factory) : base("Hedefine ve çalışma alışkanlıklarına göre enstrüman önerisi al.")
    {
        this.factory = factory;
        var goals = new[] { "Şarkı eşliği", "Klasik müzik", "Orkestra", "Ritim", "Vokal", "Hobi" };
        goal.Items.AddRange(goals);
        style.Items.AddRange(MlCourseRecommendationService.Styles.ToArray());
        goal.SelectedIndex = 0;
        style.SelectedIndex = 0;
        var layout = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 2, RowCount = 7, Padding = new Padding(22) };
        layout.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 200));
        layout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        AddField(layout, 0, "Müzik hedefi", goal);
        AddField(layout, 1, "Müzik tarzı", style);
        AddField(layout, 2, "Deneyim (yıl)", experience);
        AddField(layout, 3, "Haftalık çalışma (saat)", hours);
        layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 52));
        var button = Theme.Button("Enstrüman öner");
        button.Click += (_, _) => Run(Recommend);
        layout.Controls.Add(button, 1, 4);
        layout.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        layout.Controls.Add(result, 0, 5);
        layout.SetColumnSpan(result, 2);
        layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 48));
        var note = new Label { Text = "ML.NET • 40 sentetik eğitim, 10 ayrı değerlendirme örneği. Eğitim amaçlı öneridir.",
            ForeColor = Color.DimGray, Dock = DockStyle.Fill };
        layout.Controls.Add(note, 0, 6);
        layout.SetColumnSpan(note, 2);
        Body.Controls.Add(layout);
    }

    private static void AddField(TableLayoutPanel layout, int row, string label, Control input)
    {
        layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 43));
        layout.Controls.Add(new Label { Text = label, Dock = DockStyle.Fill, TextAlign = ContentAlignment.MiddleLeft }, 0, row);
        layout.Controls.Add(input, 1, row);
        input.Margin = new Padding(0, 5, 0, 5);
    }

    private void Recommend()
    {
        // SUNUM NOTU: İlk öneri isteğinde yerel ML.NET modelini oluşturuyorum; sonraki isteklerde aynı sayfada yeniden kullanıyorum.
        model ??= new MlCourseRecommendationService();
        var input = new RecommendationInput(MlCourseRecommendationService.Goals[goal.SelectedIndex],
            MlCourseRecommendationService.Styles[style.SelectedIndex], (float)experience.Value, (float)hours.Value);
        // SUNUM NOTU: Hedef, tarz, deneyim ve çalışma süresi modele gönderiliyor; tahmin edilen enstrüman geri geliyor.
        var recommendation = model.Recommend(input);
        using var backend = new BackendSession(factory);
        // SUNUM NOTU: Önerilen enstrümanı mevcut kurslarla karşılaştırıp boş kapasitesi olan uygun kursları listeliyorum.
        var courses = backend.Reports.Courses().Where(c => c.Instrument == recommendation.Instrument && c.Vacant > 0).ToList();
        string available = courses.Count == 0 ? "Şu anda uygun açık kurs bulunmuyor." : "Uygun kurslar: " + string.Join(", ", courses.Select(c => c.Name));
        result.Text = "ÖNERİ: " + Theme.InstrumentName(recommendation.Instrument) + "\n\n" + available +
            "\n\n" + recommendation.Explanation;
    }
}
