using TextEdit = DevExpress.XtraEditors.TextEdit;
using MuzikKursu.Application;
using MuzikKursu.Domain;
using MuzikKursu.Infrastructure;

namespace MuzikKursu.WinForms;

internal sealed class CoursesPage : PageBase
{
    private readonly StoreFactory factory;
    private readonly TextEdit search = new() { Width = 155, Margin = new Padding(5, 5, 8, 5) };
    private readonly CheckBox inactive = new() { Text = "Pasifleri göster", AutoSize = true, Margin = new Padding(5, 10, 8, 0) };
    private readonly MusicGrid grid = Theme.Grid("ID", "Kurs", "Eğitmen", "Enstrüman", "Ücret", "Kayıt / kapasite", "Başlangıç", "Bitiş", "Durum");

    public CoursesPage(StoreFactory factory) : base("Kursların eğitmen, ücret, kapasite ve tarihlerini yönet.")
    {
        this.factory = factory;
        Body.Controls.Add(grid);
        AddButton("Yeni kurs", () => EditCourse(null), true);
        AddButton("Düzenle", () => EditCourse(Theme.SelectedId(grid)));
        AddButton("Aktif / Pasif", ChangeActive);
        AddButton("Sil", DeleteCourse);
        search.Properties.NullValuePrompt = "Kurs ara";
        Toolbar.Controls.Add(search);
        Toolbar.Controls.Add(inactive);
        search.TextChanged += (_, _) => Run(Reload);
        inactive.CheckedChanged += (_, _) => Run(Reload);
        Reload();
    }

    private void Reload()
    {
        using var backend = new BackendSession(factory);
        grid.Rows.Clear();
        foreach (var course in backend.Reports.Courses(inactive.Checked))
        {
            if (!course.Name.Contains(search.Text.Trim(), StringComparison.CurrentCultureIgnoreCase) &&
                !Theme.InstrumentName(course.Instrument).Contains(search.Text.Trim(), StringComparison.CurrentCultureIgnoreCase)) continue;
            grid.Rows.Add(course.Id, course.Name, course.Instructor, Theme.InstrumentName(course.Instrument),
                Theme.Money(course.FeeCents), course.Enrolled + " / " + course.Capacity, Theme.Date(course.StartDate),
                Theme.Date(course.EndDate), Theme.Active(course.IsActive));
        }
        grid.ClearSelection();
    }

    // SUNUM NOTU: Kurs formunda eğitmen, enstrüman, kapasite, ücret ve tarih bilgilerini alıp servis üzerinden kaydediyorum.
    private void EditCourse(int? id)
    {
        using var backend = new BackendSession(factory);
        var selected = id.HasValue ? backend.Courses.Find(id.Value) : null;
        var teachers = backend.Instructors.List(includeInactive: false).Select(t => new Choice(t.Id, t.FullName)).ToList();
        if (teachers.Count == 0) throw new DomainException("Önce aktif bir eğitmen ekleyin.");
        using var dialog = new EditorDialog("Kurs bilgileri");
        var name = dialog.TextField("Kurs adı", selected?.Name);
        var teacher = dialog.ChoiceField("Eğitmen", teachers, selected?.InstructorId);
        var instrument = dialog.ChoiceField("Enstrüman", Enum.GetValues<Instrument>().Select(i => new Choice((int)i, Theme.InstrumentName(i))), (int)(selected?.Instrument ?? Instrument.Guitar));
        var fee = dialog.NumberField("Ücret (TL)", selected is null ? 1500 : MoneyFormat.ToLira(selected.FeeCents), 0, 100000000, 2);
        var capacity = dialog.NumberField("Kapasite", selected?.Capacity ?? 10, 1, 500);
        var today = DateOnly.FromDateTime(DateTime.Today);
        var start = dialog.DateField("Başlangıç", selected?.StartDate ?? today);
        var end = dialog.DateField("Bitiş", selected?.EndDate ?? today.AddMonths(1));
        if (dialog.Edit(FindForm(), () =>
        {
            using var session = new BackendSession(factory);
            var input = new CourseInput(EditorDialog.SelectedValue(teacher), name.Text,
                (Instrument)EditorDialog.SelectedValue(instrument), MoneyFormat.ToCents(fee.Value),
                (int)capacity.Value, EditorDialog.DateValue(start), EditorDialog.DateValue(end));
            if (id.HasValue) session.Courses.Update(id.Value, input);
            else session.Courses.Add(input);
        })) Reload();
    }

    private void ChangeActive()
    {
        int id = Theme.SelectedId(grid);
        if (!Theme.Confirm("Kursun aktiflik durumu değiştirilsin mi?")) return;
        using var backend = new BackendSession(factory);
        backend.Courses.SetActive(id, !backend.Courses.Find(id).IsActive);
        Reload();
    }

    private void DeleteCourse()
    {
        int id = Theme.SelectedId(grid);
        if (!Theme.Confirm("Kurs silinsin mi? İlişkili geçmiş varsa arşivlenir.")) return;
        using var backend = new BackendSession(factory);
        var result = backend.Courses.Delete(id);
        Reload();
        if (result == DeleteOutcome.Archived) MessageBox.Show("Kurs geçmişi korunarak pasife alındı.");
    }
}
