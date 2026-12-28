using MuzikKursu.Domain;
using MuzikKursu.Application;
using MuzikKursu.Infrastructure;
using MuzikKursu.AI;
using Microsoft.EntityFrameworkCore;

Console.OutputEncoding=System.Text.Encoding.UTF8;
// Ayrı süreçlerde yazma ve yeniden okuma testi. Yalnız testin kendisine ait geçici DB kullanılır.
if(args.Length==2 && args[0] is "--persist-write" or "--persist-read")
{
    var dbPath=Path.GetFullPath(args[1]);
    var temp=Path.GetFullPath(Path.GetTempPath()).TrimEnd(Path.DirectorySeparatorChar)+Path.DirectorySeparatorChar;
    if(!dbPath.StartsWith(temp,StringComparison.OrdinalIgnoreCase)||!Path.GetFileName(dbPath).StartsWith("MuzikKursuPersist-",StringComparison.Ordinal)||!dbPath.EndsWith(".db"))
        throw new InvalidOperationException("Sadece özel geçici test veritabanı kullanılabilir.");
    var factory=new StoreFactory(dbPath);
    if(args[0]=="--persist-write")
    {
        if(File.Exists(dbPath))throw new InvalidOperationException("Test DB zaten var.");
        factory.Initialize();
        using var session=new BackendSession(factory);
        var t=session.Instructors.Add(new("Demo","Eğitmen","Gitar"));
        var st=session.Students.Add(new("Demo","Öğrenci"));
        var d=new DateOnly(2026,12,28);
        var c=session.Courses.Add(new(t.Id,"Gitar",Instrument.Guitar,150000,5,d,d.AddMonths(1)));
        var e=session.Enrollments.Enroll(st.Id,c.Id,d);
        session.Payments.Add(e.Id,new(50000,d,PaymentMethod.Cash));
        Console.WriteLine($"PERSIST WRITE: kayıt={e.Id}, kalan={MoneyFormat.ToLira(session.Payments.Balance(e.Id).RemainingCents)} TL");
    }
    else
    {
        if(!File.Exists(dbPath))throw new InvalidOperationException("Test DB bulunamadı.");
        using var session=new BackendSession(factory);
        var row=session.Reports.Enrollments().Single();
        var b=session.Payments.Balance(row.Id);
        if(b.AgreedFeeCents!=150000||b.PaidCents!=50000||b.RemainingCents!=100000)throw new Exception("Ayrı süreç kalıcılık testi başarısız.");
        Console.WriteLine($"PERSIST READ: kayıt={row.Id}, kalan={MoneyFormat.ToLira(b.RemainingCents)} TL");
    }
    return 0;
}

