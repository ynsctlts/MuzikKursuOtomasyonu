# Müzik Kursu Otomasyonu

Fırat Üniversitesi NTP dönem projesi için hazırlanan C# / .NET 10 masaüstü müzik kursu otomasyonunun **DevExpress WinForms arayüz değerlendirme sürümü**. Öğrenci, eğitmen, kurs, kurs kaydı, tahsilat, borç, dashboard, rapor verisi ve yerel makine öğrenmesi altyapısını içerir. Yedi arayüz ekranı mevcut backend ile çalışır. Bu ayrı değerlendirme dalında gerçek DevExpress GridControl, GridView ve TextEdit kullanılır. Deneme sürümü DX1000 uyarısı verir; teslim ve dağıtım için uygun geliştirme yetkisi doğrulanmalıdır. Standard WinForms sürümü main dalında korunur.

## Dönem projesi raporu

[7 sayfalık yazılı proje raporu (PDF)](docs/Muzik_Kursu_Otomasyonu_Donem_Projesi_Raporu.pdf). Rapor; uygulama amaçlarını, kullanılan teknolojileri, veri modelini, mimariyi, ekran görüntülerini, test sonuçlarını ve yapay zekâ katkısını açıklar. Kamuya açık kopyada öğrenci numarası boş bırakılmıştır.

## Kurulum ve doğrulama

Gereksinim: .NET 10 veya onu hedefleyebilen SDK, .NET 10 runtime; Visual Studio 2026 ile çözüm açılabilir. Bu dal DevExpress.Win.Grid 26.2.3 paketine dayanır; yerel kurulumdaki paketler kullanılır. Ticari/teslim kullanımı için uygun lisans/izin gereklidir.

~~~powershell
dotnet restore MuzikKursuOtomasyonu.slnx
dotnet build MuzikKursuOtomasyonu.slnx
dotnet run --project Tests/MuzikKursu.Tests.csproj
dotnet run --project MuzikKursu.WinForms/MuzikKursu.WinForms.csproj
~~~

Testler gerçek SQLite veritabanını geçici klasörde oluşturur; kişisel öğrenci verisi yoktur. Çalıştırma sonunda test veritabanı temizlenir. Başarı/başarısızlık konsola yazılır; test başarısızsa çıkış kodu 1 olur.

## Teknolojiler ve katmanlar

- Domain: C# sınıfları, kapsülleme, kalıtım ve kurallar.
- Application: servisler, generic repository interface, DTO, sorgular ve raporlar.
- Infrastructure: EF Core 10.0.16 SQLite, ilk migration, kısa ömürlü BackendSession.
- AI: ML.NET 6.0.0 yerel çok sınıflı model; eğitim ve ayrı sentetik değerlendirme.
- Tests: gerçek SQLite/servis regresyon testi ve ayrı süreç yazma/okuma testi.
- MuzikKursu.WinForms: gerçek DevExpress GridControl/GridView ve TextEdit, yedi sekme, lacivert-bordo tema. Detaylar: [DevExpress değerlendirme notu](docs/DEVEXPRESS.md).

## Veri modeli (ER)

~~~mermaid
erDiagram
    INSTRUCTORS ||--o{ COURSES : teaches
    INSTRUCTORS ||--o{ INSTRUCTORMONTHS : plans
    STUDENTS ||--o{ ENROLLMENTS : joins
    COURSES ||--o{ ENROLLMENTS : has
    ENROLLMENTS ||--o{ PAYMENTS : receives
~~~

Detay, OOP/iş kuralları ve UI bağlantısı: [Backend dokümantasyonu](docs/BACKEND.md). Test kanıtı: [test sonuçları](docs/TEST_SONUCLARI.md).

## Aylık eğitmen ders ve ücret takibi

Eğitmenler ekranında ayı seçip eğitmeni işaretleyin, Aylık ders düğmesiyle planlanan ders, yapılan ders ve ders başı ücreti girin. Planlanan tutar = planlanan ders × ücret; hak ediş = yapılan ders × ücret. Ders sayıları elle girilir, öğrenci sayısından türetilmez. Her ay ayrı kaydedilir; hak ediş ödeme kaydı değildir. Öğrenci tahsilatları değişmez. [Kod ve test notu](docs/EGITMEN_DERS.md).

## Veritabanı

StoreFactory.Initialize() migration'ları uygular ve yerel DB'yi oluşturur. Varsayılan dosya: Windows kullanıcısının LocalAppData dizini altında MuzikKursuOtomasyonu/music.db. Projeye veya GitHub'a DB, lisans anahtarı, gerçek öğrenci verisi ve gizli bağlantı bilgisi eklenmez.

## Akademik dürüstlük ve kapsam

Nizam/ChatGPT, mimari ve kod üretimi ile test yazımı/çalıştırılmasına yardımcı oldu. Öğrenci kodu incelemeli, kendi geliştirme ve sunum kararlarını açıklamalı; raporda AI katkısı dürüstçe belirtilmelidir. DevExpress değerlendirme arayüzü yerelde derlendi ve test edildi. Teslim için uygun kullanım yetkisi (ya da öğretmenin onayladığı alternatif), kişisel rapor, doğru repo erişimi ve canlı sunum halen gereklidir. Arayüz kullanım notu: [UI dokümantasyonu](docs/UI.md). AI modeli eğitim amaçlı sentetik örneklerle çalışır, gerçek kullanıcı davranışı hakkında doğrulanmış isabet garantisi vermez. Ticari kullanım öncesi güvenlik, lisans, veri koruma ve yedekleme ayrıca ele alınmalıdır.

