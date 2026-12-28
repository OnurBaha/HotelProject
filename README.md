# Otel Oda Talepleri Yönetim Sistemi

ASP.NET Core MVC (.NET 10), Entity Framework Core (Code First) ve SQL Server ile geliştirilmiş otel oda talepleri yönetim uygulamasıdır. Misafirler odalarına özel tahmin edilemeyen bağlantılar üzerinden giriş yapmadan talep açabilir, personeller talepleri üzerine alıp tamamlayabilir, yöneticiler ise oda/personel yönetimini ve tüm süreci takip edebilir.

---

## Mimari ve Katman Yapısı

Proje, iş kurallarının controller'lardan tamamen ayrılması ve test edilebilirlik hedeflenerek 4 katman + 1 test projesi şeklinde yapılandırılmıştır:

- **`HotelProject.Domain`**: Entity'ler (`AppUser`, `Room`, `ServiceRequest`, `RequestStatusHistory`), enum'lar, rol sabitleri ve `ServiceRequest` domain kuralları (`IsOpen`, `IsClosed`, `IsOverdue`, `CanTransitionTo`).
- **`HotelProject.Application`**: Servis arayüzleri ve implementasyonları (`RoomService`, `RequestService`, `GuestRequestService`, `DashboardService`), `IAppDbContext`, `ServiceResult`, `PagedResult`, sabit hata mesajları (`ErrorMessages`) ve `TimeProvider` / `IAccessTokenGenerator` soyutlamaları. **Tüm iş kuralları bu katmandadır.**
- **`HotelProject.Infrastructure`**: EF Core `AppDbContext`, `IEntityTypeConfiguration<T>` tablo yapılandırmaları, migration dosyaları ve ilk açılışta otomatik çalışan `DbInitializer` (seed data).
- **`HotelProject.Web`**: ASP.NET Core MVC uygulaması; Controller'lar, Türkçe doğrulama mesajlı ViewModel'ler, Bootstrap 5 responsive Razor ekranları, Toast bildirimleri ve onay modalları.
- **`HotelProject.Tests`**: xUnit + SQLite In-Memory kullanılarak yazılmış, tüm iş kurallarını ve özet ekranını doğrulayan **15 birim testi**.

---

## Öne Çıkan Özellikler ve İş Kuralları

- **Kimlik Doğrulama ve Roller**: ASP.NET Core Identity (Cookie Authentication) ile `Admin` (Yönetici) ve `Staff` (Personel) rolleri. Herkese açık kayıt ekranı yoktur; personel hesaplarını yalnızca yönetici oluşturur.
- **Oda Yönetimi ve Misafir Portalı (`/g/{token}`)**: Benzersiz oda numarası, kriptografik olarak üretilen tahmin edilemeyen erişim kodu (`RandomNumberGenerator`), mobil uyumlu girişsiz misafir talep ekranı (yalnızca o odanın açık talepleri görünür).
- **Veritabanı Seviyesinde Filtreleme ve Sayfalama**: Durum, kategori ve oda filtreleri ile sayfalama doğrudan EF Core `IQueryable` (`WHERE`, `COUNT`, `OFFSET/FETCH`) üzerinden SQL tarafında çalışır. Son tarihi geçmiş açık talepler listede belirgin şekilde vurgulanır.
- **İsteğe Bağlı Ek — Yönetici Özet Ekranı (`/Dashboard`)**: Açık talep sayısı, geciken talep sayısı, atanmamış açık talep sayısı, tamamlanan talep sayısı ve kategoriye göre ortalama tamamlanma süresi.
- **Sunucu Tarafında Uygulanan 6 İş Kuralı**:
  1. Durum sırası `Yeni → Devam Ediyor → Tamamlandı` şeklindedir, adım atlanamaz veya geri alınamaz. Yalnızca yönetici tamamlanmamış bir talebi iptal edebilir.
  2. Tamamlanan veya iptal edilen talep bir daha düzenlenemez/değiştirilemez; tamamlanma tarihi (`CompletedAt`) sistem tarafından UTC olarak atanır.
  3. Personel, URL'deki talep ID'sini değiştirerek başka bir personele atanmış talebin detayına ulaşamaz veya durumunu değiştiremez (`403 Forbidden` / IDOR koruması). Ayrıca talep atamaları sunucu tarafında yalnızca `Staff` rolündeki kullanıcılarla sınırlandırılmıştır.
  4. Eşzamanlı üzerine alma çakışmaları Optimistic Concurrency ile engellenir *(detay aşağıda)*.
  5. Açık talebi (`Yeni` veya `Devam Ediyor`) bulunan oda silinemez.
  6. Her durum geçişi kimin, ne zaman, hangi durumdan hangi duruma geçirdiği ve opsiyonel not bilgisiyle aynı veritabanı işleminde `RequestStatusHistories` tablosuna kaydedilir ve talep detayında gösterilir.

