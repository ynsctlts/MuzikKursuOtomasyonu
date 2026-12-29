using System.ComponentModel.DataAnnotations;
using System.Text.RegularExpressions;
namespace MuzikKursu.Domain;

public sealed class DomainException(string message) : Exception(message);
// SUNUM NOTU: Ortak Id özelliğini abstract Entity sınıfına koyuyorum; tüm varlıklar bu kimliği miras alır.
public abstract class Entity { public int Id { get; private set; } }
public enum Instrument { Guitar, Piano, Violin, Drums, Voice }
public enum EnrollmentStatus { Active, Completed, Cancelled }
public enum PaymentMethod { Cash, Card, Transfer }

// SUNUM NOTU: Geçersiz metin, telefon, e-posta ve para tutarlarını tek yerde denetliyorum.
public static class Guard
{
    public static string Text(string? value, string label, int max = 120)
    {
        var s = value?.Trim() ?? "";
        if (s.Length == 0 || s.Length > max) throw new DomainException($"{label} 1-{max} karakter olmalıdır.");
        return s;
    }
    public static string? Optional(string? value, int max = 250)
    {
        var s = value?.Trim();
        if (string.IsNullOrEmpty(s)) return null;
        if (s.Length > max) throw new DomainException($"Metin en fazla {max} karakter olmalıdır.");
        return s;
    }
    public static string? Phone(string? value)
    {
        var s = Optional(value, 40);
        if (s is null) return null;
        if (!Regex.IsMatch(s, @"^[+0-9 ()-]+$") || s.Count(char.IsDigit) is < 7 or > 15)
            throw new DomainException("Telefon numarası geçersiz.");
        return s;
    }
    public static string? Email(string? value)
    {
        var s = Optional(value, 254);
        if (s is not null && !new EmailAddressAttribute().IsValid(s)) throw new DomainException("E-posta adresi geçersiz.");
        return s;
    }
    public static long Money(long cents, string label, bool allowZero = false)
    {
        // Ücret ve ödemeler kuruş cinsinden saklanır, floating-point kullanılmaz.
        if (cents < 0 || (!allowZero && cents == 0) || cents > 100_000_000_00L)
            throw new DomainException($"{label} geçerli bir tutar olmalıdır.");
        return cents;
    }
    public static void EnumValue<T>(T value) where T : struct, Enum
    { if (!Enum.IsDefined(value)) throw new DomainException("Geçersiz seçim."); }
}

// SUNUM NOTU: Person ortak kişi bilgilerini tutar. Student ve Instructor kalıtımla bunları yeniden yazmadan kullanır.
public abstract class Person : Entity
{
    public string FirstName { get; private set; } = "";
    public string LastName { get; private set; } = "";
    public string? Phone { get; private set; }
    public string? Email { get; private set; }
    public bool IsActive { get; private set; } = true;
    public string FullName => $"{FirstName} {LastName}";
    protected Person() { }
    // SUNUM NOTU: Özellikler private set ile korunur; değerleri doğrulayan bu metot üzerinden değiştiriyorum.
    protected void SetIdentity(string first, string last, string? phone, string? email)
    {
        var f = Guard.Text(first,"Ad",80); var l = Guard.Text(last,"Soyad",80);
        var p = Guard.Phone(phone); var e = Guard.Email(email);
        FirstName=f; LastName=l; Phone=p; Email=e;
    }
    public void SetActive(bool active) => IsActive=active;
}
// SUNUM NOTU: Student, Person'dan türetilir; kurucu ve Update kimlik doğrulamasını ortak metoda bırakır.
public sealed class Student : Person
{
    private Student() { }
    public Student(string first, string last, string? phone=null, string? email=null) => Update(first,last,phone,email);
    public void Update(string first,string last,string? phone,string? email) => SetIdentity(first,last,phone,email);
}
// SUNUM NOTU: Instructor da Person'dan türer ve fazladan uzmanlık bilgisi taşır.
public sealed class Instructor : Person
{
    public string Specialty { get; private set; } = "";
    private Instructor() { }
    public Instructor(string first,string last,string specialty,string? phone=null,string? email=null) => Update(first,last,specialty,phone,email);
    public void Update(string first,string last,string specialty,string? phone,string? email)
    {
        var s=Guard.Text(specialty,"Uzmanlık"); SetIdentity(first,last,phone,email); Specialty=s;
    }
}

