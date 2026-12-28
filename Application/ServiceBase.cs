using MuzikKursu.Domain;
using System.Globalization;
namespace MuzikKursu.Application;

public abstract class ServiceBase
{
    protected IStore Store { get; }

    protected ServiceBase(IStore store)
    {
        Store = store;
    }

    // Beş tabloya tek repository altyapısı üzerinden, açık isimlerle erişilir.
    protected IRepository<Student> StudentTable => Store.Set<Student>();
    protected IRepository<Instructor> InstructorTable => Store.Set<Instructor>();
    protected IRepository<Course> CourseTable => Store.Set<Course>();
    protected IRepository<Enrollment> EnrollmentTable => Store.Set<Enrollment>();
    protected IRepository<Payment> PaymentTable => Store.Set<Payment>();

    protected Student GetStudent(int id)
    {
        return StudentTable.Find(id) ?? throw new DomainException("Öğrenci bulunamadı.");
    }

    protected Instructor GetInstructor(int id)
    {
        return InstructorTable.Find(id) ?? throw new DomainException("Eğitmen bulunamadı.");
    }

    protected Course GetCourse(int id)
    {
        return CourseTable.Find(id) ?? throw new DomainException("Kurs bulunamadı.");
    }

    protected Enrollment GetEnrollment(int id)
    {
        return EnrollmentTable.Find(id) ?? throw new DomainException("Kayıt bulunamadı.");
    }

    protected Payment GetPayment(int id)
    {
        return PaymentTable.Find(id) ?? throw new DomainException("Ödeme bulunamadı.");
    }

    protected static bool Matches(string? value, string? search)
    {
        if (string.IsNullOrWhiteSpace(search)) return true;
        if (value is null) return false;
        var comparer = CultureInfo.GetCultureInfo("tr-TR").CompareInfo;
        return comparer.IndexOf(value, search.Trim(),
            CompareOptions.IgnoreCase | CompareOptions.IgnoreNonSpace) >= 0;
    }
}
