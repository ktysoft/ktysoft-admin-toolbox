# Contributing

## Development setup

1. Gereksinimler: Windows 10/11, [.NET 10 SDK](https://dotnet.microsoft.com/download/dotnet/10.0)
2. Repoyu klonlayın ve derleyin:
   ```powershell
   dotnet build KTYSoft.AdminTools.slnx -c Release
   dotnet test KTYSoft.AdminTools.slnx -c Release
   ```
3. IDE olarak Visual Studio 2022 (17.8+) veya Rider önerilir.

## Coding standards

- Mevcut kod stiline uyun; gereksiz abstraction, dosya ve dependency eklemeyin.
- İş mantığını UI katmanına gömmeyin (`Core` UI'dan bağımsız kalmalı).
- Nullable reference type kullanımını koruyun; `IDisposable` kaynakları dispose edin.
- Hataları sessizce yutmayın; kullanıcıya anlaşılır mesaj gösterin, tekniği loglayın.
- Yeni dependency öncesi gerekliliği, lisansı (MIT uyumlu olmalı) ve bakım durumunu değerlendirin.
- Source'a secret (API key, token, parola) **asla** koymayın.

## Branch strategy

- `main`: her zaman derlenebilir ve testleri geçen durumda tutulur.
- Özellik/düzeltme için `main`'den kısa ömürlü branch açın (`feature/...`, `fix/...`).
- Doğrudan `main`'e push yapmayın; Pull Request açın.

## Commit conventions

- Kısa, açıklayıcı mesajlar; gereksiz dosyaları (bin/obj, kullanıcı ayarları) commit etmeyin.
- Örnek: `Repair Center'a CHKDSK güvenli tarama eklendi`, `About sayfasındaki link gömülü tarayıcıya taşındı`.

## Pull Request requirements

- [ ] Release build başarılı, compiler warning yok
- [ ] İlgili testler geçiyor (`dotnet test`); yeni özellikte test eklendi
- [ ] Güvenlik etkisi değerlendirildi (girdi, dosya sistemi, process, network)
- [ ] Mevcut özelliklerde regression yok
- [ ] Gerekliyse README/CHANGELOG güncellendi
- [ ] `AGENTS.md` kurallarına uyuldu (dosya repo'ya eklenmez; `.gitignore`'da)

## Testing requirements

- Unit testler: command parser/validation, risk sınıflandırma, admin tespiti, history/favoriler, JSON serileştirme.
- Sistemi değiştirebilecek testler mock/test ortamında çalıştırılmalı; gerçek yıkıcı işlem testi yasaktır.
- Test çalıştırılamıyorsa PR açıklamasında nedeni belirtilmeli.
