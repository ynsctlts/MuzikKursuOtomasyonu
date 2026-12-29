using MuzikKursu.Domain;
namespace MuzikKursu.Application;

// SUNUM NOTU: Generic repository arayüzü her varlık için ortak sorgulama, bulma, ekleme ve silme sözleşmesini sağlar.
public interface IRepository<T> where T:Entity
{
    IQueryable<T> Query();
    T? Find(int id);
    void Add(T entity);
    void Remove(T entity);
}
// SUNUM NOTU: Servislerin doğrudan EF Core'a bağlı kalmaması için veri saklama ve işlem sözleşmesini kullanıyorum.
public interface IStore : IDisposable
{
    IRepository<T> Set<T>() where T:Entity;
    int SaveChanges();
    T InTransaction<T>(Func<T> action);
}

// SUNUM NOTU: DTO olarak yalnızca ekranın servise göndereceği verileri taşıyorum.
public record PersonInput(string FirstName,string LastName,string? Phone=null,string? Email=null);
public record InstructorInput(string FirstName,string LastName,string Specialty,string? Phone=null,string? Email=null);
public record CourseInput(int InstructorId,string Name,Instrument Instrument,long FeeCents,int Capacity,DateOnly StartDate,DateOnly EndDate);
public record PaymentInput(long AmountCents,DateOnly PaidOn,PaymentMethod Method,string? Note=null);
public record EnrollmentBalance(int EnrollmentId,long AgreedFeeCents,long PaidCents,long RemainingCents);
public record DashboardSummary(int ActiveStudents,int ActiveCourses,int ActiveEnrollments,long TotalCollectedCents,long OutstandingCents);
public record RecommendationInput(string Goal,string Style,float ExperienceYears,float HoursPerWeek);
public record Recommendation(Instrument Instrument,string Explanation);
public interface IRecommendationService { Recommendation Recommend(RecommendationInput input); }

public enum DeleteOutcome { Deleted, Archived }
// SUNUM NOTU: Parayı decimal TL'den long kuruşa çeviriyorum. Böylece kayan nokta yuvarlama hatalarını önlüyorum.
public static class MoneyFormat
{
    public static decimal ToLira(long cents)=>cents/100m;
    public static long ToCents(decimal lira)
    {
        if(lira<0 || lira>100_000_000m || lira!=decimal.Round(lira,2))
            throw new DomainException("Tutar sıfırdan küçük olamaz ve en fazla iki ondalık içermelidir.");
        return checked((long)(lira*100m));
    }
}

