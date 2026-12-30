; KtySoft Admin Toolbox — NSIS kurulum scripti
; Kullanim:
;   dotnet publish src\KTYSoft.AdminTools\KTYSoft.AdminTools.csproj -c Release -r win-x64 --self-contained false -o "installer\app"
;   mkdir installer\output
;   makensis installer\KtySoft.AdminToolbox.Setup.nsi
; Cikti: installer\output\KtySoft.AdminToolbox-0.2.0-win-x64-Setup.exe

!define APP_NAME "KtySoft Admin Toolbox"
!define APP_EXE "KTYSoft.AdminTools.exe"
!define APP_VERSION "0.2.0"
!define APP_PUBLISHER "KTYSoft"
!define APP_URL "https://ktysoft.com.tr"
!define APP_ID "KtySoftAdminToolbox"
!define RUNTIME_URL "https://dotnet.microsoft.com/download/dotnet/10.0"

!include "MUI2.nsh"
!include "x64.nsh"

Unicode true
Name "${APP_NAME} ${APP_VERSION}"
OutFile "output\KtySoft.AdminToolbox-${APP_VERSION}-win-x64-Setup.exe"
InstallDir "$PROGRAMFILES64\KTYSoft\Admin Toolbox"
RequestExecutionLevel admin
SetCompressor /SOLID lzma
Icon "..\src\KTYSoft.AdminTools\Resources\Icons\app.ico"
UninstallIcon "..\src\KTYSoft.AdminTools\Resources\Icons\app.ico"

VIProductVersion "${APP_VERSION}.0"
VIAddVersionKey "ProductName" "${APP_NAME}"
VIAddVersionKey "CompanyName" "${APP_PUBLISHER}"
VIAddVersionKey "FileDescription" "${APP_NAME} Setup"
VIAddVersionKey "LegalCopyright" "Copyright (c) 2026 ${APP_PUBLISHER}"
VIAddVersionKey "FileVersion" "${APP_VERSION}"
VIAddVersionKey "ProductVersion" "${APP_VERSION}"

!define MUI_ABORTWARNING
!define MUI_ICON "..\src\KTYSoft.AdminTools\Resources\Icons\app.ico"
!define MUI_UNICON "..\src\KTYSoft.AdminTools\Resources\Icons\app.ico"
!define MUI_FINISHPAGE_RUN
!define MUI_FINISHPAGE_RUN_FUNCTION LaunchApp
!define MUI_FINISHPAGE_RUN_TEXT "$(TXT_RUN)"
!define MUI_FINISHPAGE_LINK "$(TXT_LINK)"
!define MUI_FINISHPAGE_LINK_LOCATION "${APP_URL}"

!insertmacro MUI_PAGE_WELCOME
!insertmacro MUI_PAGE_LICENSE "..\LICENSE"
!insertmacro MUI_PAGE_DIRECTORY
!insertmacro MUI_PAGE_INSTFILES
!insertmacro MUI_PAGE_FINISH

!insertmacro MUI_UNPAGE_CONFIRM
!insertmacro MUI_UNPAGE_INSTFILES

!insertmacro MUI_LANGUAGE "Turkish"
!insertmacro MUI_LANGUAGE "English"

LangString TXT_RUN ${LANG_TURKISH} "KtySoft Admin Toolbox'u çalıştır"
LangString TXT_RUN ${LANG_ENGLISH} "Run KtySoft Admin Toolbox"
LangString TXT_LINK ${LANG_TURKISH} "ktysoft.com.tr sitesini ziyaret et"
LangString TXT_LINK ${LANG_ENGLISH} "Visit ktysoft.com.tr"
LangString TXT_UNINSTALL ${LANG_TURKISH} "Kaldır"
LangString TXT_UNINSTALL ${LANG_ENGLISH} "Uninstall"
LangString TXT_X64 ${LANG_TURKISH} "Bu kurulum yalnızca 64 bit (x64) Windows'u destekler."
LangString TXT_X64 ${LANG_ENGLISH} "This setup supports 64-bit (x64) Windows only."
LangString TXT_RUNTIME ${LANG_TURKISH} ".NET 10 Desktop Runtime (x64) bulunamadı. Uygulamanın çalışması için gereklidir.$\n$\nEvet: indirme sayfası açılır ve kuruluma devam edilir.$\nHayır: kurulum iptal edilir."
LangString TXT_RUNTIME ${LANG_ENGLISH} ".NET 10 Desktop Runtime (x64) was not found. The application requires it.$\n$\nYes: open the download page and continue.$\nNo: cancel the setup."

; Kurulum yönetici olarak çalışır; uygulama explorer üzerinden normal yetkiyle açılır.
Function LaunchApp
  Exec '"$WINDIR\explorer.exe" "$INSTDIR\${APP_EXE}"'
FunctionEnd