---

## Kurulum, Migration ve Çalıştırma

### Gereksinimler
- [.NET 10 SDK](https://dotnet.microsoft.com/)
- SQL Server veya SQL Server LocalDB (`(localdb)\MSSQLLocalDB`)

### 1. Repoyu Klonlayın
```bash
git clone https://github.com/OnurBaha/HotelProject.git
cd HotelProject
```

### 2. Veritabanı Bağlantısı
`HotelProject.Web/appsettings.json` dosyasında varsayılan olarak şifresiz yerel `(localdb)\MSSQLLocalDB` bağlantısı tanımlıdır. Farklı bir SQL Server sunucusu kullanmak isterseniz bağlantı bilgisini **User Secrets** ile repoya eklemeden ezebilirsiniz:

```bash
dotnet user-secrets --project HotelProject.Web set "ConnectionStrings:DefaultConnection" "Server=SUNUCU_ADINIZ;Database=HotelRequestsDb;Trusted_Connection=True;TrustServerCertificate=True;"
```

### 3. Migration ve Veritabanı Oluşturma
Uygulama ilk açıldığında `DbInitializer` otomatik olarak `MigrateAsync()` çalıştırıp veritabanını ve örnek verileri oluşturur. İsterseniz öncesinde migration'ı elle de uygulayabilirsiniz:

```bash
dotnet ef database update --project HotelProject.Infrastructure --startup-project HotelProject.Web
```

*(Visual Studio Package Manager Console'da `Default project: HotelProject.Infrastructure` seçiliyken `Update-Database` komutunu da çalıştırabilirsiniz.)*

### 4. Uygulamayı Çalıştırma
```bash
dotnet run --project HotelProject.Web
```
*(veya Visual Studio'da `HotelProject.Web` başlangıç projesi seçiliyken **F5** ile başlatın.)*

### 5. Birim Testlerini Çalıştırma
```bash
dotnet test
```
SQLite In-Memory veritabanı üzerinde çalışan **15 birim testi** (6 iş kuralı, personel rol doğrulaması, gecikme hesaplaması, misafir portalı ve özet metrikleri) harici SQL Server gerektirmeden çalışır.

---

## Örnek Kullanıcı Bilgileri (Otomatik Oluşturulur)

Uygulama ilk açıldığında aşağıdaki roller, hesaplar, 4 örnek oda (`101`, `102`, `201`, `202`) ve örnek talepler otomatik oluşturulur:

| Rol | Ad Soyad | E-posta | Şifre |
|---|---|---|---|
| **Yönetici (`Admin`)** | Sistem Yöneticisi | `admin@hotel.local` | `Admin123!` |
| **Personel (`Staff`)** | Ayşe Demir | `ayse@hotel.local` | `Staff123!` |
| **Personel (`Staff`)** | Mehmet Kaya | `mehmet@hotel.local` | `Staff123!` |

> **Not:** Misafir ekranını test etmek için Yönetici hesabıyla **Odalar** sayfasına girip herhangi bir odanın **Misafir Ekranını Aç** bağlantısına tıklayabilirsiniz (`/g/{token}`).

---

## 4. İş Kuralı (Eşzamanlı Üzerine Alma) Nasıl Çözüldü?

İki personelin aynı atanmamış talebi aynı anda üzerine almaya çalışması durumu **Optimistic Concurrency (İyimser Eşzamanlılık)** ile iki katmanlı olarak çözüldü:

1. `ServiceRequest` tablosuna SQL Server `rowversion` tipinde bir `RowVersion` (`byte[]`) kolonu eklendi ve EF Core tarafında `.IsRowVersion()` ile eşzamanlılık belirteci (concurrency token) olarak tanımlandı.
2. Talep listesi ve detay ekranındaki **"Üzerime Al"** formları, satırın okunduğu andaki `RowVersion` değerini Base64 gizli alan olarak sunucuya gönderir. `RequestService.ClaimAsync` içerisinde önce `AssignedStaffId != null` kontrolü yapılır; ardından gelen `RowVersion` değeri `IAppDbContext.SetOriginalRowVersion` ile EF Core `OriginalValue` olarak atanır.
3. `SaveChangesAsync()` sırasında SQL Server `WHERE Id = @id AND RowVersion = @old` koşuluyla güncelleme yapar. Eşzamanlı gelen iki istekten yalnızca ilki başarılı olur ve satırın `RowVersion` değeri değişir; ikinci istek 0 satır etkilediği için EF Core `DbUpdateConcurrencyException` fırlatır. Servis bu istisnayı yakalayarak `ServiceErrorType.Conflict` ve kullanıcıya *"Bu talep az önce başka bir personel tarafından üzerine alındı. Lütfen sayfayı yenileyin."* mesajını döner.

Bu mekanizma `HotelProject.Tests/RequestServiceTests.cs` içindeki `ClaimAsync_ShouldAllowOnlyOneStaff_OnConcurrentAttempts` testinde iki ayrı `DbContext` ve eski `RowVersion` senaryosuyla doğrulanmıştır.

---

## Eksik Kalan Kısımlar ve Bilinçli Kapsam Tercihleri

- **Oda Silme ve Geçmiş Kayıtlar:** Açık talebi olan oda 5. iş kuralı gereği silinemez. Tüm talepleri kapanmış bir oda silindiğinde ise ilişkili kapalı talepler ve durum geçmişleri veritabanı tutarlılığı için `Cascade` ile silinmektedir; üretim ortamında eski kayıtların saklanması istenirse `IsDeleted` ile soft-delete yaklaşımı tercih edilebilir.
- **İsteğe Bağlı Ekler:** Ödevde belirtilen üç ekten yalnızca **Yönetici Özet Ekranı** uygulanmış; SignalR gerçek zamanlı liste güncellemesi ve Docker Compose kurulumu bilinçli olarak kapsam dışında bırakılmıştır.
- **Diğer Kapsam Dışı Alanlar:** Personel düzenleme/pasife alma, şifre sıfırlama ve e-posta bildirimleri ödev kapsamı dışında tutulmuştur.
- **Misafir Portalı Hız Sınırı:** Girişsiz erişilen `/g/{token}` misafir talep ekranında rate limiting (istek sınırlama) uygulanmamıştır.
- **Atama Geçmişi ve Son Tarih Kontrolü:** Durum geçmişi tablosu yalnızca durum geçişlerini kaydeder, personel atama değişikliklerini ayrı bir olay olarak tutmaz; yönetici talep formunda son tarih geçmiş bir zamana da ayarlanabilmektedir.
- **Kural 5 Eşzamanlılık Penceresi:** Oda silinirken açık talep kontrolü ile silme işlemi arasında (check-then-act) aynı anda yeni misafir talebi açılma ihtimali için üretim ortamında daha sıkı transaction izolasyonu veya soft-delete önerilir.

---

## Yapay Zekâ Kullanımı

Geliştirme sürecinde yapay zekâ araçlarından aşağıdaki alanlarda destek alınmıştır:
- Katmanlı mimari planlaması ve SOLID / Clean Code incelemesi (`IGuestRequestService` ayrımı, `TimeProvider` soyutlaması, `IEntityTypeConfiguration` ayrımı).
- SQLite In-Memory üzerinde `RowVersion` eşzamanlılık testi dahil xUnit birim testlerinin kurgulanması.
- ASP.NET Core MVC Razor görünümleri, Bootstrap 5 arayüz iyileştirmeleri (toast bildirimleri, özel onay modalı, mobil uyumlu misafir ekranı) ve `README.md` dokümantasyon taslağının hazırlanması.

Üretilen tüm kodlar adım adım gözden geçirilerek, yerel veritabanı ve tüm kullanıcı rolleri üzerinden manuel olarak ve 15 birim testiyle doğrulanarak projeye entegre edilmiştir.