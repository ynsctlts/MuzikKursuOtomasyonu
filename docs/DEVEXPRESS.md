# DevExpress arayüz değerlendirme dalı

Bu dal, main dalındaki çalışan standard WinForms uygulamasının kurulu DevExpress WinForms 26.2.3 bileşenlerini yerel olarak değerlendiren sürümüdür. Ana veritabanı, iş mantığı ve AI modelinin kaynak kodları değiştirilmemiştir.

## Bileşenler
- `MusicGrid.cs`: gerçek DevExpress.XtraGrid.GridControl ve GridView. DataTable yalnız ekranda gösterilecek satırları tutar; ID sütunu görünmez, seçilen satırın ID'si ile servis çağrılır. Gerçek kalıcılık SQLite/EF Core backend'indedir.
- `EditorDialog.cs`: gerçek DevExpress.XtraEditors.TextEdit ile metin girişleri; mevcut ComboBox, NumericUpDown ve DateTimePicker kullanılır.
- `PeoplePage.cs` ve `CoursesPage.cs`: gerçek TextEdit arama alanları.
- `Theme.cs`: renk paleti ve MusicGrid üretimi; lacivert-bordo-beyaz görünüm korunur.

## Yerel değerlendirme
DevExpress 26.2.3 ve .NET 10 Windows Desktop gerekir. Kurulu DevExpress'in Offline Packages dizini restore fallback olarak kullanılır; bu dizin/GitHub'a lisans, DLL, NuGet paket dosyası veya derlenmiş çıktı eklenmez. Bu dal yalnız değerlendirme amaçlıdır; dağıtım veya proje teslimi için uygun lisans/izin doğrulanmalıdır. Deneme bilgilendirmesi ve DX1000 uyarısı değiştirilmemiştir.

29 Aralık 2026: Release derleme 0 hata, 1 DX1000 deneme lisansı uyarısı. Kurgusal geçici SQLite veritabanı üzerinde gerçek DevExpress ekranlarıyla 11/11 UI kontrolü geçti: eğitmen, öğrenci, seçili kayıt düzenleme, kurs, kayıt, ödeme, seçili ödeme düzeltme, borç, gerçek ML.NET önerisi, dashboard, pencere yeniden açılışında kalıcılık. 30/30 backend testi de tekrar geçti. Bu bir tam kullanım kabul testi değildir.

## Git
main dalı standard WinForms sürümü olarak kaldı; gelecekteki lisanssız ticari arayüz için bağımsız temel. devexpress-evaluation dalında sadece orijinal uygulama kaynak kodları ve dokümanlar vardır. Hocaya teslim koşulu doğrulanmadan derlenmiş deneme dosyası paylaşılmamalıdır.
