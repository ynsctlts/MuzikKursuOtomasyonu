using MuzikKursu.Domain;
namespace MuzikKursu.Application;

public sealed class PaymentService : ServiceBase
{
    public PaymentService(IStore store) : base(store) { }

    public IReadOnlyList<Payment> List(int? enrollmentId = null, bool includeVoided = false)
    {
        var query = PaymentTable.Query();
        if (enrollmentId.HasValue) query = query.Where(p => p.EnrollmentId == enrollmentId.Value);
        if (!includeVoided) query = query.Where(p => !p.IsVoided);
        return query.OrderByDescending(p => p.PaidOn).ThenByDescending(p => p.Id).ToList();
    }

    public Payment Find(int id) => GetPayment(id);

    // SUNUM NOTU: İptal edilmemiş ödemelerin toplamını hesaplıyorum; düzenlemede eski ödeme iki kez sayılmıyor.
    private long Paid(int enrollmentId, int? except = null)
    {
        var payments = PaymentTable.Query()
            .Where(p => p.EnrollmentId == enrollmentId && !p.IsVoided);
        // Ödeme düzenlenirken eski tutarı ikinci kez hesaba katma.
        if (except.HasValue) payments = payments.Where(p => p.Id != except.Value);
        return payments.Select(p => (long?)p.AmountCents).Sum() ?? 0;
    }

    // SUNUM NOTU: Tutarın pozitif olmasını, tarihin kayıttan önce olmamasını ve kalan borcu aşmamasını kontrol ediyorum.
    private void Validate(Enrollment enrollment, PaymentInput input, int? except = null)
    {
        if (enrollment.Status == EnrollmentStatus.Cancelled)
            throw new DomainException("İptal edilmiş kayda ödeme alınamaz.");
        Guard.Money(input.AmountCents, "Ödeme");
        if (input.PaidOn < enrollment.EnrolledOn)
            throw new DomainException("Ödeme tarihi kayıt tarihinden önce olamaz.");

        long remaining = enrollment.AgreedFeeCents - Paid(enrollment.Id, except);
        if (input.AmountCents > remaining)
            throw new DomainException("Ödeme kalan borcu aşamaz.");
    }

    // SUNUM NOTU: Kalan borç = kayıt anındaki anlaşılmış ücret - geçerli ödemeler. İptal edilmiş kayıtta bakiye sıfır.
    public EnrollmentBalance Balance(int enrollmentId)
    {
        var enrollment = GetEnrollment(enrollmentId);
        long paid = Paid(enrollmentId);
        long remaining = enrollment.AgreedFeeCents - paid;
        if (enrollment.Status == EnrollmentStatus.Cancelled) remaining = 0;
        return new EnrollmentBalance(enrollment.Id, enrollment.AgreedFeeCents, paid, remaining);
    }

    // SUNUM NOTU: Ödeme nesnesini transaction içinde doğrulayıp ekliyorum; SaveChanges ile kaydediliyor.
    public Payment Add(int enrollmentId, PaymentInput input)
    {
        return Store.InTransaction(() =>
        {
            var enrollment = GetEnrollment(enrollmentId);
            Validate(enrollment, input);
            var payment = new Payment(enrollmentId, input.AmountCents, input.PaidOn, input.Method, input.Note);
            PaymentTable.Add(payment);
            Store.SaveChanges();
            return payment;
        });
    }

    public void Update(int id, PaymentInput input)
    {
        Store.InTransaction(() =>
        {
            var payment = Find(id);
            if (payment.IsVoided)
                throw new DomainException("İptal edilmiş ödeme değiştirilemez.");
            Validate(GetEnrollment(payment.EnrollmentId), input, payment.Id);
            payment.Update(input.AmountCents, input.PaidOn, input.Method, input.Note);
            Store.SaveChanges();
            return true;
        });
    }

    // SUNUM NOTU: Ödeme silme aslında mantıksal iptaldir. IsVoided işaretlenir, eski kayıt saklanır.
    public void Delete(int id)
    {
        Store.InTransaction(() =>
        {
            // Fiziksel silme değil, geçmişi saklayan mantıksal iptal.
            var payment = Find(id);
            payment.Void();
            Store.SaveChanges();
            return true;
        });
    }
}