var path=Path.Combine(Path.GetTempPath(),"MuzikKursuTest-"+Guid.NewGuid().ToString("N")+".db");
var f=new StoreFactory(path);
int passed=0,failed=0;
void Check(bool condition,string message) {if(!condition)throw new Exception(message);}
void Test(string name,Action act)
{
    try {act();Console.WriteLine("PASS "+name);passed++;}
    catch(Exception ex){Console.WriteLine("FAIL "+name+" | "+ex.GetType().Name+": "+ex.Message);failed++;}
}
void Reject(Action action) {try{action();}catch(DomainException){return;}throw new Exception("Beklenen DomainException oluşmadı.");}
int student=0,other=0,instructor=0,course=0,enrollment=0,payment=0;
var today=new DateOnly(2026,12,28);
try
{
    Test("SQLite şema oluşturma ve 6 tablo",()=>{
        f.Initialize();
        using var db=new Microsoft.Data.Sqlite.SqliteConnection($"Data Source={path}");
        db.Open();using var cmd=db.CreateCommand();
        cmd.CommandText="SELECT COUNT(*) FROM sqlite_master WHERE type='table' AND name IN ('Students','Instructors','Courses','Enrollments','Payments','InstructorMonths')";
        Check(Convert.ToInt32(cmd.ExecuteScalar())==6,"Altı tablo oluşmadı.");
    });
    using(var s=f.Open())
    {
        var students=new StudentService(s);var teachers=new InstructorService(s);
        var courses=new CourseService(s);var enrollments=new EnrollmentService(s);
        var payments=new PaymentService(s);var dashboard=new DashboardService(s);
        Test("Eğitmen ekle, düzenle, ara",()=>{
            var t=teachers.Add(new("Demo","Eğitmen","Gitar","05000000001","demo@example.invalid"));
            instructor=t.Id;teachers.Update(instructor,new("Demo","Eğitmen","Gitar ve Piyano"));
            Check(teachers.List("piyano").Single().Id==instructor,"Eğitmen araması");
        });
        Test("Öğrenci ekle ve listele",()=>{
            student=students.Add(new("Demo","Öğrenci","05000000002")).Id;
            other=students.Add(new("İkinci","Deneme")).Id;
            Check(students.List().Count==2,"Öğrenci sayısı");
        });
        Test("Öğrenci düzenle ve Türkçe arama",()=>{
            students.Update(student,new("Çağrı","Örnek","05000000003","demo2@example.invalid"));
            Check(students.List("çağrı").Single().Id==student,"Arama başarısız");
        });
        Test("Boş ad, geçersiz telefon, e-posta reddi",()=>{
            Reject(()=>students.Add(new("","Örnek")));
            Reject(()=>students.Add(new("A","B","abc")));
            Reject(()=>students.Add(new("A","B",null,"yanlis")));
        });
        Test("Bağımsız öğrenci silme",()=>{
            var id=students.Add(new("Sil","Deneme")).Id;
            Check(students.Delete(id)==DeleteOutcome.Deleted,"Silme");
            Check(students.List(includeInactive:true).All(x=>x.Id!=id),"Silinen öğrenci halen var");
        });
        Test("Kurs ekle, listele, arama",()=>{
            course=courses.Add(new(instructor,"Gitar Başlangıç",Instrument.Guitar,150000,1,today,today.AddMonths(2))).Id;
            Check(courses.List("gitar").Single().FeeCents==150000,"Kurs ücreti");
        });
        Test("Negatif fiyat, kapasite ve ters tarih reddi",()=>{
            Reject(()=>courses.Add(new(instructor,"X",Instrument.Guitar,-1,2,today,today.AddDays(1))));
            Reject(()=>courses.Add(new(instructor,"X",Instrument.Guitar,1,0,today,today.AddDays(1))));
            Reject(()=>courses.Add(new(instructor,"X",Instrument.Guitar,1,2,today,today.AddDays(-1))));
        });
        Test("Geçersiz eğitmen reddi",()=>Reject(()=>courses.Add(new(99999,"X",Instrument.Piano,0,2,today,today))));
        Test("Kursa kayıt ve ücret anlık görüntüsü",()=>{
            enrollment=enrollments.Enroll(student,course,today).Id;
            Check(enrollments.Find(enrollment).AgreedFeeCents==150000,"Kayıt ücreti");
        });
        Test("Çift aktif kayıt reddi",()=>Reject(()=>enrollments.Enroll(student,course,today)));
        Test("Kapasite dolu kayıt reddi",()=>Reject(()=>enrollments.Enroll(other,course,today)));
        Test("Aktif öğrenciyi/kursu/eğitmeni pasifleştirme reddi",()=>{
            Reject(()=>students.SetActive(student,false));Reject(()=>courses.SetActive(course,false));Reject(()=>teachers.SetActive(instructor,false));
        });
        Test("Kurs fiyatı değişince eski kayıt ücreti korunur",()=>{
            courses.Update(course,new(instructor,"Gitar Başlangıç",Instrument.Guitar,220000,2,today,today.AddMonths(2)));
            Check(enrollments.Find(enrollment).AgreedFeeCents==150000,"Eski ücret değişti");
        });
        Test("Ödeme: 1500 TL - 500 TL = 1000 TL",()=>{
            payment=payments.Add(enrollment,new(50000,today,PaymentMethod.Cash,"Demo")).Id;
            var balance=payments.Balance(enrollment);
            Check(balance.PaidCents==50000&&balance.RemainingCents==100000,"Bakiye yanlış");
            Console.WriteLine("DEMO: Anlaşılan "+MoneyFormat.ToLira(balance.AgreedFeeCents)+" TL; ödeme "+MoneyFormat.ToLira(balance.PaidCents)+" TL; kalan "+MoneyFormat.ToLira(balance.RemainingCents)+" TL");
        });
        Test("Aşırı ödeme, sıfır ve negatif ödeme reddi",()=>{
            Reject(()=>payments.Add(enrollment,new(100001,today,PaymentMethod.Cash)));
            Reject(()=>payments.Add(enrollment,new(0,today,PaymentMethod.Cash)));
            Reject(()=>payments.Add(enrollment,new(-100,today,PaymentMethod.Card)));
        });
        Test("Ödeme tarihinden sonraya kayıt değişikliği reddi",()=>Reject(()=>enrollments.UpdateDate(enrollment,today.AddDays(1))));
        Test("Ödeme düzeltme ve bakiye",()=>{
            payments.Update(payment,new(40000,today,PaymentMethod.Card));
            Check(payments.Balance(enrollment).RemainingCents==110000,"Düzeltme hatası");
            payments.Update(payment,new(50000,today,PaymentMethod.Cash));
            Check(payments.Balance(enrollment).RemainingCents==100000,"Düzeltme geri alınamadı");
        });
        Test("Ödeme geçmişli kayıt iptal/silme reddi",()=>{
            Reject(()=>enrollments.ChangeStatus(enrollment,EnrollmentStatus.Cancelled));
            Reject(()=>enrollments.Delete(enrollment));
        });
        Test("Dashboard toplamları",()=>{
            var d=dashboard.GetSummary();
            Check(d.ActiveStudents==2&&d.ActiveCourses==1&&d.ActiveEnrollments==1&&d.TotalCollectedCents==50000&&d.OutstandingCents==100000,"Toplamlar yanlış");
        });
        Test("Rapor satırları, öğrenci ekstresi ve tarih filtresi",()=>{
            var reports=new ReportQueryService(s);
            var c=reports.Courses().Single();
            Check(c.Instructor=="Demo Eğitmen"&&c.Enrolled==1&&c.Vacant==1,"Kurs raporu");
            var e=reports.Enrollments().Single();
            Check(e.Student=="Çağrı Örnek"&&e.RemainingCents==100000,"Kayıt raporu");
            var p=reports.Payments(today,today).Single();
            Check(p.AmountCents==50000&&p.Student=="Çağrı Örnek","Ödeme raporu");
            var st=reports.Statement(student);
            Check(st.PaidCents==50000&&st.RemainingCents==100000,"Ekstre");
            Check(reports.Payments(today.AddDays(1),today.AddDays(2)).Count==0,"Tarih filtresi");
            Reject(()=>reports.Payments(today.AddDays(1),today));
        });

        Test("Sonraki kayıt yeni kurs ücretini alır, iptal ve silme",()=>{
            var id=enrollments.Enroll(other,course,today).Id;
            Check(enrollments.Find(id).AgreedFeeCents==220000,"Yeni ücret yansımadı");
            enrollments.ChangeStatus(id,EnrollmentStatus.Cancelled);Check(payments.Balance(id).RemainingCents==0,"İptal borcu");
            Check(enrollments.Delete(id)==DeleteOutcome.Deleted,"Ödemesiz kayıt silme");
        });
    }
    // Yeni DbContext ve yeni SQLite bağlantısından okuma: veriler kalıcıdır.
    Test("Bağlantıyı kapat/aç ve kalıcı kayıt/ödeme",()=>{
        using var s=f.Open();
        var e=new EnrollmentService(s).Find(enrollment);
        var p=new PaymentService(s).Balance(enrollment);
        Check(e.AgreedFeeCents==150000&&p.PaidCents==50000&&p.RemainingCents==100000,"Kalıcılık başarısız");
    });
    using(var s=f.Open())
    {
        var students=new StudentService(s);var teachers=new InstructorService(s);var courses=new CourseService(s);
        var enrollments=new EnrollmentService(s);var payments=new PaymentService(s);
        Test("Ödeme iptalinde kayıt korunur, borç geri gelir",()=>{
            payments.Delete(payment);
            Check(payments.Find(payment).IsVoided&&payments.Balance(enrollment).RemainingCents==150000,"Ödeme iptali");
            Reject(()=>payments.Update(payment,new(100,today,PaymentMethod.Card)));
        });
        Test("İptal edilmiş finansal geçmiş korunur",()=>{
            Check(enrollments.Delete(enrollment)==DeleteOutcome.Archived,"Kayıt arşivlenmedi");
            Check(enrollments.Find(enrollment).Status==EnrollmentStatus.Cancelled,"Kayıt durumu");
            Check(payments.Balance(enrollment).RemainingCents==0,"İptal borcu");
        });
        Test("Öğrenci/kurs/eğitmen ilişkili veriler arşivlenir",()=>{
            Check(students.Delete(student)==DeleteOutcome.Archived,"Öğrenci arşiv");
            Check(courses.Delete(course)==DeleteOutcome.Archived,"Kurs arşiv");
            Check(teachers.Delete(instructor)==DeleteOutcome.Archived,"Eğitmen arşiv");
            Check(!students.Find(student).IsActive&&!courses.Find(course).IsActive&&!teachers.Find(instructor).IsActive,"Pasif durumlar");
        });
        Test("Pasif öğrencinin kaydı reddedilir",()=>Reject(()=>enrollments.Enroll(student,course,today)));
        Test("Bağımsız kurs ve eğitmen fiziksel silme",()=>{
            var t=teachers.Add(new("Geçici","Eğitmen","Piyano"));
            var c=courses.Add(new(t.Id,"Geçici Piyano",Instrument.Piano,10000,5,today,today.AddDays(5)));
            Check(courses.Delete(c.Id)==DeleteOutcome.Deleted,"Kurs silme");
            Check(teachers.Delete(t.Id)==DeleteOutcome.Deleted,"Eğitmen silme");
        });
    }
    Test("Aylık eğitmen planı ve hak ediş hesabı",()=>{
        using var session = new BackendSession(f);
        session.InstructorMonths.Save(instructor, today, 20, 12, 30000);
        var plan = session.InstructorMonths.Find(instructor, today)!;
        Check(plan.PlannedLessons == 20 && plan.ExpectedCents == 600000 &&
            plan.DueCents == 360000, "Aylık ücret hesabı");
        session.InstructorMonths.Save(instructor, today.AddDays(-10), 20, 15, 30000);
        Check(session.InstructorMonths.List(today).Count == 1 &&
            session.InstructorMonths.Find(instructor, today)!.DueCents == 450000, "Aynı ay güncelleme");
        session.InstructorMonths.Save(instructor, today.AddMonths(1), 10, 0, 35000);
        Check(session.InstructorMonths.Find(instructor, today)!.RateCents == 30000 &&
            session.InstructorMonths.Find(instructor, today.AddMonths(1))!.ExpectedCents == 350000, "Aylar birbirinden bağımsız");
        Reject(()=>session.InstructorMonths.Save(instructor, today, 10, 11, 30000));
        Reject(()=>session.InstructorMonths.Save(instructor, today, 10, 1, -100));
        Reject(()=>session.InstructorMonths.Save(999999, today, 10, 1, 30000));
    });
    Test("Aylık ders geçmişi kalıcıdır ve eğitmen silinmez",()=>{
        using var session = new BackendSession(f);
        Check(session.InstructorMonths.Find(instructor, today)!.DueCents == 450000, "Kalıcılık");
        var teacher = session.Instructors.Add(new("Aylık","Geçmiş","Piyano"));
        session.InstructorMonths.Save(teacher.Id, today, 5, 5, 10000);
        Check(session.Instructors.Delete(teacher.Id) == DeleteOutcome.Archived, "Ders geçmişi korunmalı");
        Check(session.InstructorMonths.Find(teacher.Id, today)!.DueCents == 50000, "Geçmiş silindi");
    });
    Test("ML.NET yerel eğitimi ve gerçek tahmin",()=>{
        IRecommendationService ml=new MlCourseRecommendationService();
        var m=(MlCourseRecommendationService)ml;
        var a=ml.Recommend(new("SarkiEsligi","Rock",0,3));
        var b=ml.Recommend(new("Vokal","Pop",1,4));
        Check(m.TrainingExampleCount==40&&m.EvaluationExampleCount==10,"Örnek sayısı");
        Check(double.IsFinite(m.DemoMicroAccuracy)&&m.DemoMicroAccuracy>=0&&m.DemoMicroAccuracy<=1,"Metrik");
        Check(Enum.IsDefined(a.Instrument)&&Enum.IsDefined(b.Instrument),"Tahmin geçersiz");
        Check(a.Instrument==Instrument.Guitar&&b.Instrument==Instrument.Voice,"Beklenen demo tahminleri gerçekleşmedi");
        Console.WriteLine($"AI: {a.Instrument}, {b.Instrument}; sentetik holdout MicroAccuracy={m.DemoMicroAccuracy:P0}, MacroAccuracy={m.DemoMacroAccuracy:P0}");
        Reject(()=>ml.Recommend(new("yanlis","Rock",0,3)));
    });
    Test("Para birimi kesir doğrulaması",()=>{
        Check(MoneyFormat.ToCents(1500.25m)==150025&&MoneyFormat.ToLira(150025)==1500.25m,"Para dönüşümü");
        Reject(()=>MoneyFormat.ToCents(1.001m));
    });
}
finally
{
    Microsoft.Data.Sqlite.SqliteConnection.ClearAllPools();
    foreach(var suffix in new[]{"","-wal","-shm","-journal"}){try{File.Delete(path+suffix);}catch(IOException){}}
}
Console.WriteLine($"RESULT: {passed} başarılı, {failed} başarısız.");
return failed==0?0:1;



