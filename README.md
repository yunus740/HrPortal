# İK Portal

Çalışan, izin ve ek ödeme işlerini yöneten bir insan kaynakları web uygulaması.
Web tasarımı dersi projesi olarak hazırlanmıştır.

## Özellikler

- Giriş ve rol bazlı yetki (Admin, İK, Çalışan)
- Çalışan ekleme, silme, rol ve maaş değiştirme
- İzin talebi, onay, bakiye ve ekip takvimi
- Fazla mesai, satış primi ve görev primi
- Duyurular ve CSV raporlar
- İşlem logları: kim, ne zaman, ne yaptı

## Kullanılan teknolojiler

| Alan | Teknoloji |
|---|---|
| Backend | .NET 8 Web API |
| Veritabanı | SQLite, Entity Framework Core |
| Güvenlik | JWT, BCrypt |
| Arayüz | HTML, CSS, JavaScript |
| Resmi tatiller | Nager.Date web servisi |
| API belgeleme | Swagger |

## Çalıştırma

1. .NET 8 SDK'yı kurun.
2. Terminali `HrPortal.sln` dosyasının olduğu klasörde açın ve çalıştırın:

```
dotnet run --project HrPortal.Api
```

3. Tarayıcıda açın:
   - Uygulama: http://localhost:5090
   - Swagger: http://localhost:5090/swagger

Veritabanı (`HrPortal.Api/hrportal.db`) ilk çalıştırmada örnek verilerle kendiliğinden oluşur.

## Örnek hesaplar

| Rol | E-posta | Şifre |
|---|---|---|
| Admin | admin@admin.com | Admin123! |
| İK | ik@sirket.com | Ik123! |
| Çalışan | demo@demo.com | Demo123! |

## Kim ne yapabilir?

| İşlem | Admin | İK | Çalışan |
|---|---|---|---|
| İzin isteme, kendi ödemelerini görme | Evet | Evet | Evet |
| İzin onaylama, duyuru yayınlama | Evet | Evet | Hayır |
| Çalışan ekleme, maaş değiştirme | Evet | Evet | Hayır |
| Ek ödeme girme | Evet | Evet | Hayır |
| Rol değiştirme, çalışan silme | Evet | Hayır | Hayır |
| Logları ve çalışan ID'lerini görme | Evet | Hayır | Hayır |

## Proje yapısı

| Katman | Görevi |
|---|---|
| `HrPortal.Api` | İstekleri karşılar, arayüzü sunar |
| `HrPortal.Services` | İş kurallarını uygular |
| `HrPortal.DataAccess` | Her tablo için ayrı repository içerir |
| `HrPortal.Data` | Veritabanı bağlantısını kurar |
| `HrPortal.Common` | Modelleri ve veri aktarım nesnelerini tutar |

Repository'ler, tatil servisi ve log yazıcı interface'ler üzerinden kullanılır. Nesneleri Dependency Injection sağlar.

## Temel kurallar

- İzin günü hesabında hafta sonları ve resmi tatiller sayılmaz.
- Yıllık izin, kalan bakiyeden fazla olamaz.
- Kimse kendi iznini onaylayamaz, kendi maaşını değiştiremez ve kendine ek ödeme giremez.
- Fazla mesai: `maaş / 225 × saat × çarpan`. Çarpan 1,5'tir; pazar ve resmi tatillerde 2 olur.
- Satış primi, satış tutarının %2'sidir.
- Çalışan silinince izin, ek ödeme ve duyuru kayıtları da silinir. Loglar kalır.

## Sık karşılaşılan sorunlar

| Sorun | Çözüm |
|---|---|
| Port dolu | `HrPortal.Api/Properties/launchSettings.json` içindeki `5090` değerini değiştirin |
| Değişiklik ekranda görünmüyor | Uygulamayı durdurup yeniden başlatın, tarayıcıda Ctrl+F5 yapın |
| Veritabanı hatası | Uygulamayı durdurup `hrportal.db` dosyasını silin. Kayıtlar silinir, örnek veriler yeniden yüklenir |
| Resmi tatiller gelmiyor | İnternet bağlantısını kontrol edin. Bağlantı yoksa yalnızca hafta sonları düşülür |
