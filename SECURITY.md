# Security Policy

## Desteklenen sürümler

| Sürüm | Destek durumu |
| ----- | ------------- |
| 0.2.x | Destekleniyor |
| 0.1.x | Desteklenmiyor |

Yalnızca en güncel release güvenlik düzeltmeleri alır.

## Güvenlik açığı bildirme

Güvenlik açığı bulduysanız **lütfen herkese açık issue açmayın.**

- Tercih edilen yol: GitHub **Security Advisories** üzerinden gizli bildirim
- Alternatif: `info@ktysoft.com.tr` adresine e-posta (konu: `[SECURITY]`)

Bildirimde şunlar olsun: etkilenen sürüm, yeniden üretim adımları, olası etki.
Aldığımızı 7 gün içinde onaylar, düzeltme planını paylaşırız. Herkese açık
duyuru, düzeltme yayımlanana kadar ertelenir.

## Güvenlik prensipleri

- Kullanıcı girdisi **asla** doğrudan shell komutu olarak çalıştırılmaz. Komuta girebilen
  tek değer sunucu adıdır; yalnızca harf, rakam ve `. - _ :` kabul edilir.
- Hazır komutlar `commands.json` whitelist mantığıyla yönetilir; parametreler
  validate edilir.
- Admin gerektiren işlemler açıkça işaretlenir (`requiresAdmin`) ve uygulama
  yükseltilmemişse kullanıcı yönlendirilir.
- Tehlikeli/yıkıcı işlemler (`format`, `diskpart`, `reg delete`, `taskkill`
  vb.) risk açıklaması + kullanıcı onayı olmadan çalıştırılmaz.
- Source ve log'lara API key, token, parola gibi credential konulmaz.
- Telemetri, analytics, reklam ve harici veri gönderimi yoktur; uygulama
  çevrimdışı çalışır (tek istisna: kullanıcı isterse gömülü tarayıcıda açılan
  `https://ktysoft.com.tr` sayfası).

## Tehlikeli komut politikası

Komutlar `safe` / `warning` / `dangerous` olarak sınıflandırılır. `dangerous`
işlemler çalışmadan önce risk açıklaması gösterir ve onay ister. İlk sürümde
kullanıcı/grup ve güvenlik ayarlarında yıkıcı değişiklik yapılmaz; ilgili
bölümler yalnızca raporlama amaçlıdır.
