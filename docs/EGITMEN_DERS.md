# Eğitmen aylık ders ve hak ediş (29 Aralık)

- Eğitmenler ekranında ay/yıl seçilir, eğitmen satırı seçilir ve Aylık ders düğmesine basılır.
- Planlanan ve yapılan ders sayısı ile ders başı ücret girilir. Dersler elle sayılır; otomatik takvim ya da yoklama yoktur.
- Planlanan tutar = planlanan ders × ders başı ücret; hak ediş = yapılan ders × ders başı ücret. Hak ediş, ödeme yapıldığı anlamına gelmez.
- Örnek: 20 planlanan, 12 yapılan, 300 TL/ders → 6.000 TL plan, 3.600 TL hak ediş.
- Domain/InstructorMonth.cs: Entity'den kalıtım, private set, sayılar ve tutar doğrulama, iki hesaplanan özellik.
- Application/InstructorMonthService.cs: seçili ayın satırlarını getirir, aynı eğitmen ve aya ait kayıt varsa günceller.
- Infrastructure/MusicContext.cs ve InstructorMonthlyPlan migration: InstructorMonths tablosu, eğitmene FK, (InstructorId, Month) unique index. Ay ilk gün olarak, para kuruş olarak saklanır. Önceki tablolar değişmez.
- PeoplePage.cs: DateTimePicker, EditorDialog ve gerçek DevExpress GridView üzerinden görüntüleme.
- Geçmişi bulunan öğretmen silinmez, arşivlenir. Aktif kurslu öğretmen için mevcut kural korunur.
- 32/32 backend ve 13/13 gerçek arayüz testi başarılı; Release 0 hata, mevcut DX1000 deneme uyarısı.
