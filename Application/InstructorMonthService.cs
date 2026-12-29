using MuzikKursu.Domain;

namespace MuzikKursu.Application;

public sealed class InstructorMonthService : ServiceBase
{
    public InstructorMonthService(IStore store) : base(store) { }
    private IRepository<InstructorMonth> MonthTable => Store.Set<InstructorMonth>();

    public IReadOnlyList<InstructorMonth> List(DateOnly date)
    {
        var month = new DateOnly(date.Year, date.Month, 1);
        return MonthTable.Query().Where(x => x.Month == month).ToList();
    }

    public InstructorMonth? Find(int instructorId, DateOnly date)
    {
        var month = new DateOnly(date.Year, date.Month, 1);
        return MonthTable.Query().SingleOrDefault(x => x.InstructorId == instructorId && x.Month == month);
    }

    // SUNUM NOTU: Eğitmen ve ayı buluyorum; kayıt yoksa oluşturuyorum, varsa güncelliyorum. Her eğitmenin ay başına tek kaydı var.
    public void Save(int instructorId, DateOnly date, int planned, int completed, long rateCents)
    {
        GetInstructor(instructorId);
        var existing = Find(instructorId, date);
        if (existing == null)
            MonthTable.Add(new InstructorMonth(instructorId, date, planned, completed, rateCents));
        else
            existing.Update(planned, completed, rateCents);
        Store.SaveChanges();
    }
}
