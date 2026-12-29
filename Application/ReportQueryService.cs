using MuzikKursu.Domain;
namespace MuzikKursu.Application;

public record CourseRow(int Id, string Name, string Instructor, Instrument Instrument, long FeeCents, int Capacity, int Enrolled, int Vacant, DateOnly StartDate, DateOnly EndDate, bool IsActive);
public record EnrollmentRow(int Id, int StudentId, string Student, int CourseId, string Course, DateOnly Date, EnrollmentStatus Status, long AgreedFeeCents, long PaidCents, long RemainingCents);
public record PaymentRow(int Id, int EnrollmentId, string Student, string Course, DateOnly Date, long AmountCents, PaymentMethod Method, string? Note, bool IsVoided);
public record StudentStatement(int Id, string Student, long AgreedFeeCents, long PaidCents, long RemainingCents, int ActiveCourses);

/// <summary>UI tabloları ve raporlar için ilişkilendirilmiş, salt okunur DTO'lar.
/// Küçük yerel veritabanı için tek seferde okuyup birleştirir; DevExpress bağımlılığı yoktur.</summary>
public sealed class ReportQueryService : ServiceBase
{
    public ReportQueryService(IStore store) : base(store) { }
    public IReadOnlyList<CourseRow> Courses(bool includeInactive = false)
    {
        var instructors = InstructorTable.Query().ToList().ToDictionary(x => x.Id, x => x.FullName);
        var counts = EnrollmentTable.Query().Where(e => e.Status == EnrollmentStatus.Active).ToList()
            .GroupBy(e => e.CourseId).ToDictionary(g => g.Key, g => g.Count());
        return CourseTable.Query().Where(c => includeInactive || c.IsActive).OrderBy(c => c.Name).ToList().Select(c =>
        {
            var enrolled = counts.GetValueOrDefault(c.Id);
            return new CourseRow(c.Id, c.Name, instructors.GetValueOrDefault(c.InstructorId, "Bilinmiyor"), c.Instrument, c.FeeCents, c.Capacity, enrolled, Math.Max(c.Capacity - enrolled, 0), c.StartDate, c.EndDate, c.IsActive);
        }).ToList();
    }
    public IReadOnlyList<EnrollmentRow> Enrollments(int? studentId = null, int? courseId = null, EnrollmentStatus? status = null)
    {
        var students = StudentTable.Query().ToList().ToDictionary(x => x.Id, x => x.FullName);
        var courses = CourseTable.Query().ToList().ToDictionary(x => x.Id, x => x.Name);
        var paid = PaymentTable.Query().Where(p => !p.IsVoided).ToList().GroupBy(p => p.EnrollmentId).ToDictionary(g => g.Key, g => g.Sum(x => x.AmountCents));
        return EnrollmentTable.Query().Where(e => (studentId == null || e.StudentId == studentId) && (courseId == null || e.CourseId == courseId) && (status == null || e.Status == status))
            .OrderByDescending(e => e.EnrolledOn).ThenByDescending(e => e.Id).ToList().Select(e =>
            {
                var amount = paid.GetValueOrDefault(e.Id);
                return new EnrollmentRow(e.Id, e.StudentId, students.GetValueOrDefault(e.StudentId, "Bilinmiyor"), e.CourseId, courses.GetValueOrDefault(e.CourseId, "Bilinmiyor"), e.EnrolledOn, e.Status, e.AgreedFeeCents, amount, e.Status == EnrollmentStatus.Cancelled ? 0 : e.AgreedFeeCents - amount);
            }).ToList();
    }
    public IReadOnlyList<PaymentRow> Payments(DateOnly? from = null, DateOnly? to = null, bool includeVoided = false)
    {
        if (from.HasValue && to.HasValue && from > to) throw new DomainException("Başlangıç tarihi bitişten sonra olamaz.");
        var enrollments = Enrollments().ToDictionary(x => x.Id);
        return PaymentTable.Query().Where(p => (includeVoided || !p.IsVoided) && (from == null || p.PaidOn >= from) && (to == null || p.PaidOn <= to))
            .OrderByDescending(p => p.PaidOn).ThenByDescending(p => p.Id).ToList().Select(p =>
            {
                var e = enrollments[p.EnrollmentId];
                return new PaymentRow(p.Id, p.EnrollmentId, e.Student, e.Course, p.PaidOn, p.AmountCents, p.Method, p.Note, p.IsVoided);
            }).ToList();
    }
    // SUNUM NOTU: Öğrencinin kayıtlarını ve geçerli ödemelerini birleştirip toplam ücret, ödenen ve kalan borç hesaplıyorum.
    public StudentStatement Statement(int studentId)
    {
        var student = GetStudent(studentId);
        var rows = Enrollments(studentId).Where(e => e.Status != EnrollmentStatus.Cancelled).ToList();
        return new(studentId, student.FullName, rows.Sum(x => x.AgreedFeeCents), rows.Sum(x => x.PaidCents), rows.Sum(x => x.RemainingCents), rows.Count(x => x.Status == EnrollmentStatus.Active));
    }
}

