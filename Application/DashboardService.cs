using MuzikKursu.Domain;
namespace MuzikKursu.Application;

public sealed class DashboardService : ServiceBase
{
    public DashboardService(IStore store) : base(store) { }

    // SUNUM NOTU: Aktif öğrenci, kurs, kayıt ve ödeme/borç sayılarını servis içinde hesaplayıp özet nesnesi olarak dönüyorum.
    public DashboardSummary GetSummary()
    {
        int studentCount = StudentTable.Query().Count(student => student.IsActive);
        int courseCount = CourseTable.Query().Count(course => course.IsActive);
        var enrollments = EnrollmentTable.Query()
            .Where(e => e.Status != EnrollmentStatus.Cancelled).ToList();
        var payments = PaymentTable.Query().Where(p => !p.IsVoided).ToList();

        int activeCount = 0;
        long totalCollected = 0;
        long totalDebt = 0;
        foreach (var payment in payments)
            totalCollected += payment.AmountCents;

        // Dictionary ile her kayıt için toplam ödemeyi bir kez hesapla.
        var paidByEnrollment = payments.GroupBy(p => p.EnrollmentId)
            .ToDictionary(group => group.Key, group => group.Sum(p => p.AmountCents));

        foreach (var enrollment in enrollments)
        {
            if (enrollment.Status == EnrollmentStatus.Active) activeCount++;
            long paid = paidByEnrollment.GetValueOrDefault(enrollment.Id);
            totalDebt += Math.Max(0, enrollment.AgreedFeeCents - paid);
        }

        return new DashboardSummary(studentCount, courseCount, activeCount, totalCollected, totalDebt);
    }
}
