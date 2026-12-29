using MuzikKursu.Application;
using MuzikKursu.Domain;
using MuzikKursu.Infrastructure;

namespace MuzikKursu.WinForms;

internal sealed class PaymentsPage : PageBase
{
    private readonly StoreFactory factory;
    private readonly MusicGrid grid = Theme.Grid("ID", "Öğrenci", "Kurs", "Tarih", "Tutar", "Yöntem", "Not", "Durum");
    private readonly CheckBox useDates = new() { Text = "Tarih aralığı", AutoSize = true, Margin = new Padding(5, 10, 8, 0) };
    private readonly DateTimePicker from = new() { Format = DateTimePickerFormat.Short, Width = 125, Value = DateTime.Today.AddMonths(-1) };
    private readonly DateTimePicker to = new() { Format = DateTimePickerFormat.Short, Width = 125 };
    private readonly CheckBox voided = new() { Text = "İptalleri göster", AutoSize = true, Margin = new Padding(5, 10, 8, 0) };

    public PaymentsPage(StoreFactory factory) : base("Tahsilat ekle, düzelt ve gerektiğinde finansal geçmişi koruyarak iptal et.")
    {
        this.factory = factory;
        Body.Controls.Add(grid);
        AddButton("Yeni ödeme", () => EditPayment(null), true);
        AddButton("Düzenle", () => EditPayment(Theme.SelectedId(grid)));
        AddButton("Ödemeyi iptal et", CancelPayment);
        AddButton("Yenile", Reload);
        Toolbar.Controls.Add(voided);
        Toolbar.Controls.Add(useDates);
        Toolbar.Controls.Add(from);
        Toolbar.Controls.Add(to);
        from.Enabled = to.Enabled = false;
        useDates.CheckedChanged += (_, _) => { from.Enabled = to.Enabled = useDates.Checked; Run(Reload); };
        from.ValueChanged += (_, _) => { if (useDates.Checked) Run(Reload); };
        to.ValueChanged += (_, _) => { if (useDates.Checked) Run(Reload); };
        voided.CheckedChanged += (_, _) => Run(Reload);
        Reload();
    }

    private void Reload()
    {
        using var backend = new BackendSession(factory);
        grid.Rows.Clear();
        DateOnly? start = useDates.Checked ? EditorDialog.DateValue(from) : null;
        DateOnly? end = useDates.Checked ? EditorDialog.DateValue(to) : null;
        foreach (var payment in backend.Reports.Payments(start, end, voided.Checked))
            grid.Rows.Add(payment.Id, payment.Student, payment.Course, Theme.Date(payment.Date), Theme.Money(payment.AmountCents),
                Theme.Method(payment.Method), payment.Note ?? "", payment.IsVoided ? "İptal" : "Geçerli");
        grid.ClearSelection();
    }

    // SUNUM NOTU: Tahsilat formundaki kayıt, tarih, ödeme yöntemi ve tutarı servise aktarıyorum. Kuruş kullanılması hesaplamayı kesin tutar.
    private void EditPayment(int? id)
    {
        using var backend = new BackendSession(factory);
        var selected = id.HasValue ? backend.Payments.Find(id.Value) : null;
        var enrollments = backend.Reports.Enrollments()
            .Where(e => e.Status != EnrollmentStatus.Cancelled)
            .Select(e => new Choice(e.Id, e.Student + " | " + e.Course + " | Kalan: " + Theme.Money(e.RemainingCents))).ToList();
        if (enrollments.Count == 0) throw new DomainException("Önce bir kurs kaydı oluşturun.");
        if (selected?.IsVoided == true) throw new DomainException("İptal edilmiş ödeme düzenlenemez.");
        using var dialog = new EditorDialog("Ödeme bilgileri");
        var enrollment = dialog.ChoiceField("Kurs kaydı", enrollments, selected?.EnrollmentId);
        enrollment.Enabled = !id.HasValue;
        var amount = dialog.NumberField("Tutar (TL)", selected is null ? 500 : MoneyFormat.ToLira(selected.AmountCents), 0.01m, 100000000, 2);
        var date = dialog.DateField("Ödeme tarihi", selected?.PaidOn ?? DateOnly.FromDateTime(DateTime.Today));
        var method = dialog.ChoiceField("Ödeme yöntemi", Enum.GetValues<PaymentMethod>().Select(m => new Choice((int)m, Theme.Method(m))), (int)(selected?.Method ?? PaymentMethod.Cash));
        var note = dialog.TextField("Not", selected?.Note);
        if (dialog.Edit(FindForm(), () =>
        {
            using var session = new BackendSession(factory);
            var input = new PaymentInput(MoneyFormat.ToCents(amount.Value), EditorDialog.DateValue(date),
                (PaymentMethod)EditorDialog.SelectedValue(method), note.Text);
            if (id.HasValue) session.Payments.Update(id.Value, input);
            else session.Payments.Add(EditorDialog.SelectedValue(enrollment), input);
        })) Reload();
    }

    // SUNUM NOTU: Ödemeyi fiziksel olarak silmek yerine servis üzerinden iptal ediyorum; finans geçmişi korunur.
    private void CancelPayment()
    {
        int id = Theme.SelectedId(grid);
        if (!Theme.Confirm("Ödeme iptal edilsin mi? Finansal geçmiş korunacak, borç tekrar hesaplanacak.")) return;
        using var backend = new BackendSession(factory);
        backend.Payments.Delete(id);
        Reload();
    }
}
