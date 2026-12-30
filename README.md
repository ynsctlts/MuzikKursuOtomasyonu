# Müzik Kursu Otomasyonu

Fırat Üniversitesi NTP dönem projesi için hazırlanan C# / .NET 10 masaüstü müzik kursu otomasyonunun **çalışan standart WinForms sürümü**. Öğrenci, eğitmen, kurs, kurs kaydı, tahsilat, borç, dashboard, rapor verisi ve yerel makine öğrenmesi altyapısını içerir. Yedi arayüz ekranı mevcut backend ile çalışır. Bu dal, DevExpress bağımlılığı olmayan ayrı standart WinForms sürümüdür.

## Dönem projesi teslimi

- [DevExpress değerlendirme sürümü ve kaynak kodu](https://github.com/ynsctlts/MuzikKursuOtomasyonu/tree/devexpress-evaluation)
- [Yazılı dönem projesi raporu (PDF)](https://github.com/ynsctlts/MuzikKursuOtomasyonu/blob/devexpress-evaluation/docs/Muzik_Kursu_Otomasyonu_Donem_Projesi_Raporu.pdf)

DevExpress dalında GridControl, GridView ve TextEdit bulunur. Eğitim amaçlı teslim ve dağıtım için uygun lisans/izin doğrulanmalıdır.

## Kurulum ve doğrulama

Gereksinim: .NET 10 veya onu hedefleyebilen SDK, .NET 10 runtime; Visual Studio 2026 ile çözüm açılabilir. Bu sürüm ücretli DevExpress paketi gerektirmez.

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
- MuzikKursu.WinForms: standart WinForms, yedi sekme, lacivert-bordo tema, ortak giriş penceresi. DevExpress GridControl ve form kontrolleri eklemek için uygun geliştirme lisansı gerekir.

## Veri modeli (ER)

~~~mermaid
erDiagram
    INSTRUCTORS ||--o{ COURSES : teaches
    STUDENTS ||--o{ ENROLLMENTS : joins
    COURSES ||--o{ ENROLLMENTS : has
    ENROLLMENTS ||--o{ PAYMENTS : receives
~~~

Detay, OOP/iş kuralları ve UI bağlantısı: [Backend dokümantasyonu](docs/BACKEND.md). Test kanıtı: [test sonuçları](docs/TEST_SONUCLARI.md).

## Veritabanı

StoreFactory.Initialize() migration'ları uygular ve yerel DB'yi oluşturur. Varsayılan dosya: Windows kullanıcısının LocalAppData dizini altında MuzikKursuOtomasyonu/music.db. Projeye veya GitHub'a DB, lisans anahtarı, gerçek öğrenci verisi ve gizli bağlantı bilgisi eklenmez.

## Akademik dürüstlük ve kapsam

Nizam/ChatGPT, mimari ve kod üretimi ile test yazımı/çalıştırılmasına yardımcı oldu. Öğrenci kodu incelemeli, kendi geliştirme ve sunum kararlarını açıklamalı; raporda AI katkısı dürüstçe belirtilmelidir. Standart WinForms arayüzü hazırdır; teslim için DevExpress kullanım yetkisi ve entegrasyonu (ya da öğretmenin onayladığı alternatif), kişisel rapor, doğru repo erişimi ve canlı sunum halen gereklidir. Arayüz kullanım notu: [UI dokümantasyonu](docs/UI.md). AI modeli eğitim amaçlı sentetik örneklerle çalışır, gerçek kullanıcı davranışı hakkında doğrulanmış isabet garantisi vermez. Ticari kullanım öncesi güvenlik, lisans, veri koruma ve yedekleme ayrıca ele alınmalıdır.

