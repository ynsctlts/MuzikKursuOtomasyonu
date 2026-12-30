namespace MuzikKursu.Domain;

// Her eğitmenin her ay için tek ders ve ücret kaydı vardır.
public sealed class InstructorMonth : Entity
{
    public int InstructorId { get; private set; }
    public DateOnly Month { get; private set; }
    public int PlannedLessons { get; private set; }
    public int CompletedLessons { get; private set; }
    public long RateCents { get; private set; }
    // PLANLANAN TUTAR = PLANLANAN DERS SAYISI X DERS ÜCRETİ (KURUŞ)
    public long ExpectedCents => PlannedLessons * RateCents;
    // HAK EDİŞ = YAPILAN DERS SAYISI X DERS ÜCRETİ ÖDENDİ DEMEK DEĞİL
    public long DueCents => CompletedLessons * RateCents;

    private InstructorMonth() { }
    public InstructorMonth(int instructorId, DateOnly month, int planned, int completed, long rateCents)
    {
        if (instructorId <= 0) throw new DomainException("Eğitmen seçiniz.");
        InstructorId = instructorId;
        Month = new DateOnly(month.Year, month.Month, 1);
        Update(planned, completed, rateCents);
    }

    // DERS SAYISI 0-1000 YAPILAN DERS PLANI AŞAMAZ ÜCRET NEGATİF OLAMAZ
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
