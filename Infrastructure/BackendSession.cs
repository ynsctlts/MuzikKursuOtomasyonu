using MuzikKursu.Application;
namespace MuzikKursu.Infrastructure;

/// <summary>Formlar her işlem için kısa ömürlü bir Session açabilir.</summary>

public sealed class BackendSession : IDisposable
{
    private readonly IStore store;
    public StudentService Students {get;}
    public InstructorService Instructors {get;}
    public CourseService Courses {get;}
    public EnrollmentService Enrollments {get;}
    public PaymentService Payments {get;}
    public DashboardService Dashboard {get;}
    public ReportQueryService Reports {get;}
    public BackendSession(StoreFactory factory)
    {
        store=factory.Open();
        Students=new(store);Instructors=new(store);Courses=new(store);
        Enrollments=new(store);Payments=new(store);Dashboard=new(store);Reports=new(store);
    }
    public void Dispose()=>store.Dispose();
}

