using TextEdit = DevExpress.XtraEditors.TextEdit;
using System.Data;
using MuzikKursu.Infrastructure;

namespace MuzikKursu.WinForms;

// Bu test normal programdan bağımsız, yalnız geçici ve kurgusal veritabanında çalışır.
internal static class UiSmokeTest
{
    public static int Run(string folder)
    {
        Theme.IsSmokeTest = true;
        Directory.CreateDirectory(folder);
        var log = new List<string>();
        try
        {
            var factory = new StoreFactory(Path.Combine(folder, "smoke.db"));
            if (File.Exists(factory.DatabasePath)) throw new InvalidOperationException("Test veritabanı zaten var.");
            factory.Initialize();
            using (var form = new Form1(factory))
            {
                form.Show();
                System.Windows.Forms.Application.DoEvents();
                Capture(form, folder, "01-dashboard-empty.png");

                Click(form, "Eğitmenler");
                FillDialog(form, "Yeni ekle", d =>
                {
                    var boxes = All(d).OfType<TextEdit>().ToArray();
                    boxes[0].Text = "Demo";
                    boxes[1].Text = "Eğitmen";
                    boxes[4].Text = "Gitar";
                });
                CheckGrid(form, "Demo Eğitmen");
                log.Add("PASS eğitmen ekleme butonu ve formu");
                SelectFirst(form);
                FillDialog(form, "Aylık ders", d =>
                {
                    var numbers = All(d).OfType<NumericUpDown>().ToArray();
                    numbers[0].Value = 20;
                    numbers[1].Value = 12;
                    numbers[2].Value = 300;
                });
                CheckGrid(form, "20", "12", "300,00 TL", "6.000,00 TL", "3.600,00 TL");
                log.Add("PASS aylık ders planı ve hak ediş");
                Capture(form, folder, "07-instructor-month.png");
                var monthPicker = All(form).OfType<DateTimePicker>().Single();
                var selectedMonth = monthPicker.Value;
                monthPicker.Value = selectedMonth.AddMonths(1);
                CheckGrid(form, "-");
                monthPicker.Value = selectedMonth;
                CheckGrid(form, "3.600,00 TL");
                log.Add("PASS ay filtresi ve geçmişi");

                Click(form, "Öğrenciler");
                FillDialog(form, "Yeni ekle", d =>
                {
                    var boxes = All(d).OfType<TextEdit>().ToArray();
                    boxes[0].Text = "Demo";
                    boxes[1].Text = "Öğrenci";
                });
                CheckGrid(form, "Demo Öğrenci");
                log.Add("PASS öğrenci ekleme butonu ve formu");
                SelectFirst(form);
                FillDialog(form, "Düzenle", d => All(d).OfType<TextEdit>().First().Text = "Sunum");
                CheckGrid(form, "Sunum Öğrenci");
                SelectFirst(form);
                FillDialog(form, "Düzenle", d => All(d).OfType<TextEdit>().First().Text = "Demo");
                CheckGrid(form, "Demo Öğrenci");
                log.Add("PASS GridView gizli ID ile öğrenci düzenleme");
                Capture(form, folder, "02-students.png");

                Click(form, "Kurslar");
                FillDialog(form, "Yeni kurs", d => All(d).OfType<TextEdit>().First().Text = "Gitar Başlangıç");
                CheckGrid(form, "Gitar Başlangıç");
                log.Add("PASS kurs oluşturma");

                Click(form, "Kayıtlar");
                FillDialog(form, "Yeni kayıt", _ => { });
                CheckGrid(form, "Demo Öğrenci", "Gitar Başlangıç");
                log.Add("PASS kurs kaydı");

                Click(form, "Ödemeler");
                FillDialog(form, "Yeni ödeme", _ => { });
                CheckGrid(form, "500,00 TL");
                log.Add("PASS ödeme formu");
                SelectFirst(form);
                FillDialog(form, "Düzenle", d => All(d).OfType<NumericUpDown>().First().Value = 600);
                CheckGrid(form, "600,00 TL");
                SelectFirst(form);
                FillDialog(form, "Düzenle", d => All(d).OfType<NumericUpDown>().First().Value = 500);
                CheckGrid(form, "500,00 TL");
                log.Add("PASS GridView seçili ödeme düzeltme");
                Capture(form, folder, "03-payments.png");

                Click(form, "Kayıtlar");
                CheckGrid(form, "1.000,00 TL");
                log.Add("PASS 1.000 TL bakiye arayüzde");
                Capture(form, folder, "04-enrollments.png");

                Click(form, "Yapay Zekâ");
                Click(form, "Enstrüman öner");
                if (!All(form).OfType<Label>().Any(l => l.Text.Contains("ÖNERİ: Gitar")))
                    throw new InvalidOperationException("Model sonucu ekranda bulunamadı.");
                log.Add("PASS gerçek ML.NET tahmini");
                Capture(form, folder, "05-ai.png");

                Click(form, "Genel Bakış");
                if (!All(form).OfType<Label>().Any(l => l.Text == "1.000,00 TL"))
                    throw new InvalidOperationException("Dashboard bakiye hatası.");
                log.Add("PASS dashboard güncel bakiye");
                Capture(form, folder, "06-dashboard.png");
                form.Close();
            }

            // Uygulama penceresini yeni oturumla yeniden aç ve verileri oku.
            using (var form = new Form1(factory))
            {
                form.Show();
                Click(form, "Kayıtlar");
                CheckGrid(form, "1.000,00 TL");
                Click(form, "Eğitmenler");
                CheckGrid(form, "3.600,00 TL");
                form.Close();
                log.Add("PASS yeni pencere/veritabanı oturumunda kalıcılık");
            }
            log.Add("13/13 UI smoke kontrolü geçti.");
            File.WriteAllLines(Path.Combine(folder, "result.txt"), log);
            return 0;
        }
        catch (Exception ex)
        {
            log.Add("FAIL: " + ex);
            File.WriteAllLines(Path.Combine(folder, "result.txt"), log);
            return 1;
        }
    }

