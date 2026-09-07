; KtySoft Admin Toolbox — NSIS kurulum scripti
; Kullanim:
;   dotnet publish src\KTYSoft.AdminTools\KTYSoft.AdminTools.csproj -c Release -r win-x64 --self-contained false -o "installer\app"
;   makensis installer\KtySoft.AdminToolbox.Setup.nsi
; Cikti: installer\output\KtySoft.AdminToolbox-0.1.0-win-x64-Setup.exe

!define APP_NAME "KtySoft Admin Toolbox"
!define APP_EXE "KTYSoft.AdminTools.exe"
!define APP_VERSION "0.1.0"
!define APP_PUBLISHER "KTYSoft"
!define APP_URL "https://ktysoft.com.tr"
!define APP_ID "KtySoftAdminToolbox"
!define RUNTIME_URL "https://dotnet.microsoft.com/download/dotnet/10.0"

!include "MUI2.nsh"
!include "x64.nsh"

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
!define MUI_FINISHPAGE_RUN "$INSTDIR\${APP_EXE}"
!define MUI_FINISHPAGE_RUN_TEXT "KtySoft Admin Toolbox'u calistir"
!define MUI_FINISHPAGE_LINK "ktysoft.com.tr sitesini ziyaret et"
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
    MessageBox MB_YESNO|MB_ICONEXCLAMATION ".NET 10 Desktop Runtime (x64) bulunamadi. Bu paket framework-dependent oldugu icin runtime gereklidir.$\n$\nEvet: indirme sayfasi acilir ve kuruluma devam edilir.$\nHayir: kurulum iptal edilir." IDYES openUrl IDNO cancel
    cancel:
      Abort ".NET 10 Desktop Runtime gerekli. Kurulum iptal edildi."
    openUrl:
      ExecShell "open" "${RUNTIME_URL}"
FunctionEnd

Function .onInit
  ${IfNot} ${RunningX64}
    MessageBox MB_OK|MB_ICONSTOP "Bu kurulum yalnizca 64-bit (x64) Windows'u destekler."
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
  CreateShortcut "$SMPROGRAMS\${APP_NAME}\Kaldir.lnk" "$INSTDIR\Uninstall.exe"
  CreateShortcut "$DESKTOP\${APP_NAME}.lnk" "$INSTDIR\${APP_EXE}" "" "$INSTDIR\${APP_EXE},0"
SectionEnd

Section "Uninstall"
  SetShellVarContext all
  SetRegView 64
  Delete "$SMPROGRAMS\${APP_NAME}\${APP_NAME}.lnk"
  Delete "$SMPROGRAMS\${APP_NAME}\Kaldir.lnk"
  RMDir "$SMPROGRAMS\${APP_NAME}"
  Delete "$DESKTOP\${APP_NAME}.lnk"
  Delete "$INSTDIR\Uninstall.exe"
  RMDir /r "$INSTDIR"
  DeleteRegKey HKLM "Software\Microsoft\Windows\CurrentVersion\Uninstall\${APP_ID}"
SectionEnd
