using MuzikKursu.Domain;
namespace MuzikKursu.Application;

public sealed class EnrollmentService : ServiceBase
{
    public EnrollmentService(IStore store) : base(store) { }

    public IReadOnlyList<Enrollment> List(int? studentId = null, int? courseId = null,
        EnrollmentStatus? status = null)
    {
        var query = EnrollmentTable.Query();
        if (studentId.HasValue) query = query.Where(e => e.StudentId == studentId.Value);
        if (courseId.HasValue) query = query.Where(e => e.CourseId == courseId.Value);
        if (status.HasValue) query = query.Where(e => e.Status == status.Value);
        return query.OrderByDescending(e => e.EnrolledOn).ThenByDescending(e => e.Id).ToList();
    }

    public Enrollment Find(int id) => GetEnrollment(id);

    // SUNUM NOTU: Kurs kaydından önce öğrenci/eğitmen/kurs aktif mi, tarih geçerli mi, çift kayıt veya dolu kapasite var mı kontrol ediyorum.
    private Course ValidateActive(int studentId, int courseId, DateOnly date, int? exceptId = null)
    {
        var student = GetStudent(studentId);
        var course = GetCourse(courseId);
        if (!student.IsActive || !course.IsActive)
            throw new DomainException("Öğrenci ve kurs aktif olmalıdır.");
        if (!GetInstructor(course.InstructorId).IsActive)
            throw new DomainException("Eğitmen aktif olmalıdır.");
        if (date > course.EndDate)
            throw new DomainException("Kurs bitişinden sonra kayıt yapılamaz.");

        var activeEnrollments = EnrollmentTable.Query()
            .Where(e => e.CourseId == courseId && e.Status == EnrollmentStatus.Active);
        if (exceptId.HasValue)
            activeEnrollments = activeEnrollments.Where(e => e.Id != exceptId.Value);

        if (activeEnrollments.Any(e => e.StudentId == studentId))
            throw new DomainException("Öğrencinin bu kursta zaten aktif kaydı var.");
        if (activeEnrollments.Count() >= course.Capacity)
            throw new DomainException("Kurs kapasitesi dolu.");

        return course;
    }

    // SUNUM NOTU: Kontroller ve kayıt aynı transaction içinde yürütülür; o günkü kurs ücreti AgreedFeeCents olarak kopyalanır.
    public Enrollment Enroll(int studentId, int courseId, DateOnly date)
    {
        // Kontrol ve ekleme aynı işlem içinde yapılır.
        return Store.InTransaction(() =>
        {
            var course = ValidateActive(studentId, courseId, date);
            // Kayıt anındaki ücret saklanır; sonraki fiyat değişikliği eski borcu değiştirmez.
            var enrollment = new Enrollment(studentId, courseId, date, course.FeeCents);
            EnrollmentTable.Add(enrollment);
            Store.SaveChanges();
            return enrollment;
        });
    }

    public void UpdateDate(int id, DateOnly date)
    {
        Store.InTransaction(() =>
        {
            var enrollment = Find(id);
            var course = GetCourse(enrollment.CourseId);
            if (date > course.EndDate)
                throw new DomainException("Kayıt tarihi kurs bitişinden sonra olamaz.");
            bool hasEarlierPayment = PaymentTable.Query().Any(payment =>
                payment.EnrollmentId == id && !payment.IsVoided && payment.PaidOn < date);
            if (hasEarlierPayment)
                throw new DomainException("Ödeme tarihinden sonraya kayıt tarihi alınamaz.");

            enrollment.ChangeDate(date);
            Store.SaveChanges();
            return true;
        });
    }

    // SUNUM NOTU: İptal veya aktifleştirme sırasında ödeme ve aktif kayıt kuralları yeniden kontrol ediliyor.
    public void ChangeStatus(int id, EnrollmentStatus status)
    {
        Store.InTransaction(() =>
        {
            var enrollment = Find(id);
            if (status == EnrollmentStatus.Active)
                ValidateActive(enrollment.StudentId, enrollment.CourseId, enrollment.EnrolledOn, id);
            if (status == EnrollmentStatus.Cancelled &&
                PaymentTable.Query().Any(p => p.EnrollmentId == id && !p.IsVoided))
                throw new DomainException("Geçerli ödeme bulunan kayıt iptal edilemez; önce ödeme iadesi/iptalini işleyin.");

            enrollment.ChangeStatus(status);
            Store.SaveChanges();
            return true;
        });
    }

    public DeleteOutcome Delete(int id)
    {
        return Store.InTransaction(() =>
        {
            var enrollment = Find(id);
            var payments = PaymentTable.Query().Where(p => p.EnrollmentId == id);
            if (payments.Any(p => !p.IsVoided))
                throw new DomainException("Ödeme geçmişi bulunan kayıt silinemez. Önce ödemeyi işleyin.");
            if (payments.Any())
            {
                enrollment.ChangeStatus(EnrollmentStatus.Cancelled);
                Store.SaveChanges();
                return DeleteOutcome.Archived;
            }

            EnrollmentTable.Remove(enrollment);
            Store.SaveChanges();
            return DeleteOutcome.Deleted;
        });
    }
}
