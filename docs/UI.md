# WinForms arayüzü - kısa sunum notu

## Tasarım
Lacivert (#172741) sol menü, bordo (#74263C) seçili sekme ve yeni kayıt butonları, açık gri zemin ve beyaz kart/tablo alanları. Form1 ana menüyü oluşturur. Her buton yeni bir UserControl yükler; Theme.cs renkleri ve tekrar kullanılan görsel ayarları saklar. PageBase.cs ortak liste düzenini sağlar. EditorDialog.cs ortak küçük veri giriş penceresidir.

## Ekranlar
- Genel Bakış: DashboardService.GetSummary ve Reports.Enrollments üzerinden sayılar ve son kayıtlar.
- Öğrenciler ve Eğitmenler: PeoplePage, arama, ekle/düzenle, sil/arşivle, aktiflik; öğrenci ekstresi.
- Kurslar: eğitmen, ücret, kapasite, tarih, ekle/düzenle/sil/pasifleştir.
- Kayıtlar: öğrenci ve kurs seçimi, kayıt tarihi/durumu, borç, silme/arşiv.
- Ödemeler: ekle/düzenle/iptal, tarih aralığı, iptal edilenleri gösterme.
- Yapay Zekâ: MlCourseRecommendationService ile gerçek yerel çok sınıflı öneri; açık kursları gösterir, sentetik örnekleri açıklar.

## Temel kod akışı
Program.cs StoreFactory.Initialize() ile SQLite şemasını hazırlar. Form1(factory) arayüzü açar. Kullanıcı işlem yaptığında ilgili sayfa kısa ömürlü BackendSession oluşturur. UI yalnız girdileri toplayıp servis metodunu çağırır; validasyon, ödeme ve kayıt kuralları backend'de kalır. SaveChanges() SQL işlemini tamamlar. Liste Reload() ile güncellenir.

## Gerçek testler
28 Aralık 2026: .NET 10 hedefli 6 proje derlendi (0 uyarı, 0 hata), 30/30 backend testi geçti. UiSmokeTest, yalnız geçici kurgusal veritabanıyla gerçek WinForms butonlarını kullanarak eğitmen, öğrenci, kurs, kayıt, ödeme, bakiye, ML.NET sonucu, dashboard ve yeniden açılış kontrollerini yaptı: 9/9. Tam kullanıcı kabul testi değildir; kalan düzenleme, filtreleme, iptal, arşiv akışları sunum öncesinde elle de denenmelidir.

## Önemli kapsam
Bu not önceki standard WinForms arayüzünü açıklar. Bu değerlendirme dalındaki gerçek DevExpress bileşenleri ve 11 arayüz kontrolü için [DEVEXPRESS.md](DEVEXPRESS.md) belgesine bakın. Öğretmenin teslim koşulu ve uygun kullanım yetkisi ayrıca doğrulanmalıdır. DevExpress WinForms 30 günlük deneme lisansı yalnız değerlendirme içindir; uygun geliştirme yetkisi veya yazılı izin doğrulanmalı, gerekirse öğretmenden alternatif onayı istenmelidir. Lisans anahtarı ve DLL'ler depoya eklenmez. AI yardımcı olarak kod üretimi, açıklama ve testlerde kullanılmıştır; öğrenci kendi projesinin akışını anlamalı ve katkıyı dürüstçe açıklamalıdır.
