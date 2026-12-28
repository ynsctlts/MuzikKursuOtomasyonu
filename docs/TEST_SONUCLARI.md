# Backend test sonucu: 28 Aralık 2026

Yunus'un Windows bilgisayarında .NET 10 hedefi ile gerçekleştirilen gerçek çalıştırma.

- Çözüm derlemesi: 0 hata, 0 uyarı.
- 30 backend testi: 30 başarılı, 0 başarısız.
- Beş SQLite tablosu ve migration, öğrenci/eğitmen/kurs CRUD, ilişkili kayıt koruması, arama, kapasite/çift kayıt, ücret snapshot, ödeme/tutar/tarih, bakiye, dashboard, ekstre/rapor filtreleri, pasiflik, ML.NET ve para dönüşümü doğrulandı.
- Demo sonucu: anlaşılmış 1.500 TL, ödeme 500 TL, kalan 1.000 TL.
- Aynı geçici SQLite veritabanına iki ayrı dotnet süreciyle yazma ve okuma yapıldı: kayıt ID 1 ve kalan 1.000 TL iki süreçte de aynı.
- ML.NET: 40 eğitim + 10 ayrı sentetik değerlendirme örneği. Örnek tahminler Guitar ve Voice. Sentetik MicroAccuracy ve MacroAccuracy %100; bu küçük kurmaca eğitim/değerlendirme seti gerçek dünyada doğruluk kanıtı değildir.
- Bu testler backend içindir; DevExpress arayüzü henüz yoktur ve arayüz testi yapılmamıştır.

Tekrar çalıştırma: dotnet run --project Tests/MuzikKursu.Tests.csproj

