using Microsoft.EntityFrameworkCore;
using MuzikKursu.Domain;
using MuzikKursu.Application;
namespace MuzikKursu.Infrastructure;

public sealed class MusicContext : DbContext
{
    public MusicContext(DbContextOptions<MusicContext> options):base(options) { }
    // SUNUM NOTU: Altı tabloya EF Core üzerinden erişim için DbSet'ler
    public DbSet<Student> Students=>Set<Student>();
    public DbSet<Instructor> Instructors=>Set<Instructor>();
    public DbSet<Course> Courses=>Set<Course>();
    public DbSet<Enrollment> Enrollments=>Set<Enrollment>();
    public DbSet<Payment> Payments=>Set<Payment>();
    public DbSet<InstructorMonth> InstructorMonths=>Set<InstructorMonth>();

    // SUNUM NOTU: Tablo adları, ilişkiler, zorunlu alanlar ve veritabanı kuralları
    protected override void OnModelCreating(ModelBuilder b)
    {
        // Person ve Entity sadece CLR'de ortak davranış sağlar; her somut sınıf kendi tablosudur.
        b.Entity<Student>().HasBaseType((Type?)null).ToTable("Students");
        b.Entity<Instructor>().HasBaseType((Type?)null).ToTable("Instructors");
        b.Entity<Course>().HasBaseType((Type?)null).ToTable("Courses",t=>{
            t.HasCheckConstraint("CK_Course_Fee","FeeCents >= 0");
            t.HasCheckConstraint("CK_Course_Capacity","Capacity > 0 AND Capacity <= 500");
        });
        b.Entity<Enrollment>().HasBaseType((Type?)null).ToTable("Enrollments",t=>
            t.HasCheckConstraint("CK_Enrollment_Fee","AgreedFeeCents >= 0"));
        b.Entity<Payment>().HasBaseType((Type?)null).ToTable("Payments",t=>
            t.HasCheckConstraint("CK_Payment_Amount","AmountCents > 0"));
        b.Entity<InstructorMonth>().HasBaseType((Type?)null).ToTable("InstructorMonths", t => {
            t.HasCheckConstraint("CK_InstructorMonth_Count", "PlannedLessons >= 0 AND PlannedLessons <= 1000 AND CompletedLessons >= 0 AND CompletedLessons <= PlannedLessons");
            t.HasCheckConstraint("CK_InstructorMonth_Rate", "RateCents >= 0");
        });
        b.Entity<InstructorMonth>().Ignore(x => x.ExpectedCents);
        b.Entity<InstructorMonth>().Ignore(x => x.DueCents);
        b.Entity<InstructorMonth>().HasOne<Instructor>().WithMany().HasForeignKey(x => x.InstructorId).OnDelete(DeleteBehavior.Restrict);
        // SUNUM NOTU: Aynı eğitmen ve ay için bir tane kayıt olması
        b.Entity<InstructorMonth>().HasIndex(x => new { x.InstructorId, x.Month }).IsUnique();
        b.Entity<Student>().Ignore(x=>x.FullName);
        b.Entity<Instructor>().Ignore(x=>x.FullName);
        b.Entity<Student>().Property(x=>x.FirstName).IsRequired().HasMaxLength(80);
        b.Entity<Student>().Property(x=>x.LastName).IsRequired().HasMaxLength(80);
        b.Entity<Instructor>().Property(x=>x.FirstName).IsRequired().HasMaxLength(80);
        b.Entity<Instructor>().Property(x=>x.LastName).IsRequired().HasMaxLength(80);
        b.Entity<Instructor>().Property(x=>x.Specialty).IsRequired().HasMaxLength(120);
        b.Entity<Course>().Property(x=>x.Name).IsRequired().HasMaxLength(120);
        // SUNUM NOTU: Foreign key ile kurs-eğitmen, kayıt-öğrenci/kurs ve ödeme-kayıt bağlantıları
        b.Entity<Course>().HasOne<Instructor>().WithMany().HasForeignKey(x=>x.InstructorId).OnDelete(DeleteBehavior.Restrict);
        b.Entity<Enrollment>().HasOne<Student>().WithMany().HasForeignKey(x=>x.StudentId).OnDelete(DeleteBehavior.Restrict);
        b.Entity<Enrollment>().HasOne<Course>().WithMany().HasForeignKey(x=>x.CourseId).OnDelete(DeleteBehavior.Restrict);
        b.Entity<Payment>().HasOne<Enrollment>().WithMany().HasForeignKey(x=>x.EnrollmentId).OnDelete(DeleteBehavior.Restrict);
        // SUNUM NOTU: Aynı öğrenci ve kurs için ikinci aktif kaydı engelleyen indeks
        b.Entity<Enrollment>().HasIndex(x=>new{x.StudentId,x.CourseId}).IsUnique().HasFilter("Status = 0");
        b.Entity<Payment>().HasIndex(x=>x.EnrollmentId);
        b.Entity<Student>().HasIndex(x=>new{x.LastName,x.FirstName});
    }
}
// SUNUM NOTU: EF Core üzerinden ortak tablo ekleme, arama ve silme kodları
public sealed class EfRepository<T>(MusicContext db):IRepository<T> where T:Entity
{
    public IQueryable<T> Query()=>db.Set<T>();
    public T? Find(int id)=>db.Set<T>().Find(id);
    public void Add(T entity)=>db.Set<T>().Add(entity);
    public void Remove(T entity)=>db.Set<T>().Remove(entity);
}
public sealed class EfStore(MusicContext db):IStore
{
    public IRepository<T> Set<T>() where T:Entity=>new EfRepository<T>(db);
    // SUNUM NOTU: SaveChanges ile SQLite'a yazma, hata varsa uyarıya dönüştürme
    public int SaveChanges()
    {
        try { return db.SaveChanges(); }
        catch(DbUpdateException ex) { db.ChangeTracker.Clear(); throw new DomainException("Veritabanı kaydı tamamlanamadı. İlişkileri ve girişleri kontrol edin. "+ex.GetBaseException().Message); }
    }
    // SUNUM NOTU: Transaction: işlemler birlikte tamamlanır, hata olursa geri alınır
    public T InTransaction<T>(Func<T> action)
    {
        using var transaction=db.Database.BeginTransaction();
        try { var result=action(); transaction.Commit(); return result; }
        catch { transaction.Rollback(); db.ChangeTracker.Clear(); throw; }
    }
    public void Dispose()=>db.Dispose();
}
public sealed class StoreFactory
{
    public string DatabasePath { get; }
    public StoreFactory(string? path=null)
    {
        // SUNUM NOTU: Verilerin tutulduğu LocalAppData/MuzikKursuOtomasyonu/music.db dosyası
        DatabasePath=path??Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),"MuzikKursuOtomasyonu","music.db");
    }
    private MusicContext Context()
    {
        Directory.CreateDirectory(Path.GetDirectoryName(Path.GetFullPath(DatabasePath))!);
        var cs=new Microsoft.Data.Sqlite.SqliteConnectionStringBuilder{DataSource=DatabasePath,ForeignKeys=true};
        // SUNUM NOTU: EF Core için SQLite bağlantısı, foreign key kontrolü açık
        var options=new DbContextOptionsBuilder<MusicContext>().UseSqlite(cs.ToString()).Options;
        return new MusicContext(options);
    }
    // SUNUM NOTU: Migration ile veritabanını ilk açılışta kurma ve güncelleme
    public void Initialize() { using var db=Context(); db.Database.Migrate(); }
    public IStore Open()=>new EfStore(Context());
}


