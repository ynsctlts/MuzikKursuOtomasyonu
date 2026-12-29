using MuzikKursu.Domain;
using MuzikKursu.Application;
using MuzikKursu.Infrastructure;

namespace MuzikKursu.WinForms;

internal sealed class EnrollmentsPage : PageBase
{
    private readonly StoreFactory factory;
    private readonly MusicGrid grid = Theme.Grid("ID", "Öğrenci", "Kurs", "Tarih", "Durum", "Ücret", "Ödenen", "Kalan");
    private readonly ComboBox filter = new() { Width = 155, DropDownStyle = ComboBoxStyle.DropDownList, Margin = new Padding(8, 5, 8, 5) };

    public EnrollmentsPage(StoreFactory factory) : base("Öğrenciyi kursa kaydet, kayıt durumunu ve kalan borcu izle.")
    {
        this.factory = factory;
        Body.Controls.Add(grid);
        AddButton("Yeni kayıt", AddEnrollment, true);
        AddButton("Tarihi düzenle", EditDate);
        AddButton("Durum değiştir", ChangeStatus);
        AddButton("Sil / arşivle", DeleteEnrollment);
        filter.Items.AddRange(new object[] { "Tüm durumlar", "Aktif", "Tamamlandı", "İptal" });
        filter.SelectedIndex = 0;
        Toolbar.Controls.Add(filter);
        filter.SelectedIndexChanged += (_, _) => Run(Reload);
        Reload();
    }

    private void Reload()
    {
        using var backend = new BackendSession(factory);
        EnrollmentStatus? status = filter.SelectedIndex == 0 ? null : (EnrollmentStatus)(filter.SelectedIndex - 1);
        grid.Rows.Clear();
        foreach (var row in backend.Reports.Enrollments(status: status))
            grid.Rows.Add(row.Id, row.Student, row.Course, Theme.Date(row.Date), Theme.Status(row.Status),
                Theme.Money(row.AgreedFeeCents), Theme.Money(row.PaidCents), Theme.Money(row.RemainingCents));
        grid.ClearSelection();
    }

    // SUNUM NOTU: Öğrenci ile kursun ID'lerini seçim alanından alıp EnrollmentService'e gönderiyorum; ilişki kayıt tablosunda kuruluyor.
    private void AddEnrollment()
    {
        using var backend = new BackendSession(factory);
        var students = backend.Students.List().Select(s => new Choice(s.Id, s.FullName)).ToList();
        var courses = backend.Reports.Courses().Select(c => new Choice(c.Id, c.Name + " | " + Theme.Money(c.FeeCents) + " | Boş: " + c.Vacant)).ToList();
        if (students.Count == 0 || courses.Count == 0) throw new DomainException("Önce öğrenci ve kurs ekleyin.");
        using var dialog = new EditorDialog("Yeni kurs kaydı");
        var student = dialog.ChoiceField("Öğrenci", students);
        var course = dialog.ChoiceField("Kurs", courses);
        var date = dialog.DateField("Kayıt tarihi", DateOnly.FromDateTime(DateTime.Today));
        if (dialog.Edit(FindForm(), () =>
        {
            using var session = new BackendSession(factory);
            session.Enrollments.Enroll(EditorDialog.SelectedValue(student), EditorDialog.SelectedValue(course), EditorDialog.DateValue(date));
        })) Reload();
    }

    private void EditDate()
    {
        int id = Theme.SelectedId(grid);
        using var backend = new BackendSession(factory);
        using var dialog = new EditorDialog("Kayıt tarihi");
        var date = dialog.DateField("Yeni tarih", backend.Enrollments.Find(id).EnrolledOn);
        if (dialog.Edit(FindForm(), () =>
        {
            using var session = new BackendSession(factory);
            session.Enrollments.UpdateDate(id, EditorDialog.DateValue(date));
        })) Reload();
    }

    private void ChangeStatus()
    {
        int id = Theme.SelectedId(grid);
        using var backend = new BackendSession(factory);
        using var dialog = new EditorDialog("Kayıt durumu");
        var status = dialog.ChoiceField("Durum", Enum.GetValues<EnrollmentStatus>().Select(s => new Choice((int)s, Theme.Status(s))),
            (int)backend.Enrollments.Find(id).Status);
        if (dialog.Edit(FindForm(), () =>
        {
            using var session = new BackendSession(factory);
            session.Enrollments.ChangeStatus(id, (EnrollmentStatus)EditorDialog.SelectedValue(status));
        })) Reload();
    }

    private void DeleteEnrollment()
    {
        int id = Theme.SelectedId(grid);
        if (!Theme.Confirm("Seçili kayıt silinsin mi? Ödeme geçmişi varsa kurallar uygulanır.")) return;
        using var backend = new BackendSession(factory);
        var result = backend.Enrollments.Delete(id);
        Reload();
        if (result == DeleteOutcome.Archived) MessageBox.Show("Kayıt geçmişi korunarak arşivlendi.");
    }
}
