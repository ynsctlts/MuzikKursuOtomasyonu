using MuzikKursu.Domain;
namespace MuzikKursu.Application;

public sealed class StudentService : ServiceBase
{
    public StudentService(IStore store) : base(store) { }

    // SUNUM NOTU: Aktiflik ve arama metniyle öğrencileri filtreliyorum; soyad ve ada göre sıralıyorum.
    public IReadOnlyList<Student> List(string? search = null, bool includeInactive = false)
    {
        var students = StudentTable.Query()
            .Where(student => includeInactive || student.IsActive)
            .OrderBy(student => student.LastName)
            .ThenBy(student => student.FirstName)
            .ToList();

        return students.Where(student =>
            Matches(student.FullName, search) ||
            Matches(student.Phone, search) ||
            Matches(student.Email, search)).ToList();
    }

    public Student Find(int id) => GetStudent(id);

    // SUNUM NOTU: Öğrenci nesnesini kurucu ile oluşturuyorum. Repository ekler, Store.SaveChanges gerçek SQLite kaydını gerçekleştirir.
    public Student Add(PersonInput input)
    {
        var student = new Student(input.FirstName, input.LastName, input.Phone, input.Email);
        StudentTable.Add(student);
        Store.SaveChanges();
        return student;
    }

    // SUNUM NOTU: ID ile mevcut öğrenciyi bulup Update üzerinden doğrulayarak yeni bilgileri kaydediyorum.
    public void Update(int id, PersonInput input)
    {
        var student = Find(id);
        student.Update(input.FirstName, input.LastName, input.Phone, input.Email);
        Store.SaveChanges();
    }

    public void SetActive(int id, bool active)
    {
        var student = Find(id);
        bool hasActiveCourse = EnrollmentTable.Query().Any(enrollment =>
            enrollment.StudentId == id && enrollment.Status == EnrollmentStatus.Active);
        if (!active && hasActiveCourse)
            throw new DomainException("Aktif kurs kaydı bulunan öğrenci pasife alınamaz.");

        student.SetActive(active);
        Store.SaveChanges();
    }

    // SUNUM NOTU: Geçmişi olan öğrenciyi doğrudan silmiyorum; pasife alıyorum. Aktif kursu varsa önce kayıt durumunun çözülmesi gerekiyor.
    public DeleteOutcome Delete(int id)
    {
        var student = Find(id);
        bool hasHistory = EnrollmentTable.Query().Any(enrollment => enrollment.StudentId == id);
        if (hasHistory)
        {
            SetActive(id, false);
            return DeleteOutcome.Archived;
        }

        StudentTable.Remove(student);
        Store.SaveChanges();
        return DeleteOutcome.Deleted;
    }
}
