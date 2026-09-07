# KTYSoft AdminTools

## Proje Tanımı

**KTYSoft AdminTools**, Windows sistem yöneticileri, IT destek personeli, teknik servis çalışanları ve ileri seviye Windows kullanıcıları için geliştirilen açık kaynak bir Windows yönetim ve teşhis aracıdır.

Amaç; Windows üzerinde sık kullanılan:

* CMD komutlarını
* PowerShell komutlarını
* Windows yönetim araçlarını
* Network araçlarını
* Disk ve depolama araçlarını
* Servis yönetimini
* Kullanıcı ve grup yönetimini
* Sistem bilgilerini
* Windows onarım araçlarını
* Tanılama işlemlerini

tek ve modern bir arayüz altında toplamaktır.

Proje **KTYSoft açık kaynak geliştirme standartlarına** uygun geliştirilecektir.

---

# 1. TEMEL GELİŞTİRME PRENSİPLERİ

AI, projede herhangi bir kod yazmadan veya mevcut kodu değiştirmeden önce mevcut proje yapısını analiz etmelidir.

### Zorunlu kurallar

* Mevcut çalışan özellikler gereksiz yere değiştirilmemelidir.
* Yeni özellikler mevcut mimariyi bozmayacak şekilde eklenmelidir.
* Kod modüler ve test edilebilir olmalıdır.
* SOLID prensipleri uygulanmalıdır.
* Gereksiz abstraction oluşturulmamalıdır.
* Duplicate koddan kaçınılmalıdır.
* Magic number ve magic string kullanılmamalıdır.
* Hatalar sessizce yutulmamalıdır.
* Exception handling uygulanmalıdır.
* Kullanıcıya teknik hata mesajı yerine anlaşılır açıklamalar gösterilmelidir.
* İş mantığı UI katmanına gömülmemelidir.
* Asenkron işlemler UI thread'ini bloklamamalıdır.
* Uzun süren komutlarda cancellation desteği düşünülmelidir.
* Uygulama Windows ortamına uygun geliştirilmelidir.
* Admin yetkisi gerektiren işlemler açıkça belirtilmelidir.
* Tehlikeli işlemler kullanıcı onayı olmadan çalıştırılmamalıdır.

---

# 2. TEKNOLOJİ

Tercih edilen teknoloji:

* C#
* Modern .NET
* Windows Desktop
* WinUI 3 veya mevcut proje mimarisine uygun WPF

AI, mevcut projede teknoloji seçilmişse gereksiz yere framework değiştirmemelidir.

Öncelik:

1. Mevcut mimariyi koru.
2. Eksik mimari varsa sade ve sürdürülebilir bir yapı oluştur.
3. Gereksiz bağımlılık ekleme.

---

# 3. ÖNERİLEN PROJE MİMARİSİ

Önerilen yapı:

```text
KTYSoft.AdminTools
│
├── Core
│   ├── CommandExecution
│   ├── SystemInformation
│   ├── Networking
│   ├── Storage
│   ├── Services
│   ├── Users
│   └── Diagnostics
│
├── UI
│   ├── Views
│   ├── ViewModels
│   └── Components
│
├── Commands
│   ├── System
│   ├── Network
│   ├── Storage
│   ├── Repair
│   ├── Security
│   └── WindowsTools
│
├── Data
│   └── Commands
│
├── Services
│
├── Tests
│
└── Resources
```

Bu yapı mevcut proje farklıysa birebir uygulanmak zorunda değildir.

---

# 4. GÖREV DURUM SİSTEMİ

Her görev aşağıdaki durumlardan biriyle takip edilmelidir:

* `[ ]` Bekliyor
* `[-]` Devam ediyor
* `[x]` Tamamlandı
* `[!]` Engellendi
* `[?]` Karar gerekiyor

Bir görev tamamlandığında ilgili checkbox `[x]` yapılmalıdır.

---

# V1 — ADMIN TOOLBOX

# 5. V1 — TEMEL UYGULAMA

## TASK-001 — Proje mimarisini analiz et

* [ ] Mevcut proje yapısını analiz et.
* [ ] Kullanılan .NET sürümünü belirle.
* [ ] UI framework'ünü belirle.
* [ ] Mevcut dependency'leri incele.
* [ ] Mevcut mimariyi dokümante et.
* [ ] Geliştirme için önerilen mimariyi belirle.