public sealed class Course : Entity
{
    public int InstructorId { get; private set; }
    public string Name { get; private set; } = "";
    public Instrument Instrument { get; private set; }
    public long FeeCents { get; private set; }
    public int Capacity { get; private set; }
    public DateOnly StartDate { get; private set; }
    public DateOnly EndDate { get; private set; }
    public bool IsActive { get; private set; }=true;
    private Course() { }
    public Course(int instructorId,string name,Instrument instrument,long feeCents,int capacity,DateOnly start,DateOnly end)
        => Update(instructorId,name,instrument,feeCents,capacity,start,end);
    public void Update(int instructorId,string name,Instrument instrument,long feeCents,int capacity,DateOnly start,DateOnly end)
    {
        if(instructorId<=0) throw new DomainException("Eğitmen seçiniz.");
        var n=Guard.Text(name,"Kurs adı");
        Guard.EnumValue(instrument); Guard.Money(feeCents,"Kurs ücreti",true);
        if(capacity is <1 or >500) throw new DomainException("Kapasite 1-500 arasında olmalıdır.");
        if(end<start) throw new DomainException("Bitiş tarihi başlangıçtan önce olamaz.");
        InstructorId=instructorId; Name=n; Instrument=instrument; FeeCents=feeCents;
        Capacity=capacity; StartDate=start; EndDate=end;
    }
    public void SetActive(bool active)=>IsActive=active;
}
// SUNUM NOTU: Bu varlık öğrenci ve kurs arasındaki ilişkiyi, kayıt tarihini, anlaşılmış ücreti ve durumu saklar.
public sealed class Enrollment : Entity
{
    public int StudentId { get; private set; }
    public int CourseId { get; private set; }
    public DateOnly EnrolledOn { get; private set; }
    public long AgreedFeeCents { get; private set; }
    public EnrollmentStatus Status { get; private set; }=EnrollmentStatus.Active;
    private Enrollment() { }
    public Enrollment(int studentId,int courseId,DateOnly enrolledOn,long agreedFeeCents)
    {
        if(studentId<=0||courseId<=0) throw new DomainException("Öğrenci ve kurs seçiniz.");
        Guard.Money(agreedFeeCents,"Kayıt ücreti",true);
        StudentId=studentId; CourseId=courseId; EnrolledOn=enrolledOn; AgreedFeeCents=agreedFeeCents;
    }
    public void ChangeStatus(EnrollmentStatus status)
    { Guard.EnumValue(status); Status=status; }
    public void ChangeDate(DateOnly date)=>EnrolledOn=date;
}
public sealed class Payment : Entity
{
    public int EnrollmentId { get; private set; }
    public long AmountCents { get; private set; }
    public DateOnly PaidOn { get; private set; }
    public PaymentMethod Method { get; private set; }
    public string? Note { get; private set; }
    public bool IsVoided { get; private set; }
    private Payment() { }
    public Payment(int enrollmentId,long amountCents,DateOnly paidOn,PaymentMethod method,string? note=null)
    {
        if(enrollmentId<=0) throw new DomainException("Kayıt seçiniz.");
        EnrollmentId=enrollmentId; Update(amountCents,paidOn,method,note);
    }
    public void Update(long amountCents,DateOnly paidOn,PaymentMethod method,string? note)
    {
        Guard.Money(amountCents,"Ödeme"); Guard.EnumValue(method); var n=Guard.Optional(note);
        if(IsVoided) throw new DomainException("İptal edilmiş ödeme değiştirilemez.");
        AmountCents=amountCents; PaidOn=paidOn; Method=method; Note=n;
    }
    public void Void()=>IsVoided=true;
}

