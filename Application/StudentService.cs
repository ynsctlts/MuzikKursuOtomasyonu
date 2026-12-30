using MuzikKursu.Domain;
namespace MuzikKursu.Application;

public sealed class StudentService : ServiceBase
{
    public StudentService(IStore store) : base(store) { }

    // SUNUM NOTU: Öğrencileri arama ve aktiflik durumuna göre filtreleme, ada göre sıralama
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

    // SUNUM NOTU: Yeni Student nesnesi oluşturma, Add ile ekleme, SaveChanges ile SQLite'a kaydetme
    public Student Add(PersonInput input)
    {
        var student = new Student(input.FirstName, input.LastName, input.Phone, input.Email);
        StudentTable.Add(student);
        Store.SaveChanges();
        return student;
    }

    // SUNUM NOTU: ID ile öğrenciyi bulma ve bilgilerini güncelleme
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

    // SUNUM NOTU: Geçmişi olan öğrenciyi silmeden pasife alma. Aktif kurs varsa önce kayıt çözülmeli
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