AI mevcut proje varsa önce bunu yapmalıdır.

---

## TASK-002 — Ana Dashboard

Ana ekran oluştur.

Gösterilecek bilgiler:

* Bilgisayar adı
* Windows sürümü
* Windows build
* CPU
* RAM
* Sistem mimarisi
* Uptime
* Aktif kullanıcı
* Yerel IP
* MAC adresi
* Disk kullanım özeti
* Network bağlantı durumu
* Firewall durumu
* Windows Defender durumu
* Administrator yetkisi

Dashboard açılışta gereksiz şekilde sistemi yormamalıdır.

---

# 6. TASK-003 — Windows Tools

Windows'un sık kullanılan yönetim araçlarına hızlı erişim oluştur.

Araçlar:

```text
Computer Management
Device Manager
Disk Management
Event Viewer
Services
Task Scheduler
Registry Editor
Local Security Policy
Group Policy Editor
System Configuration
System Information
Resource Monitor
Performance Monitor
Windows Firewall
```

Örnek executable/command:

```text
compmgmt.msc
devmgmt.msc
diskmgmt.msc
eventvwr.msc
services.msc
taskschd.msc
regedit.exe
secpol.msc
gpedit.msc
msconfig
msinfo32
resmon
perfmon
wf.msc
```

Bir araç mevcut Windows sürümünde bulunmuyorsa uygulama çökmemelidir.

Kullanıcıya anlaşılır hata gösterilmelidir.

---

# 7. TASK-004 — Command Library

Komutları kod içine hard-code etmek yerine merkezi bir veri yapısı oluştur.

Tercih:

```text
JSON
```

Örnek:

```json
{
  "name": "Flush DNS",
  "category": "Network",
  "command": "ipconfig /flushdns",
  "shell": "cmd",
  "description": "Clears the Windows DNS resolver cache.",
  "risk": "safe",
  "requiresAdmin": false
}
```

Komut modeli aşağıdaki alanları desteklemelidir:

* id
* name
* category
* description
* command
* shell
* risk
* requiresAdmin
* requiresRestart
* tags
* documentation

---

# 8. TASK-005 — CMD Komutları

En az aşağıdaki komutları ekle:

### System

```text
systeminfo
hostname
ver
whoami
whoami /all
set
```

### Network

```text
ipconfig
ipconfig /all
ipconfig /flushdns
ipconfig /release
ipconfig /renew
ping
tracert
pathping
nslookup
arp
route
netstat
getmac
```

### Users

```text
net user
net localgroup
whoami
whoami /all
```

### Storage

```text
chkdsk
fsutil
mountvol
defrag
```

### Repair

```text
sfc /scannow
DISM /Online /Cleanup-Image /CheckHealth
DISM /Online /Cleanup-Image /ScanHealth
DISM /Online /Cleanup-Image /RestoreHealth
```

---

# 9. TASK-006 — PowerShell Komutları

En az:

```powershell
Get-ComputerInfo
Get-CimInstance
Get-Process
Get-Service
Get-NetAdapter
Get-NetIPConfiguration
Get-NetTCPConnection
Get-NetRoute
Get-NetIPAddress
Get-Disk
Get-Partition
Get-Volume
Get-PhysicalDisk
Get-LocalUser
Get-LocalGroup
Test-NetConnection
Resolve-DnsName
Get-WinEvent
```

Komutların açıklamaları ve kullanım amaçları gösterilmelidir.

---

# 10. TASK-007 — Network Toolbox

Network bölümü oluştur.

Fonksiyonlar:

* IP Configuration
* Ping
* DNS Lookup
* Trace Route
* Port Test
* ARP Table
* Route Table
* Active Connections
* Network Adapters
* DNS Cache
* DHCP Information

### Port Test

Kullanıcı:

```text
Host: example.com
Port: 443
```

girerek TCP bağlantısını test edebilmeli.

Sonuç:

```text
OPEN
CLOSED
TIMEOUT
ERROR
```

olarak gösterilmelidir.

---

# 11. TASK-008 — Service Manager

Windows servislerini listele.

Kolonlar:

```text
Name
Display Name
Status
Startup Type
```

İşlemler:

```text
Start
Stop
Restart
Refresh
Open Services
```

Riskli servis işlemlerinde kullanıcıdan onay alınmalıdır.

