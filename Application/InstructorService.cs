using MuzikKursu.Domain;
namespace MuzikKursu.Application;

public sealed class InstructorService : ServiceBase
{
    public InstructorService(IStore store) : base(store) { }

    public IReadOnlyList<Instructor> List(string? search = null, bool includeInactive = false)
    {
        var instructors = InstructorTable.Query()
            .Where(instructor => includeInactive || instructor.IsActive)
            .OrderBy(instructor => instructor.LastName).ToList();
        return instructors.Where(instructor =>
            Matches(instructor.FullName, search) || Matches(instructor.Specialty, search)).ToList();
    }

    public Instructor Find(int id) => GetInstructor(id);

    // SUNUM NOTU: Eğitmen nesnesini oluşturup repository ve SaveChanges ile veritabanına ekliyorum.
    public Instructor Add(InstructorInput input)
    {
        var instructor = new Instructor(input.FirstName, input.LastName, input.Specialty, input.Phone, input.Email);
        InstructorTable.Add(instructor);
        Store.SaveChanges();
        return instructor;
    }

    public void Update(int id, InstructorInput input)
    {
        var instructor = Find(id);
        instructor.Update(input.FirstName, input.LastName, input.Specialty, input.Phone, input.Email);
        Store.SaveChanges();
    }

    public void SetActive(int id, bool active)
    {
        if (!active && CourseTable.Query().Any(course => course.InstructorId == id && course.IsActive))
            throw new DomainException("Aktif kursu bulunan eğitmen pasife alınamaz.");
        Find(id).SetActive(active);
        Store.SaveChanges();
    }

    // SUNUM NOTU: Kurs veya aylık ders geçmişi varsa kaydı koruyup arşivliyorum.
    public DeleteOutcome Delete(int id)
    {
        var instructor = Find(id);
        if (CourseTable.Query().Any(course => course.InstructorId == id) ||
            Store.Set<InstructorMonth>().Query().Any(month => month.InstructorId == id))
        {
            SetActive(id, false);
            return DeleteOutcome.Archived;
        }

        InstructorTable.Remove(instructor);
        Store.SaveChanges();
        return DeleteOutcome.Deleted;
    }
}
