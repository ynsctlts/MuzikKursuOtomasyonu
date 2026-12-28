# Müzik Kursu Otomasyonu

Fırat Üniversitesi NTP dönem projesi için hazırlanan C# / .NET 10 masaüstü müzik kursu otomasyonunun **çalışan backend sürümü**. Öğrenci, eğitmen, kurs, kurs kaydı, tahsilat, borç, dashboard, rapor verisi ve yerel makine öğrenmesi altyapısını içerir. DevExpress WinForms ekranları henüz eklenmemiştir.

## Kurulum ve doğrulama

Gereksinim: .NET 10 veya onu hedefleyebilen SDK, .NET 10 runtime; Visual Studio 2026 ile çözüm açılabilir. Bu backend ücretli DevExpress paketi gerektirmez.

~~~powershell
dotnet restore MuzikKursuOtomasyonu.slnx
dotnet build MuzikKursuOtomasyonu.slnx
dotnet run --project Tests/MuzikKursu.Tests.csproj
~~~

Testler gerçek SQLite veritabanını geçici klasörde oluşturur; kişisel öğrenci verisi yoktur. Çalıştırma sonunda test veritabanı temizlenir. Başarı/başarısızlık konsola yazılır; test başarısızsa çıkış kodu 1 olur.

## Teknolojiler ve katmanlar

- Domain: C# sınıfları, kapsülleme, kalıtım ve kurallar.
- Application: servisler, generic repository interface, DTO, sorgular ve raporlar.
- Infrastructure: EF Core 10.0.16 SQLite, ilk migration, kısa ömürlü BackendSession.
- AI: ML.NET 6.0.0 yerel çok sınıflı model; eğitim ve ayrı sentetik değerlendirme.
- Tests: gerçek SQLite/servis regresyon testi ve ayrı süreç yazma/okuma testi.
- WinForms (sonraki adım): DevExpress GridControl ve form kontrolleri; uygun geliştirme lisansı gerekir.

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

Nizam/ChatGPT, mimari ve kod üretimi ile test yazımı/çalıştırılmasına yardımcı oldu. Öğrenci kodu incelemeli, kendi geliştirme ve sunum kararlarını açıklamalı; raporda AI katkısı dürüstçe belirtilmelidir. Bu depo backend aşamasıdır; teslim için DevExpress arayüzü, ekran görüntüleri, kişisel rapor, doğru repo erişimi ve canlı sunum halen gereklidir. AI modeli eğitim amaçlı sentetik örneklerle çalışır, gerçek kullanıcı davranışı hakkında doğrulanmış isabet garantisi vermez. Ticari kullanım öncesi güvenlik, lisans, veri koruma ve yedekleme ayrıca ele alınmalıdır.