---

# 12. TASK-009 — Process Manager

Process listesini göster.

Bilgiler:

```text
Process Name
PID
CPU
Memory
Path
User
```

İşlemler:

```text
Refresh
Kill Process
Open File Location
```

Process sonlandırma işlemi için onay mekanizması kullanılmalıdır.

---

# 13. TASK-010 — Storage Manager

Disk bilgilerini göster:

```text
Disk
Model
Capacity
Bus Type
Health
```

Volume bilgileri:

```text
Drive
File System
Total Space
Free Space
Used Space
```

Windows Disk Management aracına hızlı erişim ekle.

---

# 14. TASK-011 — User & Group Tools

Local kullanıcıları göster.

Bilgiler:

```text
Username
Enabled
Description
Last Login
```

Local Groups:

```text
Administrators
Users
Guests
Remote Desktop Users
```

Kullanıcı ve grup yönetimi için Windows'un ilgili araçlarına hızlı erişim sağla.

Tehlikeli değişiklikler ilk sürümde doğrudan yapılmamalıdır.

---

# 15. TASK-012 — Windows Repair Center

Repair bölümü oluştur.

Fonksiyonlar:

### SFC

```text
sfc /scannow
```

### DISM CheckHealth

```text
DISM /Online /Cleanup-Image /CheckHealth
```

### DISM ScanHealth

```text
DISM /Online /Cleanup-Image /ScanHealth
```

### DISM RestoreHealth

```text
DISM /Online /Cleanup-Image /RestoreHealth
```

### CHKDSK

Güvenli tarama:

```text
chkdsk C: /scan
```

### Network Reset

```text
netsh winsock reset
netsh int ip reset
```

Her işlem:

* Açıklama
* Risk seviyesi
* Admin gereksinimi
* Restart gereksinimi

göstermelidir.

---

# 16. TASK-013 — Command Runner

Güvenli bir command execution sistemi oluştur.

Gereksinimler:

* stdout yakalama
* stderr yakalama
* exit code
* process status
* timeout
* cancellation
* encoding yönetimi
* hata yönetimi

Çıktı:

```text
STDOUT
STDERR
EXIT CODE
DURATION
```

olarak gösterilebilmelidir.

---

# 17. TASK-014 — Admin Detection

Uygulamanın administrator olarak çalışıp çalışmadığını belirle.

UI'da:

```text
Administrator: YES
```

veya:

```text
Administrator: NO
```

göster.

Admin gerektiren işlem yapılmak istendiğinde:

```text
This operation requires administrator privileges.

[Restart as Administrator]
[Cancel]
```

göster.

---

# 18. TASK-015 — Search

Global arama sistemi oluştur.

Arama:

* Komut adı
* Açıklama
* Kategori
* Tag
* Windows Tool adı

üzerinden yapılabilmelidir.

Örneğin:

```text
dns
```

arama sonucu:

```text
Flush DNS
DNS Lookup
DNS Configuration
Resolve-DnsName
```

olmalıdır.

---

# 19. TASK-016 — Favorites

Kullanıcı komutları favorilere ekleyebilmeli.

Favoriler kalıcı olarak saklanmalıdır.

---

# 20. TASK-017 — Command History

Çalıştırılan komutların geçmişini tut.

Bilgiler:

```text
Date
Command
Category
Exit Code
Duration
```

Kullanıcı geçmişi temizleyebilmelidir.

---

# 21. TASK-018 — Output Viewer

Komut çıktısını profesyonel şekilde göster.

Özellikler:

```text
Copy
Select All
Clear
Save Output
Search
```

Çıktı renkleri semantik olarak kullanılabilir:

```text
Success
Warning
Error
Information
```

---

# 22. TASK-019 — Environment Variables

Windows Environment Variables bölümünü ekle.

Göster:

```text
User Variables
System Variables
PATH
```

İşlemler:

```text
Copy
Open Environment Variables
```

İlk sürümde doğrudan PATH düzenleme zorunlu değildir.

---

# V1 GÜVENLİK GEREKSİNİMLERİ

# 23. TASK-020 — Command Security

Bu proje administrator yetkisiyle komut çalıştırabildiği için güvenlik kritik önceliktir.

Aşağıdaki prensipler uygulanmalıdır:

