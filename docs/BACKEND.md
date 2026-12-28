# Backend tasarımı ve arayüz bağlantısı

## Kodları nereden okumalıyım?

Her işlem artık kendi dosyasında (Application/StudentService.cs, InstructorService.cs,
CourseService.cs, EnrollmentService.cs, PaymentService.cs, DashboardService.cs ve
ReportQueryService.cs). ServiceBase.cs ortak tablo erişimini ve Türkçe aramayı içerir.
Örneğin StudentTable, generic repository'yi öğrenci tablosuna bağlar. Metotlar açık
değişken isimleri ve sıralı kontrol adımlarıyla yazılmıştır. UI sözleşmeleri ve SQLite şeması
değişmemiştir. AI modeli değiştirilmemiştir.
## Veritabanı sözlüğü

| Tablo | Ana alanlar | İlişkiler |
|---|---|---|
| Students | Id, FirstName, LastName, Phone, Email, IsActive | Kayıtların öğrenci FK'sı |
| Instructors | Id, ad, soyad, uzmanlık, telefon, e-posta, aktiflik | Courses.InstructorId |
| Courses | Id, InstructorId, Name, Instrument, FeeCents, Capacity, StartDate, EndDate, IsActive | Eğitmen FK |
| Enrollments | Id, StudentId, CourseId, EnrolledOn, AgreedFeeCents, Status | Öğrenci ve kurs FK |
| Payments | Id, EnrollmentId, AmountCents, PaidOn, Method, Note, IsVoided | Kayıt FK |

İlişkilerde Restrict silme kuralı, yinelenen aktif öğrenci-kurs kaydına karşı filtreli benzersiz indeks, miktar ve kapasite kontrol kısıtları bulunur. Para alanları kuruş cinsinden Int64 saklanır. MoneyFormat.ToCents ve ToLira kullanılır. İlk migration Infrastructure/Migrations içinde; ileride schema değişikliği migration ile sürümlenir.

## OOP / UML

~~~mermaid
classDiagram
    Entity <|-- Person
    Entity <|-- Course
    Entity <|-- Enrollment
    Entity <|-- Payment
    Person <|-- Student
    Person <|-- Instructor
    IRepository~T~ <|.. EfRepository~T~
    IStore <|.. EfStore
    IRecommendationService <|.. MlCourseRecommendationService
    ServiceBase <|-- StudentService
    ServiceBase <|-- InstructorService
    ServiceBase <|-- CourseService
    ServiceBase <|-- EnrollmentService
    ServiceBase <|-- PaymentService
    ServiceBase <|-- DashboardService
    ServiceBase <|-- ReportQueryService
~~~

- Kapsülleme: varlık özellikleri private set ve anlamlı Update / ChangeStatus metotlarıyla değişir.
- Kalıtım: Entity ortak Id, Person ortak kimlik nitelikleri; somut öğrenci/eğitmen SQLite'da ayrı tablo.
- Interface/çok biçimlilik: servisler IStore ve IRepository<T> ile soyut veri erişimi kullanır; AI IRecommendationService sözleşmesiyle değiştirilebilir.
- Generic koleksiyonlar: List, IReadOnlyList, Dictionary ve generic repository.
- Girdi doğrulama: DomainException; servisler geçersiz durumları reddeder. UI bu hataları Türkçe mesaj kutusunda göstermeli; beklenmeyen hataları güvenli biçimde yakalamalı.
- Transactions: kayıt kapasitesi/çift kayıt, ödeme/ödeme düzeltme ve iptal gibi işlemler atomik SQLite transaction içinde yapılır.

## Backend'i kullanma

Uygulama başlangıcında bir kez:

~~~csharp
using MuzikKursu.Infrastructure;
var factory = new StoreFactory();
factory.Initialize();
~~~

