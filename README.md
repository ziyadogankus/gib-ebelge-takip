# GİB e-Belge Duyuru Takibi

GİB e-Belge duyurularını izleyen bir C#/.NET 8 Worker Service projesi. Uygulama duyuru sayfasını okur, yeni kayıtları JSON geçmişiyle karşılaştırır ve canlı modda e-posta bildirimi gönderir.

## Kurulum ve demo

.NET 8 SDK yüklü bir bilgisayarda, proje klasörünü VS Code ile açıp terminalde aşağıdaki komutları sırasıyla çalıştır:

```sh
dotnet restore GibTakip.csproj
dotnet run --project GibTakip.csproj -- --Monitor:Once=true
dotnet run --project GibTakip.csproj -- --Monitor:Once=true --Monitor:DemoNew=true
```

İlk komut bağımlılıkları indirir. İlk çalıştırmada örnek duyuru geçmişe kaydedilir. İkinci çalıştırmada eklenen örnek duyuru terminalde görünür. Son komutu tekrar çalıştırınca yeni duyuru bulunmaz. Demoyu sıfırlamak için uygulama kapalıyken çıktı dizinindeki `data/demo-seen.json` dosyasını sil.

## Canlı kullanım

Varsayılan kaynak [GİB e-Belge duyuruları](https://ebelge.gib.gov.tr/duyurular.html). Uygulama açılışta ve ardından her gün Türkiye saatiyle 09.00'da kontrol yapar. Saat `Monitor__DailyTime` ile değiştirilebilir. İlk çalıştırma mevcut listeyi kaydeder. Sonraki çalıştırmalarda yeni duyurular tek bir HTML e-postada gönderilir. Başarısız gönderimde ilgili duyurular sonraki kontrolde yeniden denenir. Bir SMTP teslimi başarıyla tamamlandıktan sonra JSON dosyasına yazma başarısız olursa bildirim tekrar gönderilebilir.

Canlı mod için ortam değişkenlerini ayarla:

| Değişken | Değer |
| --- | --- |
| `Monitor__Demo` | `false` |
| `Monitor__DataDirectory` | Gerekirse yazılabilir bir veri klasörünün tam yolu |
| `Smtp__Host` | SMTP sunucusunun adresi |
| `Smtp__Port` | STARTTLS için genellikle `587`, doğrudan TLS için `465` |
| `Smtp__Username` | SMTP kullanıcı adı |
| `Smtp__Password` | SMTP şifresi veya uygulama parolası |
| `Smtp__From` | Gönderen e-posta adresi |
| `Smtp__To` | Alıcı e-posta adresi |

İlk canlı kontrolü `dotnet run --project GibTakip.csproj -- --Monitor:Once=true` ile yapabilirsin. Parolayı ortam değişkeninde tut. GİB sayfasının HTML yapısı değişirse ayrıştırıcıyı gözden geçir. Aynı veri klasörüne yazan tek bir uygulama örneği çalıştır.

## Windows Service

Yönetici PowerShell oturumunda önce uygulamayı yayımla:

```powershell
dotnet publish .\GibTakip.csproj -c Release -r win-x64 --self-contained true -o C:\GibTakip
New-Service -Name GibEbelgeTakip -BinaryPathName 'C:\GibTakip\GibTakip.exe' -StartupType Automatic
Start-Service GibEbelgeTakip
Stop-Service GibEbelgeTakip
```

Servis hesabının veri klasörüne yazma izni olmalı. Canlı kullanım için SMTP ve izleme ayarlarını servisin okuyabildiği ortamda tanımla. Çalışma günlükleri veri klasöründeki `logs` dizinine yazılır.

## Test

```sh
dotnet test tests/GibTakip.Tests.csproj
```

xUnit testleri örnek HTML'den başlık, tarih ve bağlantı çıkarımını, yeni duyuru karşılaştırmasını ve duyuru bulunamaması durumunu kapsar.
