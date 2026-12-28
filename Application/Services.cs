using MuzikKursu.Domain;
using System.Globalization;
namespace MuzikKursu.Application;

public abstract class ServiceBase(IStore store)
{
    protected IStore Store {get;}=store;
    protected T Get<T>(int id,string label) where T:Entity =>
        Store.Set<T>().Find(id)??throw new DomainException($"{label} bulunamadı.");
    protected static bool Matches(string? value,string? search) =>
        string.IsNullOrWhiteSpace(search) || (value is not null &&
        CultureInfo.GetCultureInfo("tr-TR").CompareInfo.IndexOf(value,search.Trim(),CompareOptions.IgnoreCase|CompareOptions.IgnoreNonSpace)>=0);
}

public sealed class StudentService(IStore store):ServiceBase(store)
{
    public IReadOnlyList<Student> List(string? search=null,bool includeInactive=false) =>
        Store.Set<Student>().Query().Where(x=>includeInactive||x.IsActive).OrderBy(x=>x.LastName).ThenBy(x=>x.FirstName).ToList()
        .Where(x=>string.IsNullOrWhiteSpace(search)||Matches(x.FullName,search)||Matches(x.Phone,search)||Matches(x.Email,search)).ToList();
    public Student Find(int id)=>Get<Student>(id,"Öğrenci");
    public Student Add(PersonInput input)
    { var x=new Student(input.FirstName,input.LastName,input.Phone,input.Email); Store.Set<Student>().Add(x); Store.SaveChanges(); return x; }
    public void Update(int id,PersonInput input) { Find(id).Update(input.FirstName,input.LastName,input.Phone,input.Email); Store.SaveChanges(); }
    public void SetActive(int id,bool active)
    {
        var x=Find(id);
        if(!active && Store.Set<Enrollment>().Query().Any(e=>e.StudentId==id&&e.Status==EnrollmentStatus.Active))
            throw new DomainException("Aktif kurs kaydı bulunan öğrenci pasife alınamaz.");
        x.SetActive(active); Store.SaveChanges();
    }
    public DeleteOutcome Delete(int id)
    {
        var x=Find(id);
        if(Store.Set<Enrollment>().Query().Any(e=>e.StudentId==id)) { SetActive(id,false); return DeleteOutcome.Archived; }
        Store.Set<Student>().Remove(x); Store.SaveChanges(); return DeleteOutcome.Deleted;
    }
}
public sealed class InstructorService(IStore store):ServiceBase(store)
{
    public IReadOnlyList<Instructor> List(string? search=null,bool includeInactive=false)=>
        Store.Set<Instructor>().Query().Where(x=>includeInactive||x.IsActive).OrderBy(x=>x.LastName).ToList()
        .Where(x=>string.IsNullOrWhiteSpace(search)||Matches(x.FullName,search)||Matches(x.Specialty,search)).ToList();
    public Instructor Find(int id)=>Get<Instructor>(id,"Eğitmen");
    public Instructor Add(InstructorInput input)
    {var x=new Instructor(input.FirstName,input.LastName,input.Specialty,input.Phone,input.Email); Store.Set<Instructor>().Add(x); Store.SaveChanges(); return x;}
    public void Update(int id,InstructorInput input)
    {Find(id).Update(input.FirstName,input.LastName,input.Specialty,input.Phone,input.Email); Store.SaveChanges();}
    public void SetActive(int id,bool active)
    {
        if(!active&&Store.Set<Course>().Query().Any(c=>c.InstructorId==id&&c.IsActive))
            throw new DomainException("Aktif kursu bulunan eğitmen pasife alınamaz.");
        Find(id).SetActive(active); Store.SaveChanges();
    }
    public DeleteOutcome Delete(int id)
    {
        var x=Find(id);
        if(Store.Set<Course>().Query().Any(c=>c.InstructorId==id)) {SetActive(id,false);return DeleteOutcome.Archived;}
        Store.Set<Instructor>().Remove(x);Store.SaveChanges();return DeleteOutcome.Deleted;
    }
}
public sealed class CourseService(IStore store):ServiceBase(store)
{
    public IReadOnlyList<Course> List(string? search=null,bool includeInactive=false)=>
        Store.Set<Course>().Query().Where(x=>includeInactive||x.IsActive).OrderBy(x=>x.Name).ToList()
        .Where(x=>string.IsNullOrWhiteSpace(search)||Matches(x.Name,search)||Matches(x.Instrument.ToString(),search)).ToList();
    public Course Find(int id)=>Get<Course>(id,"Kurs");
    private void ValidateInstructor(int id)
    {if(!Get<Instructor>(id,"Eğitmen").IsActive) throw new DomainException("Pasif eğitmene kurs atanamaz.");}
    public Course Add(CourseInput i)
    {
        ValidateInstructor(i.InstructorId);
        var x=new Course(i.InstructorId,i.Name,i.Instrument,i.FeeCents,i.Capacity,i.StartDate,i.EndDate);
        Store.Set<Course>().Add(x);Store.SaveChanges();return x;
    }
    public void Update(int id,CourseInput i)
    {
        ValidateInstructor(i.InstructorId);
        var x=Find(id);
        var active=Store.Set<Enrollment>().Query().Count(e=>e.CourseId==id&&e.Status==EnrollmentStatus.Active);
        if(i.Capacity<active) throw new DomainException("Kapasite aktif kayıt sayısından az olamaz.");
        if(Store.Set<Enrollment>().Query().Any(e=>e.CourseId==id&&e.Status==EnrollmentStatus.Active&&e.EnrolledOn>i.EndDate))
            throw new DomainException("Kurs bitişi mevcut aktif kayıttan önce olamaz.");
        x.Update(i.InstructorId,i.Name,i.Instrument,i.FeeCents,i.Capacity,i.StartDate,i.EndDate);Store.SaveChanges();
    }
    public void SetActive(int id,bool active)
    {
        var x=Find(id);
        if(!active&&Store.Set<Enrollment>().Query().Any(e=>e.CourseId==id&&e.Status==EnrollmentStatus.Active))
            throw new DomainException("Aktif öğrencileri olan kurs kapatılamaz.");
        if(active)ValidateInstructor(x.InstructorId);
        x.SetActive(active);Store.SaveChanges();
    }
    public DeleteOutcome Delete(int id)
    {
        var x=Find(id);
        if(Store.Set<Enrollment>().Query().Any(e=>e.CourseId==id)){SetActive(id,false);return DeleteOutcome.Archived;}
        Store.Set<Course>().Remove(x);Store.SaveChanges();return DeleteOutcome.Deleted;
    }
}

