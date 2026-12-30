# KtySoft Admin Toolbox

**KtySoft Admin Toolbox**, Windows sistem yöneticileri, IT destek personeli, teknik servis çalışanları ve ileri seviye Windows kullanıcıları için geliştirilen açık kaynak bir Windows yönetim ve teşhis aracıdır.

Sık kullanılan CMD ve PowerShell komutlarını, Windows yönetim araçlarını, ağ, disk, servis, kullanıcı ve onarım işlemlerini tek ve modern bir arayüzde toplar.

## Features

- **Dashboard** — bilgisayar adı, Windows sürümü, CPU, RAM, uptime, IP/MAC, disk özeti, firewall/Defender durumu, yönetici yetkisi
- **Windows Tools** — `compmgmt.msc`, `devmgmt.msc`, `diskmgmt.msc`, `eventvwr.msc`, `services.msc` dahil 14 yönetim aracına hızlı erişim
- **Genel arama** — sayfa, komut, Windows aracı ve onarım işlemlerinde tek kutudan arama (`Ctrl+F`)
- **Command Library** — JSON tabanlı merkezi komut kütüphanesi (CMD + PowerShell, Türkçe/İngilizce açıklama), arama, favoriler, geçmiş, güvenli çalıştırma (timeout, cancellation, stdout/stderr/exit code)
- **Network Toolbox** — IP yapılandırması, ping, DNS lookup, traceroute, TCP port testi, ARP/route tabloları
- **Service / Process Manager** — servis başlat/durdur/yeniden başlat, process listesi (işlemci, bellek, kullanıcı) ve sonlandırma (onaylı; kritik Windows süreçleri korunur)
- **Storage Manager** — disk/volume bilgileri, disk sağlığı ve sürücü sayaçları (yönetici olarak), Disk Management kısayolu
- **Users & Groups** — yerel kullanıcı/grup görüntüleme
- **Repair Center** — SFC, DISM (Check/Scan/RestoreHealth), CHKDSK tarama, network reset (risk ve admin bilgisiyle)
- **Environment Variables** — kullanıcı/sistem değişkenleri, PATH görüntüleme ve kopyalama; token/parola adlı değerler maskeli
- **Hakkımızda** — sürüm bilgisi ve gömülü tarayıcıda açılan `ktysoft.com.tr` bağlantısı
- **Ayarlar** — Türkçe/İngilizce dil, açık/koyu tema

## Requirements

- Windows 10 / Windows 11 (x64)
- [.NET 10 Desktop Runtime](https://dotnet.microsoft.com/download/dotnet/10.0)
- Bazı işlemler (SFC, DISM, servis yönetimi vb.) **yönetici yetkisi** gerektirir; uygulama yükseltilmemişse sizi yönlendirir
- WebView2 çalışma ortamı (Hakkımızda sayfasındaki gömülü site için; yoksa bilgi mesajı gösterilir)

## Installation

GitHub `Releases` sayfasından indirin:

- **Önerilen:** `KtySoft.AdminToolbox-0.2.0-win-x64-Setup.exe` kurulum sihirbazını
  çalıştırın (Başlat menüsü/Masaüstü kısayolları ve kaldırma kaydı oluşturur).
- **Alternatif:** `KtySoft.AdminToolbox-v0.2.0-win-x64.zip` dosyasını bir klasöre
  çıkarıp `KTYSoft.AdminTools.exe` dosyasını çalıştırın.
- **Tek dosya:** `KtySoft.AdminToolbox-v0.2.0-win-x64-Portable.exe` kurulum ve .NET
  gerektirmez; indirip doğrudan çalıştırın.

Gereksinim: Windows 10/11 (x64) + [.NET 10 Desktop Runtime](https://dotnet.microsoft.com/download/dotnet/10.0)
(kurulum ve zip için; runtime kurulu olmalıdır — kurulum sihirbazı yoksa sizi yönlendirir).

Kaynaktan derleyip çalıştırmak da mümkündür (aşağıya bakın).

## Build

```powershell
dotnet build KTYSoft.AdminTools.slnx -c Release
```

Testler:

```powershell
dotnet test KTYSoft.AdminTools.slnx -c Release
```

Gereksinim: [.NET 10 SDK](https://dotnet.microsoft.com/download/dotnet/10.0).

## Development

- Teknoloji: C#, .NET 10, WPF (özel gömülü pencere chrome'u), WebView2
- Mimari: `KTYSoft.AdminTools.Core` (komut çalıştırma, sistem bilgisi, ağ, servisler — UI'dan bağımsız ve test edilebilir) + `KTYSoft.AdminTools` (WPF görünümler ve ViewModel'lar)
- Komutlar kodda sabit değildir; `src/KTYSoft.AdminTools.Core/Data/commands.json` dosyasından yüklenir
- Geliştirme standartları için: `AGENTS.md` (repo'ya commit edilmez), `CONTRIBUTING.md`
- Görev listesi: `gorev-list.md`

## Architecture

```text
src/
├── KTYSoft.AdminTools.Core/   # CommandExecution, SystemInformation, Networking,
│                              # Storage, Services, Users, Diagnostics, Repair,
│                              # Settings, WindowsTools, Logging, Data (commands.json)
├── KTYSoft.AdminTools/        # WPF: Views, ViewModels, Infrastructure,
│                              # Resources (temalar, dil, ikon)
tests/
└── KTYSoft.AdminTools.Tests/  # Unit, ViewModel ve XAML kaynak denetim testleri
```

## Security

Bu uygulama yönetici yetkisiyle komut çalıştırabildiği için güvenlik önceliklidir:
ayrıntılar için [`SECURITY.md`](SECURITY.md) dosyasına bakın.

Özet: hazır komutlar whitelist mantığıyla yönetilir, kullanıcı girdisi olarak
yalnızca sıkı doğrulanan sunucu adı komuta girebilir, tehlikeli işlemler onay ister, telemetri/analytics yoktur,
uygulama çevrimdışı çalışır.

## Contributing

Katkı sağlamak için [`CONTRIBUTING.md`](CONTRIBUTING.md) dosyasına bakın.

## License

Bu proje [MIT Lisansı](LICENSE) ile yayınlanmaktadır.
