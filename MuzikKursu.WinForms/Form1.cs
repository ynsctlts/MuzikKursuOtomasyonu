using MuzikKursu.Infrastructure;

namespace MuzikKursu.WinForms;

public partial class Form1 : Form
{
    private readonly Panel content = new();
    private readonly Label pageTitle = new();
    private readonly List<Button> menuButtons = new();

    // Visual Studio tasarım ekranı için varsayılan kurucu.
    public Form1()
    {
        InitializeComponent();
    }

    // Uygulama çalışırken veritabanı bağlantısını alır.
    public Form1(StoreFactory factory) : this()
    {
        Text = "Müzik Kursu | Yönetim Paneli";
        MinimumSize = new Size(1000, 660);
        Size = new Size(1230, 790);
        StartPosition = FormStartPosition.CenterScreen;
        Font = Theme.NormalFont;
        BackColor = Theme.Background;

        // SUNUM NOTU: İki sütunlu bir düzen kullanıyorum: solda sabit menü, sağda esnek içerik alanı.
        var layout = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 2, RowCount = 1, Margin = Padding.Empty };
        layout.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 204));
        layout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        Controls.Add(layout);

        var menu = new FlowLayoutPanel
        {
            Dock = DockStyle.Fill, BackColor = Theme.Navy, FlowDirection = FlowDirection.TopDown,
            WrapContents = false, Padding = new Padding(14, 25, 12, 12), Margin = Padding.Empty
        };
        layout.Controls.Add(menu, 0, 0);

        var logo = new Label { Text = "Müzik Kursu", ForeColor = Color.White, Font = new Font("Segoe UI", 12, FontStyle.Bold),
            AutoSize = false, Size = new Size(177, 42), TextAlign = ContentAlignment.MiddleLeft };
        menu.Controls.Add(logo);
        menu.Controls.Add(new Label { Text = "Yönetim sistemi", ForeColor = Color.FromArgb(183, 196, 216),
            AutoSize = false, Size = new Size(177, 37) });

        var main = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 1, RowCount = 2,
            Margin = Padding.Empty, Padding = new Padding(24, 12, 24, 18) };
        main.RowStyles.Add(new RowStyle(SizeType.Absolute, 73));
        main.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        layout.Controls.Add(main, 1, 0);

        pageTitle.Font = new Font("Segoe UI", 22, FontStyle.Bold);
        pageTitle.ForeColor = Theme.Navy;
        pageTitle.Dock = DockStyle.Fill;
        pageTitle.TextAlign = ContentAlignment.MiddleLeft;
        main.Controls.Add(pageTitle, 0, 0);
        content.Dock = DockStyle.Fill;
        content.BackColor = Theme.Background;
        main.Controls.Add(content, 0, 1);

        // SUNUM NOTU: Her menüye bir UserControl oluşturma işlevi bağlıyorum. Öğrenci/eğitmen aynı PeoplePage sınıfını kullanır.
        AddMenu(menu, "Genel Bakış", () => new DashboardPage(factory));
        AddMenu(menu, "Öğrenciler", () => new PeoplePage(factory, false));
        AddMenu(menu, "Eğitmenler", () => new PeoplePage(factory, true));
        AddMenu(menu, "Kurslar", () => new CoursesPage(factory));
        AddMenu(menu, "Kayıtlar", () => new EnrollmentsPage(factory));
        AddMenu(menu, "Ödemeler", () => new PaymentsPage(factory));
        AddMenu(menu, "Yapay Zekâ", () => new RecommendationPage(factory));
        ShowPage(menuButtons[0], "Genel Bakış", () => new DashboardPage(factory));
    }

    private void AddMenu(FlowLayoutPanel menu, string title, Func<UserControl> createPage)
    {
        var button = Theme.Button(title, Theme.Navy);
        button.AutoSize = false;
        button.Width = 174;
        button.Height = 46;
        button.TextAlign = ContentAlignment.MiddleLeft;
        button.Padding = new Padding(12, 0, 0, 0);
        button.Margin = new Padding(0, 3, 0, 3);
        // SUNUM NOTU: Click olayı ile butona basıldığında ilgili ekranı açıyorum.
        button.Click += (_, _) => ShowPage(button, title, createPage);
        menuButtons.Add(button);
        menu.Controls.Add(button);
    }

    private void ShowPage(Button selectedButton, string title, Func<UserControl> createPage)
    {
        try
        {
            var page = createPage();
            // Eski ekranı kapat; yeni ekran açıldığında verileri tekrar oku.
            // SUNUM NOTU: Önce eski ekranı kaldırıyorum, sonra yeni sayfayı panelde gösteriyorum; seçili menüyü bordo yapıyorum.
            while (content.Controls.Count > 0) content.Controls[0].Dispose();
            page.Dock = DockStyle.Fill;
            content.Controls.Add(page);
            pageTitle.Text = title;
            foreach (var button in menuButtons)
                button.BackColor = button == selectedButton ? Theme.Burgundy : Theme.Navy;
        }
        catch (Exception ex)
        {
            Theme.ShowError(ex);
        }
    }
}