* Kullanıcı girdisi doğrudan shell command olarak çalıştırılmamalıdır.
* Komut enjeksiyonuna karşı önlem alınmalıdır.
* Hazır komutlar whitelist mantığıyla yönetilmelidir.
* Parametreler güvenli şekilde validate edilmelidir.
* Tehlikeli komutlar açıkça işaretlenmelidir.
* Admin gerektiren işlemler belirtilmelidir.
* Destructive işlemler confirmation istemelidir.

Risk seviyeleri:

```text
SAFE
WARNING
DANGEROUS
```

---

# 24. TASK-021 — Dangerous Command Protection

Aşağıdaki tür işlemler ekstra korumalı olmalıdır:

```text
format
diskpart
reg delete
net user ... /delete
Remove-Item
Stop-Service
taskkill
bcdedit
cipher /w
```

Tehlikeli komutlar:

1. Risk açıklaması göstermeli.
2. Kullanıcı onayı istemeli.
3. Mümkünse dry-run veya preview sağlamalı.
4. Yanlış parametreleri engellemeli.

---

# 25. TASK-022 — Logging

Uygulamanın kendi log sistemi oluşturulmalıdır.

Log seviyeleri:

```text
Debug
Information
Warning
Error
Critical
```

Loglara:

* uygulama hataları
* command execution hataları
* tool launch hataları

yazılmalıdır.

Gereksiz şekilde hassas kullanıcı verisi loglanmamalıdır.

---

# 26. TASK-023 — Privacy

Uygulama varsayılan olarak kullanıcı verilerini dışarı göndermemelidir.

İlk sürüm:

* Telemetry yok.
* Analytics yok.
* Reklam yok.
* Kullanıcı verisi toplama yok.
* Harici sunucu zorunluluğu yok.

Uygulama mümkün olduğunca offline çalışmalıdır.

---

# V2 — ADMIN TOOLKIT

# 27. TASK-024 — Event Log Viewer

Windows Event Log görüntüleme sistemi oluştur.

Loglar:

```text
Application
System
Security
```

Filtreler:

```text
Critical
Error
Warning
Information
```

Zaman filtresi:

```text
Last Hour
Last 6 Hours
Last 24 Hours
Last 7 Days
Custom
```

---

# 28. TASK-025 — Advanced System Information

Detaylı sistem bilgisi:

```text
CPU
GPU
RAM
Motherboard
BIOS
Windows
Network
Storage
Security
```

bilgilerini göster.

---

# 29. TASK-026 — Network Diagnostics

Otomatik network diagnosis oluştur.

Kontroller:

```text
Network Adapter
IP Configuration
Default Gateway
DNS
Internet Connectivity
```

Örneğin:

```text
Network Adapter       PASS
IP Configuration      PASS
Gateway               PASS
DNS                   FAIL
Internet              FAIL
```

Ardından öneri:

```text
Possible cause:
DNS resolution failure.

Recommended actions:
Flush DNS
Test DNS
Check DNS Configuration
```

---

# 30. TASK-027 — Performance Diagnostics

Sistem performansını analiz et.

Kontroller:

```text
CPU Usage
Memory Usage
Disk Usage
Network Usage
Processes
Startup Apps
```

Aşırı kullanım durumlarını belirle.

Örnek:

```text
Memory Usage: 94% WARNING
Disk Usage: 100% CRITICAL
CPU Usage: 22% OK
```

---

# 31. TASK-028 — Report Generator

Sistem raporu oluştur.

Rapor:

```text
System Information
Hardware
Network
Storage
Services
Processes
Security
Errors
```

içermelidir.

Export:

```text
TXT
JSON
HTML
```

formatlarını destekleyebilir.

---

# 32. TASK-029 — Startup Manager

Windows başlangıç programlarını göster.

Bilgiler:

```text
Application
Publisher
Location
Enabled
```

İlk sürümde yalnızca görüntüleme yapılabilir.

Değişiklik yapılacaksa ayrıca confirmation kullanılmalıdır.

---

# 33. TASK-030 — Security Overview

Temel Windows güvenlik durumunu göster:

```text
Windows Firewall
Microsoft Defender
Windows Update
UAC
BitLocker
Secure Boot
```

Durum:

```text
Enabled
Disabled
Unknown
```

şeklinde göster.