    private static IEnumerable<Control> All(Control root)
    {
        foreach (Control child in root.Controls)
        {
            yield return child;
            foreach (var descendant in All(child)) yield return descendant;
        }
    }

    private static void Click(Form root, string title)
    {
        var button = All(root).OfType<Button>().Single(b => b.Text == title);
        button.PerformClick();
        System.Windows.Forms.Application.DoEvents();
    }

    private static void FillDialog(Form root, string buttonTitle, Action<EditorDialog> fill)
    {
        Exception? error = null;
        bool found = false;
        using var timer = new System.Windows.Forms.Timer { Interval = 150 };
        timer.Tick += (_, _) =>
        {
            var dialog = System.Windows.Forms.Application.OpenForms.OfType<EditorDialog>().FirstOrDefault();
            if (dialog == null) return;
            timer.Stop();
            try
            {
                found = true;
                fill(dialog);
                All(dialog).OfType<Button>().Single(b => b.Text == "Kaydet").PerformClick();
            }
            catch (Exception ex)
            {
                error = ex;
                dialog.Close();
            }
        };
        timer.Start();
        Click(root, buttonTitle);
        timer.Stop();
        if (error != null) throw error;
        if (!found) throw new InvalidOperationException("Düzenleme penceresi açılmadı.");
    }

    private static void SelectFirst(Form form)
    {
        var grid = All(form).OfType<MusicGrid>().Single();
        grid.ForceInitialize();
        grid.View.RefreshData();
        grid.Focus();
        grid.View.MoveFirst();
        grid.View.FocusedRowHandle = 0;
        System.Windows.Forms.Application.DoEvents();
        if (grid.SelectedId() <= 0) throw new InvalidOperationException("GridView kayıt ID seçimi başarısız.");
    }

    private static void CheckGrid(Form form, params string[] expected)
    {
        var grid = All(form).OfType<MusicGrid>().Single();
        if (grid.Rows.Count == 0) throw new InvalidOperationException("Tablo boş.");
        var values = grid.Rows.Cast<DataRow>().SelectMany(r => r.ItemArray).Select(c => Convert.ToString(c)).ToList();
        foreach (string value in expected)
            if (!values.Contains(value)) throw new InvalidOperationException("Tabloda bulunamadı: " + value);
    }

    private static void Capture(Form form, string folder, string name)
    {
        System.Windows.Forms.Application.DoEvents();
        using var bitmap = new Bitmap(form.Width, form.Height);
        form.DrawToBitmap(bitmap, new Rectangle(0, 0, bitmap.Width, bitmap.Height));
        bitmap.Save(Path.Combine(folder, name), System.Drawing.Imaging.ImageFormat.Png);
    }
}
