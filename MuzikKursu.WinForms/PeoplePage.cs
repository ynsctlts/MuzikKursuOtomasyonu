using TextEdit = DevExpress.XtraEditors.TextEdit;
using MuzikKursu.Application;
using MuzikKursu.Domain;
using MuzikKursu.Infrastructure;

namespace MuzikKursu.WinForms;

internal sealed class PeoplePage : PageBase
{
    private readonly StoreFactory factory;
    private readonly bool teachers;
    // SUNUM NOTU: DevExpress TextEdit arama kutusudur; yazılan metne göre kişi listesi yenilenir.
    private readonly TextEdit search = new() { Width = 175, Margin = new Padding(5, 5, 8, 5) };
    private readonly CheckBox inactive = new() { Text = "Pasifleri göster", AutoSize = true, Margin = new Padding(5, 10, 8, 0) };
    private readonly MusicGrid grid;
    private readonly DateTimePicker month = new() { Format = DateTimePickerFormat.Custom, CustomFormat = "MM/yyyy", ShowUpDown = true, Width = 132, Margin = new Padding(5, 5, 8, 5) };

    public PeoplePage(StoreFactory factory, bool teachers) : base(
        teachers ? "Eğitmen bilgileri, seçili ayın ders planı ve hak edişleri." : "Öğrencilerin kayıt ve iletişim bilgilerini yönet.")
    {
        this.factory = factory;
        this.teachers = teachers;
        grid = teachers
            ? Theme.Grid("ID", "Ad soyad", "Uzmanlık", "Planlanan", "Yapılan", "Ders ücreti", "Planlanan tutar", "Hak ediş", "Durum", "Telefon", "E-posta")
            : Theme.Grid("ID", "Ad soyad", "Telefon", "E-posta", "Durum");
        Body.Controls.Add(grid);
        AddButton("Yeni ekle", () => EditPerson(null), true);
        AddButton("Düzenle", () => EditPerson(Theme.SelectedId(grid)));
        AddButton("Aktif / Pasif", ChangeActive);
        AddButton("Sil", DeletePerson);
        if (teachers)
        {
            AddButton("Aylık ders", EditMonth);
            Toolbar.Controls.Add(month);
            month.ValueChanged += (_, _) => Run(Reload);
            grid.View.OptionsView.ColumnAutoWidth = false;
            grid.View.Columns["Planlanan"].Width = 112;
            grid.View.Columns["Yapılan"].Width = 80;
            grid.View.Columns["Ad soyad"].Width = 155;
            grid.View.Columns["Ders ücreti"].Width = 110;
            grid.View.Columns["Planlanan tutar"].Width = 155;
            grid.View.Columns["Hak ediş"].Width = 110;
            grid.View.Columns["Uzmanlık"].Width = 100;
            grid.View.Columns["Telefon"].Width = 115;
        }
        else AddButton("Ekstre", Statement);
        search.Properties.NullValuePrompt = "Ad veya bilgi ara";
        Toolbar.Controls.Add(search);
        Toolbar.Controls.Add(inactive);
        // SUNUM NOTU: Metin değiştiğinde Reload çalışır; servis filtrelenmiş kayıtları getirir.
        search.TextChanged += (_, _) => Run(Reload);
        inactive.CheckedChanged += (_, _) => Run(Reload);
        grid.View.DoubleClick += (_, _) => { if (grid.IsDataRowAtCursor()) Run(() => EditPerson(Theme.SelectedId(grid))); };
        Reload();
    }

    // SUNUM NOTU: Yeni bir backend oturumu açıp sorgu sonucunu grid'e aktarıyorum. Rows.Clear sadece ekranı temizler.
    private void Reload()
    {
        using var backend = new BackendSession(factory);
        grid.Rows.Clear();
        if (teachers)
        {
            var plans = backend.InstructorMonths.List(DateOnly.FromDateTime(month.Value));
            foreach (var person in backend.Instructors.List(search.Text, inactive.Checked))
            {
                var plan = plans.SingleOrDefault(x => x.InstructorId == person.Id);
                grid.Rows.Add(person.Id, person.FullName, person.Specialty,
                    plan?.PlannedLessons.ToString() ?? "-", plan?.CompletedLessons.ToString() ?? "-",
                    plan == null ? "-" : Theme.Money(plan.RateCents),
                    plan == null ? "-" : Theme.Money(plan.ExpectedCents),
                    plan == null ? "-" : Theme.Money(plan.DueCents),
                    Theme.Active(person.IsActive), person.Phone ?? "", person.Email ?? "");
            }
        }
        else
        {
            foreach (var person in backend.Students.List(search.Text, inactive.Checked))
                grid.Rows.Add(person.Id, person.FullName, person.Phone ?? "", person.Email ?? "", Theme.Active(person.IsActive));
        }
        grid.ClearSelection();
    }

