using TextEdit = DevExpress.XtraEditors.TextEdit;
using MuzikKursu.Application;
using MuzikKursu.Domain;
using MuzikKursu.Infrastructure;

namespace MuzikKursu.WinForms;

internal sealed class PeoplePage : PageBase
{
    private readonly StoreFactory factory;
    private readonly bool teachers;
    private readonly TextEdit search = new() { Width = 175, Margin = new Padding(5, 5, 8, 5) };
    private readonly CheckBox inactive = new() { Text = "Pasifleri göster", AutoSize = true, Margin = new Padding(5, 10, 8, 0) };
    private readonly MusicGrid grid;

    public PeoplePage(StoreFactory factory, bool teachers) : base(
        teachers ? "Eğitmenlerin uzmanlık ve iletişim bilgilerini yönet." : "Öğrencilerin kayıt ve iletişim bilgilerini yönet.")
    {
        this.factory = factory;
        this.teachers = teachers;
        grid = teachers
            ? Theme.Grid("ID", "Ad soyad", "Uzmanlık", "Telefon", "E-posta", "Durum")
            : Theme.Grid("ID", "Ad soyad", "Telefon", "E-posta", "Durum");
        Body.Controls.Add(grid);
        AddButton("Yeni ekle", () => EditPerson(null), true);
        AddButton("Düzenle", () => EditPerson(Theme.SelectedId(grid)));
        AddButton("Aktif / Pasif", ChangeActive);
        AddButton("Sil", DeletePerson);
        if (!teachers) AddButton("Ekstre", Statement);
        search.Properties.NullValuePrompt = "Ad veya bilgi ara";
        Toolbar.Controls.Add(search);
        Toolbar.Controls.Add(inactive);
        search.TextChanged += (_, _) => Run(Reload);
        inactive.CheckedChanged += (_, _) => Run(Reload);
        grid.View.DoubleClick += (_, _) => { if (grid.IsDataRowAtCursor()) Run(() => EditPerson(Theme.SelectedId(grid))); };
        Reload();
    }

    private void Reload()
    {
        using var backend = new BackendSession(factory);
        grid.Rows.Clear();
        if (teachers)
        {
            foreach (var person in backend.Instructors.List(search.Text, inactive.Checked))
                grid.Rows.Add(person.Id, person.FullName, person.Specialty, person.Phone ?? "", person.Email ?? "", Theme.Active(person.IsActive));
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
                var input = new PersonInput(first.Text, last.Text, phone.Text, email.Text);
                if (id.HasValue) backend.Students.Update(id.Value, input);
                else backend.Students.Add(input);
            }
        })) Reload();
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