Bu bölüm güvenlik ürünü gibi davranmamalıdır; yalnızca sistem durumunu raporlamalıdır.

---

# V3 — INTELLIGENT DIAGNOSTICS

# 34. TASK-031 — Diagnostic Wizard

Kullanıcı problemini seçebilmeli:

```text
Internet is not working
Computer is slow
DNS is not working
Disk is slow
Windows has errors
Application is crashing
```

Uygulama otomatik kontroller gerçekleştirmeli.

Sonuç:

```text
Problem
Evidence
Possible Cause
Recommended Action
```

şeklinde sunulmalıdır.

---

# 35. TASK-032 — Repair Wizard

Örneğin:

```text
Windows Problems
```

seçildiğinde:

```text
1. Check System Files
2. Check Component Store
3. Check Disk
4. Check Services
5. Check Windows Update
```

kontrollerini yapabilmeli.

Her işlemden önce kullanıcıya ne yapılacağı açıklanmalıdır.

---

# 36. TASK-033 — Network Repair Wizard

Network problemi için:

```text
Adapter Check
IP Check
Gateway Check
DNS Check
Ping Gateway
Ping Internet
DNS Resolution
```

testlerini sırayla gerçekleştir.

Problemi mümkün olduğunca izole et.

---

# 37. TASK-034 — Knowledge Base

Her komut ve araç için açıklama ekle.

Örnek:

```text
Flush DNS

Command:
ipconfig /flushdns

Purpose:
Clears the local DNS resolver cache.

Requires Administrator:
No

Restart Required:
No

Risk:
Safe
```

---

# 38. TASK-035 — Custom Commands

Kullanıcı kendi komutlarını ekleyebilmeli.

Örnek:

```text
Name:
Restart Print Spooler

Command:
Restart-Service Spooler

Category:
Services
```

Custom command sistemi güvenlik açısından sandbox/validation mantığıyla tasarlanmalıdır.

---

# 39. TASK-036 — Import / Export

Kullanıcı:

```text
Favorites
Custom Commands
Settings
```

verilerini export/import edebilmeli.

Format:

```text
JSON
```

---

# TESTLER

# 40. TASK-037 — Unit Tests

Aşağıdaki bileşenler test edilmelidir:

* Command parser
* Command validation
* Risk classification
* Admin detection
* System information
* Network diagnostics
* Command history
* Favorites
* JSON serialization
* Configuration

---

# 41. TASK-038 — Integration Tests

Test edilmesi gerekenler:

* Command execution
* Windows tool launch
* PowerShell execution
* CMD execution
* Output capture
* Error capture
* Exit code handling

Gerçek sistemi değiştirebilecek testler güvenli mock/test ortamında çalıştırılmalıdır.

---

# 42. TASK-039 — Error Handling

Aşağıdaki durumlarda uygulama çökmemelidir:

* Komut bulunamaması
* Windows aracının bulunamaması
* Access Denied
* Administrator yetkisi olmaması
* Timeout
* Process kapanması
* Invalid arguments
* PowerShell hatası
* CMD hatası
* JSON bozukluğu

Her durumda kullanıcıya anlaşılır mesaj gösterilmelidir.

---

# DOCUMENTATION

# 43. TASK-040 — README

README aşağıdakileri içermeli:

```text
Project Description
Features
Requirements
Installation
Build
Development
Architecture
Security
Contributing
License
```

---

# 44. TASK-041 — SECURITY.md

Security policy oluştur.

İçerik:

* Güvenlik açığı bildirme
* Desteklenen sürümler
* Güvenlik prensipleri
* Tehlikeli komut politikası

---

# 45. TASK-042 — CONTRIBUTING.md

Katkı sağlamak isteyen geliştiriciler için:

* Development setup
* Coding standards
* Branch strategy
* Commit conventions
* Pull Request requirements
* Testing requirements

belirlenmelidir.

---

# 46. TASK-043 — CHANGELOG

Sürümler:

```text
Unreleased
Added
Changed
Fixed
Security
Removed
```

formatında takip edilmelidir.

---

# OPEN SOURCE

# 47. TASK-044 — License

Proje MIT License ile yayınlanacaktır.

Lisans bilgileri:

* LICENSE
* README
* kaynak dosyalarında gerekli copyright/header bilgileri

uygun şekilde hazırlanmalıdır.

---

# 48. TASK-045 — Third-Party Dependencies

