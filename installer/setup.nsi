Unicode true
!include MUI2.nsh
!include x64.nsh
!include FileFunc.nsh
Var AutoUpdate
Name "LarpNaiki 0.1.3.5"
OutFile "LarpNaiki-Setup-0.1.3.5.exe"
RequestExecutionLevel user
InstallDir "$LOCALAPPDATA\Programs\Larpnaiki"
SetCompressor zlib
BrandingText "LarpNaiki   /   0.1.3.5"
VIProductVersion 0.1.3.5
VIAddVersionKey ProductName "LarpNaiki"
VIAddVersionKey FileDescription "LarpNaiki Setup"
VIAddVersionKey FileVersion "0.1.3.5"
VIAddVersionKey LegalCopyright "LarpNaiki contributors"
!define MUI_ICON "payload\LarpNaiki.ico"
!define MUI_UNICON "payload\LarpNaiki.ico"
!define MUI_WELCOMEPAGE_TITLE "Установка LarpNaiki"
!define MUI_WELCOMEPAGE_TEXT "Версия 0.1.3.5$\r$\n$\r$\nМастер установит лаунчер, ядро, шейдеры и бенчмарк VIrage для текущего пользователя.$\r$\n$\r$\nЗакройте лаунчер и игру. Для обновления оставьте выбранную папку. Папку Game укажите при первом запуске. Игра в комплект не входит."
!insertmacro MUI_PAGE_WELCOME
!insertmacro MUI_PAGE_DIRECTORY
!insertmacro MUI_PAGE_INSTFILES
!define MUI_FINISHPAGE_RUN "$INSTDIR\StartLarpNaiki.exe"
!define MUI_FINISHPAGE_RUN_TEXT "Открыть LarpNaiki"
!insertmacro MUI_PAGE_FINISH
!insertmacro MUI_UNPAGE_CONFIRM
!insertmacro MUI_UNPAGE_INSTFILES
!insertmacro MUI_LANGUAGE "Russian"
Function .onInit
  StrCpy $AutoUpdate 0
  ${GetParameters} $R0
  ClearErrors
  ${GetOptions} $R0 "/LARP_UPDATE" $R1
  IfErrors +3
  StrCpy $AutoUpdate 1
  Sleep 700
  ${IfNot} ${RunningX64}
    MessageBox MB_OK "Требуется Windows x64." /SD IDOK
    Abort
  ${EndIf}
  ReadRegStr $0 HKCU "Software\Microsoft\Windows\CurrentVersion\Uninstall\LarpnaikiFix1" "InstallLocation"
  StrCmp $0 "" +2
  StrCpy $INSTDIR $0
FunctionEnd
Section
  ReadRegStr $0 HKCU "Software\Microsoft\Windows\CurrentVersion\Uninstall\LarpnaikiFix1" "InstallLocation"
  StrCmp $0 "" check
  StrCmp $0 $INSTDIR check
  MessageBox MB_OK "Для смены папки сначала удалите прежнюю установку через параметры Windows." /SD IDOK
  Abort
check:
  IfFileExists "$INSTDIR\.larp-setup-fix1" ready
  IfFileExists "$INSTDIR\*.*" 0 ready
  MessageBox MB_OK "Выберите новую папку для LarpNaiki." /SD IDOK
  Abort
ready:
  ClearErrors
  IfFileExists "$INSTDIR\LarpNaiki.exe" 0 +3
  FileOpen $1 "$INSTDIR\LarpNaiki.exe" a
  IfErrors busy
  IfFileExists "$INSTDIR\LarpNaiki.exe" 0 +2
  FileClose $1
  ClearErrors
  IfFileExists "$INSTDIR\LarpNaiki-launcher.exe" 0 +3
  FileOpen $1 "$INSTDIR\LarpNaiki-launcher.exe" a
  IfErrors busy
  IfFileExists "$INSTDIR\LarpNaiki-launcher.exe" 0 +2
  FileClose $1
  Goto extract
busy:
  MessageBox MB_OK "Закройте игру и лаунчер, затем повторите установку." /SD IDOK
  SetErrorLevel 1
  Abort
extract:
  SetOutPath "$INSTDIR"
  ClearErrors
  FileOpen $0 "$INSTDIR\.larp-setup-fix1" w
  IfErrors failed
  FileClose $0
  File /r "payload\*.*"
  IfErrors failed
  ClearErrors
  ExecWait '"$INSTDIR\StartLarpNaiki.exe" --prepare-only' $0
  IfErrors failed
  StrCmp $0 0 success
failed:
  SetErrorLevel 1
  MessageBox MB_OK "Ошибка подготовки LarpNaiki. Проверьте права на запись и свободное место." /SD IDOK
  Abort