    private void EditPerson(int? id)
    {
        Person? selected = null;
        if (id.HasValue)
        {
            using var backend = new BackendSession(factory);
            selected = teachers ? backend.Instructors.Find(id.Value) : backend.Students.Find(id.Value);
        }
        // SUNUM NOTU: Öğrenci ve eğitmen bilgilerinin ortak diyalogdan alınması kod tekrarını önler.
        using var dialog = new EditorDialog(teachers ? "Eğitmen bilgileri" : "Öğrenci bilgileri");
        var first = dialog.TextField("Ad", selected?.FirstName);
        var last = dialog.TextField("Soyad", selected?.LastName);
        var phone = dialog.TextField("Telefon", selected?.Phone);
        var email = dialog.TextField("E-posta", selected?.Email);
        var specialty = teachers ? dialog.TextField("Uzmanlık", (selected as Instructor)?.Specialty) : null;
        if (dialog.Edit(FindForm(), () =>
        {
            using var backend = new BackendSession(factory);
            if (teachers)
            {
                var input = new InstructorInput(first.Text, last.Text, specialty!.Text, phone.Text, email.Text);
                if (id.HasValue) backend.Instructors.Update(id.Value, input);
                else backend.Instructors.Add(input);
            }
            else
            {
                // SUNUM NOTU: Form alanlarından PersonInput veri nesnesini oluşturuyorum; kayıt ID'si varsa güncelleme, yoksa ekleme yapılıyor.
                var input = new PersonInput(first.Text, last.Text, phone.Text, email.Text);
                if (id.HasValue) backend.Students.Update(id.Value, input);
                else backend.Students.Add(input);
            }
        })) Reload();
    }

    // SUNUM NOTU: Seçilen eğitmen ve ay için plan, yapılan ders sayısı ve ders başı ücretini formdan alıyorum.
    private void EditMonth()
    {
        int id = Theme.SelectedId(grid);
        var selectedMonth = DateOnly.FromDateTime(month.Value);
        using var backend = new BackendSession(factory);
        var plan = backend.InstructorMonths.Find(id, selectedMonth);
        using var dialog = new EditorDialog("Aylık ders planı | " + selectedMonth.ToString("MM/yyyy"));
        var planned = dialog.NumberField("Planlanan ders", plan?.PlannedLessons ?? 0, 0, 1000);
        var completed = dialog.NumberField("Yapılan ders", plan?.CompletedLessons ?? 0, 0, 1000);
        var rate = dialog.NumberField("Ders başı ücret (TL)", MoneyFormat.ToLira(plan?.RateCents ?? 0), 0, 100000000, 2);
        // SUNUM NOTU: Seçili ayın ders planı servise gönderiliyor. Tutarı kuruşa çeviriyorum; başarılı olunca liste yenileniyor.
        if (dialog.Edit(FindForm(), () => backend.InstructorMonths.Save(
            id, selectedMonth, (int)planned.Value, (int)completed.Value, MoneyFormat.ToCents(rate.Value))))
            Reload();
    }

    private void ChangeActive()
    {
        int id = Theme.SelectedId(grid);
        if (!Theme.Confirm("Seçili kişinin aktiflik durumu değiştirilsin mi?")) return;
        using var backend = new BackendSession(factory);
        if (teachers) backend.Instructors.SetActive(id, !backend.Instructors.Find(id).IsActive);
        else backend.Students.SetActive(id, !backend.Students.Find(id).IsActive);
        Reload();
    }

    private void DeletePerson()
    {
        int id = Theme.SelectedId(grid);
        if (!Theme.Confirm("Seçili kayıt silinsin mi? İlişkili geçmiş varsa arşivlenir.")) return;
        using var backend = new BackendSession(factory);
        var result = teachers ? backend.Instructors.Delete(id) : backend.Students.Delete(id);
        Reload();
        if (result == DeleteOutcome.Archived) MessageBox.Show("Geçmişi korunarak pasife alındı.");
    }

    // SUNUM NOTU: Öğrenci ekstresini rapor servisinden alıyorum; anlaşılmış ücret, tahsilat ve kalan borç gösteriliyor.
    private void Statement()
    {
        using var backend = new BackendSession(factory);
        var item = backend.Reports.Statement(Theme.SelectedId(grid));
        MessageBox.Show(item.Student + "\nAktif kurs: " + item.ActiveCourses +
            "\nToplam ücret: " + Theme.Money(item.AgreedFeeCents) +
            "\nToplam ödeme: " + Theme.Money(item.PaidCents) +
            "\nKalan borç: " + Theme.Money(item.RemainingCents), "Öğrenci ekstresi");
    }
}
