# Changelog

Biçim: `Unreleased` / `Added` / `Changed` / `Fixed` / `Security` / `Removed`.

## [Unreleased]

## [0.2.0] - 2026-12-30

### Added

- NSIS tabanlı kurulum sihirbazı (`installer/KtySoft.AdminToolbox.Setup.nsi`):
  TR/EN dil, lisans sayfası, .NET 10 Desktop Runtime kontrolü, Başlat menüsü/Masaüstü
  kısayolları ve kaldırma kaydı. Çıktı: `KtySoft.AdminToolbox-0.2.0-win-x64-Setup.exe`.
- Genel arama (`Ctrl+F`): sayfa, komut, Windows aracı ve onarım işlemi.
- Komut kütüphanesinde Türkçe ad ve açıklamalar; `ping`, `tracert`, `nslookup` gibi komutlar için sunucu adı alanı.
- Çıktıda arama, çok satır seçme, "Tümünü Seç"; yeni satırda otomatik kaydırma.
- Ağ araçlarında canlı çıktı, meşgul göstergesi ve iptal.
- İşlem listesinde işlemci ve kullanıcı sütunları; disklerde sürücü sayaçları (yönetici olarak).
- Ortam değişkenlerinde kopyalama; onarım ve Windows araçlarında yönetici/risk/yeniden başlatma bilgisi.

### Changed

- Vurgu düğmeleri hafif zemin ve renkli çerçeve kullanır; koyu temada kaydırma çubuğu, sekme ve tablo başlıkları temaya uyar.
- Komut çıktısı pencerenin alt bölümünde, boyu ayarlanabilir alanda gösterilir.
- Yerel kullanıcı ve gruplar `net.exe` çıktısı yerine Windows API'sinden okunur; son giriş zamanı gösterilir.
- Kurulum sihirbazı metinleri iki dilde; bitişte uygulama normal yetkiyle açılır.

### Fixed

- `.gitignore` içindeki `data/` kuralı `Core/Data` kaynak klasörünü de dışlıyordu; depo temiz kopyadan derlenmiyordu.
- Komut kütüphanesinde uzun çıktı kaydırılamıyordu.
- CMD ve PowerShell çıktısında Türkçe karakterler bozuluyordu.
- Kütüphaneden çalıştırılan SFC ve DISM 120 saniyede kesiliyordu.
- CMD komutlarındaki tırnaklar bozuluyordu; girdi bekleyen araçlar takılı kalıyordu.
- İptal edilen komut "zaman aşımı" olarak bildiriliyordu; ağ araçları zaman aşımında arka planda çalışmaya devam ediyordu.
- RAM miktarı, Windows 11 adı, güvenlik duvarı ve Defender durumu yanlış gösterilebiliyordu.
- İşlem listesi, yolu okunamayan süreçleri göstermiyordu.
- Disk sağlığı sorgusu geçersizdi; veri yolu türü yanlış gösterilebiliyordu.
- Boşluk içeren grup üyeleri ikiye bölünüyordu.
- Servis başlatma/durdurma pencereyi donduruyordu ve yetki kontrolü yapmıyordu.
- Çıktı filtresi açıkken gelen satırlar kayboluyordu; seçim yokken favori düğmesi hata veriyordu.
- Site bağlantısı kenar çubuğundaki seçimi güncellemiyordu.
- WebView2 verisi Program Files yerine kullanıcı klasörüne yazılır.

### Security

- Sunucu adı doğrulaması `-t`, `/?`, `%PATH%` gibi parametre ve kabuk karakterlerini reddeder.
- Adı token, parola ya da anahtar içeren ortam değişkenleri maskeli gösterilir.
- Kritik Windows süreçleri sonlandırılamaz; PID başka bir sürece geçtiyse işlem yapılmaz.
- Kaldırma sırasında kurulum klasörünün tamamı değil, yalnızca uygulamanın kurduğu dosyalar silinir.

### Removed

- `net.exe` ayrıştırması, kullanılmayan dil anahtarları ve ağ araçlarındaki yinelenen DHCP düğmesi.

## [0.1.0] - 2026-09-07

İlk release: KtySoft Admin Toolbox v0.1.0.

### Added

- Hakkımızda sayfası başlığına tıklanabilir `ktysoft.com.tr` bağlantısı (sürüm numarasının altında).
- Kenar çubuğunda sürüm numarasının altında tıklanabilir `ktysoft.com.tr` bağlantısı.
- Site bağlantıları için uygulama içi gömülü WebView2 tarayıcı (harici pencere açılmaz).
- Standart Windows başlığı yerine arayüze gömülü modern başlık çubuğu (simge durumu / büyüt / kapat).
- Başlık çubuğunda program adı + sürüm gösterimi.
- Uygulama ikonu (`Resources/Icons/app.ico`, 16–256px) — exe ikonu ve başlık çubuğu simgesi olarak bağlı.
- `LICENSE` (MIT), `README.md`, `SECURITY.md`, `CONTRIBUTING.md`, `CHANGELOG.md`.

### Changed

- Uygulama görünen adı `KTYSoft AdminTools` → `KtySoft Admin Toolbox` (pencere başlığı, kenar çubuğu, Hakkımızda, `Product`).
- Log/rapor dosya adı önekleri `admintools-*` → `admintoolbox-*`.

### Fixed

- Aynı site bağlantısına tekrar tıklanınca gömülü tarayıcının yeniden gezinmesi.
- Kenar çubuğundan siteye tıklanıp Hakkımızda'ya gelindiğinde sayfanın önceden dolu adresi yüklemesi.

### Security

- Site bağlantıları harici tarayıcı yerine sabit URL'li (`https://ktysoft.com.tr`) gömülü tarayıcıda açılır; kullanıcı girdisi URL'ye dahil edilmez.

### Removed

- İçerik üst bilgi çubuğundaki yinelenen uygulama adı başlığı.
- Pencereyi saran dış çerçeve çizgisi.