Her buton veya ekran işlemi için kısa ömürlü oturum (aynı DbContext'i tüm uygulamada/iş parçacıklarında paylaşmayın):

~~~csharp
using var backend = new BackendSession(factory);
var data = backend.Students.List("Çağrı");
var dashboard = backend.Dashboard.GetSummary();
var courseGrid = backend.Reports.Courses();
var enrollmentGrid = backend.Reports.Enrollments();
var paymentGrid = backend.Reports.Payments();
~~~

Ödeme tutarını decimal olarak UI'dan alın ve MoneyFormat.ToCents ile kuruşa çevirin. Grid'de para alanını MoneyFormat.ToLira ile TL gösterin. Örnek kayıt ve tahsilat:

~~~csharp
using var backend = new BackendSession(factory);
var registration = backend.Enrollments.Enroll(studentId, courseId, DateOnly.FromDateTime(DateTime.Today));
var receipt = backend.Payments.Add(registration.Id, new PaymentInput(
    MoneyFormat.ToCents(500m), DateOnly.FromDateTime(DateTime.Today), PaymentMethod.Cash));
var balance = backend.Payments.Balance(registration.Id);
~~~

Öğrenci/eğitmen/kurs/satış kaydı ve ödeme listeleri, Find/Add/Update/Delete servisleri ile yönetilir. Finans geçmişi korunur: ödemeyi silme mantıksal iptaldir; geçmişi olan kayıt iptal/arşiv olur. Gerçek para transferi veya iade yapılmaz; yalnız yerel kayıt tutulur.

### Ekran sözleşmeleri

- Öğrenciler: Students.List/Find/Add/Update/Delete/SetActive
- Eğitmenler: Instructors.List/Find/Add/Update/Delete/SetActive
- Kurslar: Courses.List/Find/Add/Update/Delete/SetActive, Reports.Courses
- Kayıtlar: Enrollments.List/Enroll/UpdateDate/ChangeStatus/Delete, Reports.Enrollments
- Ödemeler: Payments.List/Add/Update/Delete/Balance, Reports.Payments
- Dashboard: Dashboard.GetSummary
- Öğrenci ekstresi/raporu: Reports.Statement, Reports.Payments(from,to)
- AI: bir kez MlCourseRecommendationService örneği oluştur; Recommend(RecommendationInput) çağır. Goals/Styles seçenekleri için UI'da Türkçe görüntü etiketi ve model anahtarı ayrımı yap. Uygun açık kurs yoksa kullanıcıya öneri türünün mevcut olmadığını söyle.

### AI detayı

40 sentetik eğitim örneği, 10 ayrı sentetik değerlendirme örneği. Girdi: hedef, tarz, deneyim yılı, haftalık çalışma saati. One-hot encoding, normalizasyon ve SDCA Maximum Entropy çok sınıflı model kullanılır. Etiketler gitar, piyano, keman, davul ve vokaldir. Güvenilirlik gerçek dünyada değerlendirilmemiştir; %100 sentetik skor gerçek öğrenci tahmin doğruluğu değildir. Uygulamada modelin demo niteliği görünür olmalı.

## Sunum akışı (UI bağlandıktan sonra)

1. Kurgusal öğrenci ve eğitmen oluştur.
2. 1.500 TL gitar kursu, kapasite ve tarih gir.
3. Öğrenciyi kursa kaydet; ikinci aktif kayıt engelini göster.
4. 500 TL ödeme kaydet; 1.000 TL bakiye ve dashboard/ekstreyi göster.
5. Uygulamayı tamamen kapat-aç, aynı kayıt ve bakiyeyi kontrol et.
6. AI öneri formunda farklı hedefler gir ve modelin eğitim verisini açıkla.
7. GitHub commitlerini, ER/UML ve OOP kararlarını anlat.

## Sınırlamalar

Backend yerel, tek kullanıcılı okul projesi için tasarlanmıştır. DevExpress UI, PDF rapor görselleştirmesi, kimlik doğrulama, yetkilendirme, ticari veri güvenliği/yedekleme ve dağıtım henüz yapılmamıştır. PDF rapor opsiyoneldir; ayrı ücretli Reporting lisansı/izin doğrulanmadan eklenmez.

