using MuzikKursu.Domain;
namespace MuzikKursu.Application;

public sealed class StudentService : ServiceBase
{
    public StudentService(IStore store) : base(store) { }

    // ÖĞRENCİLERİ ARAMA VE AKTİFLİK DURUMUNA GÖRE FİLTRELEME ADA GÖRE SIRALAMA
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

    // YENİ STUDENT NESNESİ OLUŞTURMA ADD İLE EKLEME SAVECHANGES İLE SQLİTE'A KAYDETME
    public Student Add(PersonInput input)
    {
        var student = new Student(input.FirstName, input.LastName, input.Phone, input.Email);
        StudentTable.Add(student);
        Store.SaveChanges();
        return student;
    }

    // ID İLE ÖĞRENCİYİ BULMA VE BİLGİLERİNİ GÜNCELLEME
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

    // GEÇMİŞİ OLAN ÖĞRENCİYİ SİLMEDEN PASİFE ALMA AKTİF KURS VARSA ÖNCE KAYIT ÇÖZÜLMELİ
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
