; Builds the installer:  makensis installer/tidyshelf.nsi   (after publishing to ./publish)
; Installs for the current user only, so it never asks for an administrator.
Unicode true
!include "MUI2.nsh"
!ifndef VERSION
  !define VERSION "0.7.0"
!endif
!define UNINSTALL "Software\Microsoft\Windows\CurrentVersion\Uninstall\Tidyshelf"

Name "Tidyshelf"
OutFile "..\Tidyshelf-Setup.exe"
InstallDir "$LOCALAPPDATA\Programs\Tidyshelf"
RequestExecutionLevel user
SetCompressor /SOLID lzma
Icon "..\assets\tidyshelf.ico"
!define MUI_ICON "..\assets\tidyshelf.ico"
!define MUI_UNICON "..\assets\tidyshelf.ico"

!define MUI_FINISHPAGE_RUN "$INSTDIR\Tidyshelf.App.exe"
!define MUI_FINISHPAGE_RUN_TEXT "Open Tidyshelf"
!insertmacro MUI_PAGE_WELCOME
!insertmacro MUI_PAGE_LICENSE "..\LICENSE"
!insertmacro MUI_PAGE_INSTFILES
!insertmacro MUI_PAGE_FINISH
!insertmacro MUI_UNPAGE_CONFIRM
!insertmacro MUI_UNPAGE_INSTFILES
!insertmacro MUI_LANGUAGE "English"

; Asks a running copy to quit, which also brings back hidden desktop icons.
!macro CloseApp
  IfFileExists "$INSTDIR\Tidyshelf.App.exe" 0 +3
    ExecWait '"$INSTDIR\Tidyshelf.App.exe" --quit'
    Sleep 2000
!macroend

Section "Tidyshelf"
  !insertmacro CloseApp
  SetOutPath "$INSTDIR"
  File /r "..\publish\*.*"
  WriteUninstaller "$INSTDIR\Uninstall.exe"
  CreateShortcut "$SMPROGRAMS\Tidyshelf.lnk" "$INSTDIR\Tidyshelf.App.exe"
  CreateShortcut "$DESKTOP\Tidyshelf.lnk" "$INSTDIR\Tidyshelf.App.exe"
  WriteRegStr HKCU "${UNINSTALL}" "DisplayName" "Tidyshelf"
  WriteRegStr HKCU "${UNINSTALL}" "DisplayVersion" "${VERSION}"
  WriteRegStr HKCU "${UNINSTALL}" "DisplayIcon" "$INSTDIR\Tidyshelf.App.exe"
  WriteRegStr HKCU "${UNINSTALL}" "Publisher" "Ayeni Taiwo"
  WriteRegStr HKCU "${UNINSTALL}" "UninstallString" '"$INSTDIR\Uninstall.exe"'
  WriteRegDWORD HKCU "${UNINSTALL}" "NoModify" 1
  WriteRegDWORD HKCU "${UNINSTALL}" "NoRepair" 1
SectionEnd

Section "Uninstall"
  !insertmacro CloseApp
  ExecWait '"$INSTDIR\Tidyshelf.App.exe" --restore-icons'
  ExecWait '"$INSTDIR\Tidyshelf.App.exe" --restore-taskbar'
  DeleteRegValue HKCU "Software\Microsoft\Windows\CurrentVersion\Run" "Tidyshelf"
  DeleteRegKey HKCU "Software\Classes\Directory\Background\shell\Tidyshelf"
  DeleteRegKey HKCU "${UNINSTALL}"
  Delete "$SMPROGRAMS\Tidyshelf.lnk"
  Delete "$DESKTOP\Tidyshelf.lnk"
  ; Only the program. Boxes, notes and the private box stay in %APPDATA%\Tidyshelf.
  RMDir /r "$INSTDIR"
SectionEnd