success:
  ReadRegStr $0 HKCU "Software\Microsoft\Windows\CurrentVersion\Uninstall\LarpnaikiFix1" "DisplayVersion"
  StrCmp $0 "0.1.1.1" 0 +3
  Delete "$SMPROGRAMS\LarpNaiki 0.1.1-pre Fix1.lnk"
  Delete "$DESKTOP\LarpNaiki 0.1.1-pre Fix1.lnk"
  StrCmp $0 "0.1.1.2" 0 +3
  Delete "$SMPROGRAMS\LarpNaiki 0.1.1-pre Render1.lnk"
  Delete "$DESKTOP\LarpNaiki 0.1.1-pre Render1.lnk"
  StrCmp $0 "0.1.1.3" 0 +3
  Delete "$SMPROGRAMS\Larpnaiki 0.1.1-pre Smooth1.lnk"
  Delete "$DESKTOP\Larpnaiki 0.1.1-pre Smooth1.lnk"
  StrCmp $0 "0.1.1.4" 0 +3
  Delete "$SMPROGRAMS\LarpNaiki 0.1.1-pre Brand1.lnk"
  Delete "$DESKTOP\LarpNaiki 0.1.1-pre Brand1.lnk"
  StrCmp $0 "0.1.1.5" 0 +4
  Delete "$SMPROGRAMS\LarpNaiki 0.1.1-pre Update1.lnk"
  Delete "$DESKTOP\LarpNaiki 0.1.1-pre Update1.lnk"
  Delete "$INSTDIR\source\LarpNaiki-Brand1-src.zip"
  StrCmp $0 "0.1.1" 0 +4
  Delete "$SMPROGRAMS\LarpNaiki 0.1.1.lnk"
  Delete "$DESKTOP\LarpNaiki 0.1.1.lnk"
  Delete "$INSTDIR\source\LarpNaiki-0.1.1-src.zip"
  StrCmp $0 "0.1.2" 0 +4
  Delete "$SMPROGRAMS\LarpNaiki 0.1.2.lnk"
  Delete "$DESKTOP\LarpNaiki 0.1.2.lnk"
  Delete "$INSTDIR\source\LarpNaiki-0.1.2-src.zip"
  StrCmp $0 "0.1.3-pre" 0 +4
  Delete "$SMPROGRAMS\LarpNaiki 0.1.3-pre.lnk"
  Delete "$DESKTOP\LarpNaiki 0.1.3-pre.lnk"
  Delete "$INSTDIR\source\LarpNaiki-0.1.3-pre-src.zip"
  StrCmp $0 "0.1.3-pre.2" 0 +4
  Delete "$SMPROGRAMS\LarpNaiki 0.1.3-pre.2.lnk"
  Delete "$DESKTOP\LarpNaiki 0.1.3-pre.2.lnk"
  Delete "$INSTDIR\source\LarpNaiki-0.1.3-pre.2-src.zip"
  StrCmp $0 "0.1.3-pre.3" 0 +4
  Delete "$SMPROGRAMS\LarpNaiki 0.1.3-pre.3.lnk"
  Delete "$DESKTOP\LarpNaiki 0.1.3-pre.3.lnk"
  Delete "$INSTDIR\source\LarpNaiki-0.1.3-pre.3-src.zip"
  StrCmp $0 "0.1.3-pre.4" 0 +4
  Delete "$SMPROGRAMS\LarpNaiki 0.1.3-pre.4.lnk"
  Delete "$DESKTOP\LarpNaiki 0.1.3-pre.4.lnk"
  Delete "$INSTDIR\source\LarpNaiki-0.1.3-pre.4-src.zip"
  WriteUninstaller "$INSTDIR\Uninstall.exe"
  WriteRegStr HKCU "Software\Microsoft\Windows\CurrentVersion\Uninstall\LarpnaikiFix1" "DisplayName" "LarpNaiki 0.1.3.5"
  WriteRegStr HKCU "Software\Microsoft\Windows\CurrentVersion\Uninstall\LarpnaikiFix1" "DisplayVersion" "0.1.3.5"
  WriteRegStr HKCU "Software\Microsoft\Windows\CurrentVersion\Uninstall\LarpnaikiFix1" "DisplayIcon" "$INSTDIR\StartLarpNaiki.exe"
  WriteRegStr HKCU "Software\Microsoft\Windows\CurrentVersion\Uninstall\LarpnaikiFix1" "InstallLocation" "$INSTDIR"
  WriteRegStr HKCU "Software\Microsoft\Windows\CurrentVersion\Uninstall\LarpnaikiFix1" "UninstallString" '"$INSTDIR\Uninstall.exe"'
  WriteRegDWORD HKCU "Software\Microsoft\Windows\CurrentVersion\Uninstall\LarpnaikiFix1" "NoModify" 1
  WriteRegDWORD HKCU "Software\Microsoft\Windows\CurrentVersion\Uninstall\LarpnaikiFix1" "NoRepair" 1
  WriteRegDWORD HKCU "Software\Microsoft\Windows\CurrentVersion\Uninstall\LarpnaikiFix1" "EstimatedSize" 140866
  CreateShortcut "$SMPROGRAMS\LarpNaiki 0.1.3.5.lnk" "$INSTDIR\StartLarpNaiki.exe"
  CreateShortcut "$DESKTOP\LarpNaiki 0.1.3.5.lnk" "$INSTDIR\StartLarpNaiki.exe"
  StrCmp $AutoUpdate 1 0 +2
  Exec '"$INSTDIR\StartLarpNaiki.exe" --skip-update'

SectionEnd
Section "Uninstall"
  IfFileExists "$INSTDIR\.larp-setup-fix1" +2
  Abort
  ReadRegStr $0 HKCU "Software\Microsoft\Windows\CurrentVersion\Uninstall\LarpnaikiFix1" "InstallLocation"
  StrCmp $0 $INSTDIR +2
  Abort
  Delete "$SMPROGRAMS\LarpNaiki 0.1.3.5.lnk"
  Delete "$DESKTOP\LarpNaiki 0.1.3.5.lnk"
  !include remove-files.nsh
  IfFileExists "$INSTDIR\launcher-config.json" +2
  Delete "$INSTDIR\.larp-setup-fix1"
  Delete "$INSTDIR\Uninstall.exe"
  RMDir "$INSTDIR"
  DeleteRegKey HKCU "Software\Microsoft\Windows\CurrentVersion\Uninstall\LarpnaikiFix1"
SectionEnd





