namespace MuzikKursu.Domain;

// Her eğitmenin her ay için tek ders ve ücret kaydı vardır.
public sealed class InstructorMonth : Entity
{
    public int InstructorId { get; private set; }
    public DateOnly Month { get; private set; }
    public int PlannedLessons { get; private set; }
    public int CompletedLessons { get; private set; }
    public long RateCents { get; private set; }
    // SUNUM NOTU: Planlanan tutar = planlanan ders sayısı x ders ücreti (kuruş)
    public long ExpectedCents => PlannedLessons * RateCents;
    // SUNUM NOTU: Hak ediş = yapılan ders sayısı x ders ücreti. Ödendi demek değil
    public long DueCents => CompletedLessons * RateCents;

    private InstructorMonth() { }
    public InstructorMonth(int instructorId, DateOnly month, int planned, int completed, long rateCents)
    {
        if (instructorId <= 0) throw new DomainException("Eğitmen seçiniz.");
        InstructorId = instructorId;
        Month = new DateOnly(month.Year, month.Month, 1);
        Update(planned, completed, rateCents);
    }

    // SUNUM NOTU: Ders sayısı 0-1000, yapılan ders planı aşamaz, ücret negatif olamaz
    public void Update(int planned, int completed, long rateCents)
    {
        if (planned < 0 || planned > 1000 || completed < 0 || completed > planned)
            throw new DomainException("Ders sayıları 0-1000 arasında olmalı; yapılan ders planı aşamaz.");
        Guard.Money(rateCents, "Ders başı ücret", true);
        PlannedLessons = planned;
        CompletedLessons = completed;
        RateCents = rateCents;
    }
}
