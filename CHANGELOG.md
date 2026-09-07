# Changelog

Biçim: `Unreleased` / `Added` / `Changed` / `Fixed` / `Security` / `Removed`.

## [Unreleased]

### Added

- NSIS tabanlı kurulum sihirbazı (`installer/KtySoft.AdminToolbox.Setup.nsi`):
  TR/EN dil, lisans sayfası, .NET 10 Desktop Runtime kontrolü, Başlat menüsü/Masaüstü
  kısayolları ve kaldırma kaydı. Çıktı: `KtySoft.AdminToolbox-0.1.0-win-x64-Setup.exe`.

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