; .NET 10 Desktop Runtime kontrolu (Microsoft.WindowsDesktop.App 10.x).
; Kayit: HKLM\SOFTWARE\dotnet\Setup\InstalledVersions\x64\sharedfx\Microsoft.WindowsDesktop.App
Function CheckDotNetRuntime
  Push $0
  Push $1
  Push $2
  StrCpy $2 0
  StrCpy $0 ""
  ${If} ${RunningX64}
    SetRegView 64
  ${EndIf}
  loop:
    EnumRegValue $0 HKLM "SOFTWARE\dotnet\Setup\InstalledVersions\x64\sharedfx\Microsoft.WindowsDesktop.App" $2
    StrCmp $0 "" missing
    StrCpy $1 $0 3
    StrCmp $1 "10." found
    IntOp $2 $2 + 1
    Goto loop
  found:
    SetRegView 32
    Pop $2
    Pop $1
    Pop $0
    Return
  missing:
    SetRegView 32
    Pop $2
    Pop $1
    Pop $0
    ; Sessiz kurulumda soru sorulmaz, kuruluma devam edilir.
    IfSilent done
    MessageBox MB_YESNO|MB_ICONEXCLAMATION "$(TXT_RUNTIME)" IDYES openUrl IDNO cancel
    cancel:
      Abort
    openUrl:
      ExecShell "open" "${RUNTIME_URL}"
    done:
FunctionEnd

Function .onInit
  ${IfNot} ${RunningX64}
    MessageBox MB_OK|MB_ICONSTOP "$(TXT_X64)" /SD IDOK
    Abort
  ${EndIf}
  Call CheckDotNetRuntime
FunctionEnd

Section "Uygulama" SEC_APP
  SectionIn RO
  SetShellVarContext all
  SetRegView 64
  SetOutPath "$INSTDIR"
  File /r /x *.pdb "app\*.*"
  WriteUninstaller "$INSTDIR\Uninstall.exe"

  WriteRegStr HKLM "Software\Microsoft\Windows\CurrentVersion\Uninstall\${APP_ID}" "DisplayName" "${APP_NAME} ${APP_VERSION}"
  WriteRegStr HKLM "Software\Microsoft\Windows\CurrentVersion\Uninstall\${APP_ID}" "DisplayVersion" "${APP_VERSION}"
  WriteRegStr HKLM "Software\Microsoft\Windows\CurrentVersion\Uninstall\${APP_ID}" "Publisher" "${APP_PUBLISHER}"
  WriteRegStr HKLM "Software\Microsoft\Windows\CurrentVersion\Uninstall\${APP_ID}" "InstallLocation" "$INSTDIR"
  WriteRegStr HKLM "Software\Microsoft\Windows\CurrentVersion\Uninstall\${APP_ID}" "UninstallString" '"$INSTDIR\Uninstall.exe"'
  WriteRegStr HKLM "Software\Microsoft\Windows\CurrentVersion\Uninstall\${APP_ID}" "DisplayIcon" "$INSTDIR\${APP_EXE},0"
  WriteRegStr HKLM "Software\Microsoft\Windows\CurrentVersion\Uninstall\${APP_ID}" "URLInfoAbout" "${APP_URL}"
  WriteRegDWORD HKLM "Software\Microsoft\Windows\CurrentVersion\Uninstall\${APP_ID}" "NoModify" 1
  WriteRegDWORD HKLM "Software\Microsoft\Windows\CurrentVersion\Uninstall\${APP_ID}" "NoRepair" 1

  CreateDirectory "$SMPROGRAMS\${APP_NAME}"
  CreateShortcut "$SMPROGRAMS\${APP_NAME}\${APP_NAME}.lnk" "$INSTDIR\${APP_EXE}" "" "$INSTDIR\${APP_EXE},0"
  CreateShortcut "$SMPROGRAMS\${APP_NAME}\$(TXT_UNINSTALL).lnk" "$INSTDIR\Uninstall.exe"
  CreateShortcut "$DESKTOP\${APP_NAME}.lnk" "$INSTDIR\${APP_EXE}" "" "$INSTDIR\${APP_EXE},0"
SectionEnd

Section "Uninstall"
  SetShellVarContext all
  SetRegView 64
  Delete "$SMPROGRAMS\${APP_NAME}\${APP_NAME}.lnk"
  ; Dil kurulumdan sonra değişmiş olabilir; olası adların hepsi silinir (Kaldir: v0.1.0).
  Delete "$SMPROGRAMS\${APP_NAME}\Kaldir.lnk"
  Delete "$SMPROGRAMS\${APP_NAME}\Kaldır.lnk"
  Delete "$SMPROGRAMS\${APP_NAME}\Uninstall.lnk"
  RMDir "$SMPROGRAMS\${APP_NAME}"
  Delete "$DESKTOP\${APP_NAME}.lnk"
  Delete "$INSTDIR\Uninstall.exe"
  ; Kullanıcı mevcut bir klasöre kurmuş olabilir: yalnızca kurulan dosyalar silinir,
  ; klasör ancak boş kalırsa kaldırılır.
  Delete "$INSTDIR\KTYSoft.AdminTools.*"
  Delete "$INSTDIR\Microsoft.Web.WebView2.*"
  Delete "$INSTDIR\System.Management.dll"
  Delete "$INSTDIR\System.ServiceProcess.ServiceController.dll"
  Delete "$INSTDIR\WebView2Loader.dll"
  Delete "$INSTDIR\en\KTYSoft.AdminTools.resources.dll"
  RMDir "$INSTDIR\en"
  RMDir /r "$INSTDIR\runtimes\win"
  RMDir /r "$INSTDIR\runtimes\win-arm64"
  RMDir /r "$INSTDIR\runtimes\win-x64"
  RMDir /r "$INSTDIR\runtimes\win-x86"
  RMDir "$INSTDIR\runtimes"
  RMDir /r "$INSTDIR\${APP_EXE}.WebView2"
  RMDir "$INSTDIR"
  DeleteRegKey HKLM "Software\Microsoft\Windows\CurrentVersion\Uninstall\${APP_ID}"
SectionEnd