Her dependency için:

* Lisans
* Versiyon
* Kullanım amacı

belirlenmelidir.

MIT lisansı ile uyumlu olmayan dependency eklenmeden önce değerlendirme yapılmalıdır.

---

# RELEASE

# 49. TASK-046 — Build

Release build oluştur.

Kontroller:

```text
Build succeeds
Tests pass
No compiler warnings where reasonably avoidable
No debug configuration
No development secrets
```

---

# 50. TASK-047 — Versioning

Semantic Versioning kullan:

```text
MAJOR.MINOR.PATCH
```

Örneğin:

```text
0.1.0
0.2.0
1.0.0
```

---

# 51. TASK-048 — Release Checklist

Release öncesi:

```text
[ ] Build
[ ] Unit Tests
[ ] Integration Tests
[ ] Security Review
[ ] Dependency Review
[ ] README Updated
[ ] CHANGELOG Updated
[ ] Version Updated
[ ] LICENSE Present
[ ] No secrets
[ ] No debug code
[ ] No unnecessary telemetry
```

---

# AI DEVELOPMENT WORKFLOW

AI bu projede görevleri rastgele gerçekleştirmemelidir.

Her görev için:

## 1. Analyze

Mevcut kodu ve mimariyi incele.

## 2. Plan

Değiştirilecek dosyaları ve yaklaşımı belirle.

## 3. Implement

Minimum gerekli değişiklikleri yap.

## 4. Test

İlgili testleri çalıştır.

## 5. Review

Güvenlik ve regression kontrolü yap.

## 6. Document

Gerekliyse README/CHANGELOG/dokümantasyonu güncelle.

## 7. Mark Complete

Görev gerçekten tamamlandıysa checkbox'ı `[x]` yap.

---

# AI İÇİN KRİTİK KURALLAR

AI aşağıdaki işlemleri yapmamalıdır:

* Gereksiz framework değiştirmek
* Çalışan kodu gereksiz yere yeniden yazmak
* Kullanıcıdan habersiz destructive command çalıştırmak
* Disk formatlamak
* Disk bölümünü değiştirmek
* Registry üzerinde tehlikeli değişiklik yapmak
* Kullanıcı hesaplarını silmek
* Güvenlik ayarlarını kapatmak
* Firewall'u kapatmak
* Defender'ı kapatmak
* Gerçek kullanıcı verisini silmek
* Gizli bilgileri loglamak
* API key/password/token repository'ye koymak
* Dependency'leri gereksiz yere artırmak
* Test edilmemiş büyük çaplı refactoring yapmak

---

# GELİŞTİRME FELSEFESİ

Bu proje yalnızca komutları tek bir yerde toplamayı amaçlamaz.

Uzun vadeli hedef:

> **Windows sistem yöneticisinin günlük işlerinde ihtiyaç duyduğu araçları tek bir modern, güvenli ve açık kaynak uygulamada birleştirmek.**

Öncelikler:

```text
1. Reliability
2. Security
3. Usability
4. Maintainability
5. Performance
6. Extensibility
```

Bir özellik bu prensiplerden birini ciddi şekilde ihlal ediyorsa uygulanmadan önce mimari olarak değerlendirilmelidir.

---

# İLK GELİŞTİRME SIRASI

AI ilk aşamada aşağıdaki sırayı takip etmelidir:

```text
TASK-001
TASK-002
TASK-003
TASK-004
TASK-005
TASK-006
TASK-007
TASK-008
TASK-009
TASK-010
TASK-011
TASK-012
TASK-013
TASK-014
TASK-015
TASK-016
TASK-017
TASK-018
TASK-019
TASK-020
TASK-021
TASK-022
TASK-023
```

Bu aşama tamamlanmadan V2'ye geçilmemelidir.

---

# DONE CRITERIA

Bir görev ancak aşağıdaki koşullar sağlandığında tamamlanmış kabul edilir:

```text
[ ] Kod implement edildi
[ ] Build başarılı
[ ] İlgili testler başarılı
[ ] Hata senaryoları kontrol edildi
[ ] Güvenlik kontrolü yapıldı
[ ] Mevcut özellikler bozulmadı
[ ] Gerekli dokümantasyon güncellendi
```

Sadece kod yazılmış olması görevin tamamlandığı anlamına gelmez.