public sealed class EnrollmentService(IStore store):ServiceBase(store)
{
    public IReadOnlyList<Enrollment> List(int? studentId=null,int? courseId=null,EnrollmentStatus? status=null)=>
        Store.Set<Enrollment>().Query().Where(e=>(studentId==null||e.StudentId==studentId)&&(courseId==null||e.CourseId==courseId)&&(status==null||e.Status==status))
        .OrderByDescending(e=>e.EnrolledOn).ThenByDescending(e=>e.Id).ToList();
    public Enrollment Find(int id)=>Get<Enrollment>(id,"Kayıt");
    private Course ValidateActive(int studentId,int courseId,DateOnly date,int? exceptId=null)
    {
        var s=Get<Student>(studentId,"Öğrenci");var c=Get<Course>(courseId,"Kurs");
        if(!s.IsActive||!c.IsActive)throw new DomainException("Öğrenci ve kurs aktif olmalıdır.");
        if(!Get<Instructor>(c.InstructorId,"Eğitmen").IsActive)throw new DomainException("Eğitmen aktif olmalıdır.");
        if(date>c.EndDate)throw new DomainException("Kurs bitişinden sonra kayıt yapılamaz.");
        var active=Store.Set<Enrollment>().Query().Where(e=>e.CourseId==courseId&&e.Status==EnrollmentStatus.Active&&(!exceptId.HasValue||e.Id!=exceptId.Value));
        if(active.Any(e=>e.StudentId==studentId))throw new DomainException("Öğrencinin bu kursta zaten aktif kaydı var.");
        if(active.Count()>=c.Capacity)throw new DomainException("Kurs kapasitesi dolu.");
        return c;
    }
    public Enrollment Enroll(int studentId,int courseId,DateOnly date)=>Store.InTransaction(()=>{
        var c=ValidateActive(studentId,courseId,date);
        var e=new Enrollment(studentId,courseId,date,c.FeeCents);
        Store.Set<Enrollment>().Add(e);Store.SaveChanges();return e;
    });
    public void UpdateDate(int id,DateOnly date)=>Store.InTransaction(()=>{
        var e=Find(id);
        if(date>Get<Course>(e.CourseId,"Kurs").EndDate)throw new DomainException("Kayıt tarihi kurs bitişinden sonra olamaz.");
        if(Store.Set<Payment>().Query().Any(p=>p.EnrollmentId==id&&!p.IsVoided&&p.PaidOn<date))
            throw new DomainException("Ödeme tarihinden sonraya kayıt tarihi alınamaz.");
        e.ChangeDate(date);Store.SaveChanges();return true;
    });
    public void ChangeStatus(int id,EnrollmentStatus status)=>Store.InTransaction(()=>{
        var e=Find(id);
        if(status==EnrollmentStatus.Active)ValidateActive(e.StudentId,e.CourseId,e.EnrolledOn,id);
        if(status==EnrollmentStatus.Cancelled && Store.Set<Payment>().Query().Any(p=>p.EnrollmentId==id&&!p.IsVoided))
            throw new DomainException("Geçerli ödeme bulunan kayıt iptal edilemez; önce ödeme iadesi/iptalini işleyin.");
        e.ChangeStatus(status);Store.SaveChanges();return true;
    });
    public DeleteOutcome Delete(int id)=>Store.InTransaction(()=>{
        var e=Find(id);var payments=Store.Set<Payment>().Query().Where(p=>p.EnrollmentId==id);
        if(payments.Any(p=>!p.IsVoided))throw new DomainException("Ödeme geçmişi bulunan kayıt silinemez. Önce ödemeyi işleyin.");
        if(payments.Any()){e.ChangeStatus(EnrollmentStatus.Cancelled);Store.SaveChanges();return DeleteOutcome.Archived;}
        Store.Set<Enrollment>().Remove(e);Store.SaveChanges();return DeleteOutcome.Deleted;
    });
}
public sealed class PaymentService(IStore store):ServiceBase(store)
{
    public IReadOnlyList<Payment> List(int? enrollmentId=null,bool includeVoided=false)=>
        Store.Set<Payment>().Query().Where(p=>(enrollmentId==null||p.EnrollmentId==enrollmentId)&&(includeVoided||!p.IsVoided))
        .OrderByDescending(p=>p.PaidOn).ThenByDescending(p=>p.Id).ToList();
    public Payment Find(int id)=>Get<Payment>(id,"Ödeme");
    private long Paid(int enrollmentId,int? except=null)=>
        Store.Set<Payment>().Query().Where(p=>p.EnrollmentId==enrollmentId&&!p.IsVoided&&(!except.HasValue||p.Id!=except.Value))
        .Select(p=>(long?)p.AmountCents).Sum()??0;
    private void Validate(Enrollment e,PaymentInput input,int? except=null)
    {
        if(e.Status==EnrollmentStatus.Cancelled)throw new DomainException("İptal edilmiş kayda ödeme alınamaz.");
        Guard.Money(input.AmountCents,"Ödeme");
        if(input.PaidOn<e.EnrolledOn)throw new DomainException("Ödeme tarihi kayıt tarihinden önce olamaz.");
        var remaining=e.AgreedFeeCents-Paid(e.Id,except);
        if(input.AmountCents>remaining)throw new DomainException("Ödeme kalan borcu aşamaz.");
    }
    public EnrollmentBalance Balance(int enrollmentId)
    {
        var e=Get<Enrollment>(enrollmentId,"Kayıt");var paid=Paid(enrollmentId);
        return new(e.Id,e.AgreedFeeCents,paid,e.Status==EnrollmentStatus.Cancelled?0:e.AgreedFeeCents-paid);
    }
    public Payment Add(int enrollmentId,PaymentInput input)=>Store.InTransaction(()=>{
        var e=Get<Enrollment>(enrollmentId,"Kayıt");Validate(e,input);
        var p=new Payment(enrollmentId,input.AmountCents,input.PaidOn,input.Method,input.Note);
        Store.Set<Payment>().Add(p);Store.SaveChanges();return p;
    });
    public void Update(int id,PaymentInput input)=>Store.InTransaction(()=>{
        var p=Find(id);if(p.IsVoided)throw new DomainException("İptal edilmiş ödeme değiştirilemez.");
        Validate(Get<Enrollment>(p.EnrollmentId,"Kayıt"),input,p.Id);
        p.Update(input.AmountCents,input.PaidOn,input.Method,input.Note);Store.SaveChanges();return true;
    });
    // Silme fiziksel değildir: finansal işlemin geçmişi korunur.
    public void Delete(int id)=>Store.InTransaction(()=>{Find(id).Void();Store.SaveChanges();return true;});
}
public sealed class DashboardService(IStore store):ServiceBase(store)
{
    public DashboardSummary GetSummary()
    {
        var students=Store.Set<Student>().Query().Count(x=>x.IsActive);
        var courses=Store.Set<Course>().Query().Count(x=>x.IsActive);
        var rows=Store.Set<Enrollment>().Query().Where(e=>e.Status!=EnrollmentStatus.Cancelled).ToList();
        var payments=Store.Set<Payment>().Query().Where(p=>!p.IsVoided).ToList();
        var total=payments.Sum(p=>p.AmountCents);
        var map=payments.GroupBy(p=>p.EnrollmentId).ToDictionary(g=>g.Key,g=>g.Sum(p=>p.AmountCents));
        var debt=rows.Sum(e=>Math.Max(0,e.AgreedFeeCents-map.GetValueOrDefault(e.Id)));
        return new(students,courses,rows.Count(e=>e.Status==EnrollmentStatus.Active),total,debt);
    }
}

