using MuzikKursu.Domain;
namespace MuzikKursu.Application;

public sealed class CourseService : ServiceBase
{
    public CourseService(IStore store) : base(store) { }

    public IReadOnlyList<Course> List(string? search = null, bool includeInactive = false)
    {
        var courses = CourseTable.Query().Where(course => includeInactive || course.IsActive)
            .OrderBy(course => course.Name).ToList();
        return courses.Where(course =>
            Matches(course.Name, search) || Matches(course.Instrument.ToString(), search)).ToList();
    }

    public Course Find(int id) => GetCourse(id);

    private void ValidateInstructor(int id)
    {
        if (!GetInstructor(id).IsActive)
            throw new DomainException("Pasif eğitmene kurs atanamaz.");
    }

    // SUNUM NOTU: Kurs açarken eğitmenin aktifliğini ve kurs girdilerini doğruluyorum; ardından kaydı kalıcılaştırıyorum.
    public Course Add(CourseInput i)
    {
        ValidateInstructor(i.InstructorId);
        var course = new Course(i.InstructorId, i.Name, i.Instrument, i.FeeCents, i.Capacity, i.StartDate, i.EndDate);
        CourseTable.Add(course);
        Store.SaveChanges();
        return course;
    }

    public void Update(int id, CourseInput i)
    {
        ValidateInstructor(i.InstructorId);
        var course = Find(id);
        var activeEnrollments = EnrollmentTable.Query()
            .Where(e => e.CourseId == id && e.Status == EnrollmentStatus.Active);
        if (i.Capacity < activeEnrollments.Count())
            throw new DomainException("Kapasite aktif kayıt sayısından az olamaz.");
        if (activeEnrollments.Any(e => e.EnrolledOn > i.EndDate))
            throw new DomainException("Kurs bitişi mevcut aktif kayıttan önce olamaz.");

        course.Update(i.InstructorId, i.Name, i.Instrument, i.FeeCents, i.Capacity, i.StartDate, i.EndDate);
        Store.SaveChanges();
    }

    public void SetActive(int id, bool active)
    {
        var course = Find(id);
        if (!active && EnrollmentTable.Query().Any(e => e.CourseId == id && e.Status == EnrollmentStatus.Active))
            throw new DomainException("Aktif öğrencileri olan kurs kapatılamaz.");
        if (active) ValidateInstructor(course.InstructorId);
        course.SetActive(active);
        Store.SaveChanges();
    }

    public DeleteOutcome Delete(int id)
    {
        var course = Find(id);
        if (EnrollmentTable.Query().Any(e => e.CourseId == id))
        {
            SetActive(id, false);
            return DeleteOutcome.Archived;
        }

        CourseTable.Remove(course);
        Store.SaveChanges();
        return DeleteOutcome.Deleted;
    }
}
