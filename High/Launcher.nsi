Unicode true
RequestExecutionLevel user
CRCCheck force
SetCompressor /FINAL zlib
SetDatablockOptimize off
Name "Cryptopiy | North Relay | High"
Caption "North Relay | High | Cryptopiy"
BrandingText "Cryptopiy   •   youtube.com/@cryptopiy_"
OutFile "High-NorthRelay-Win64.exe"
InstallDir "$LOCALAPPDATA\Cryptopiy\ETS2\High\v1.0"
ShowInstDetails nevershow
AutoCloseWindow true
AllowRootDirInstall false
WindowIcon on
Icon "${NSISDIR}\Contrib\Graphics\Icons\arrow-install.ico"
VIProductVersion "1.0.0.0"
VIAddVersionKey "ProductName" "North Relay | High"
VIAddVersionKey "FileDescription" "Cryptopiy • North Relay | Play / Играть"
VIAddVersionKey "FileVersion" "1.0.0"
VIAddVersionKey "CompanyName" "Cryptopiy"
VIAddVersionKey "LegalCopyright" "Copyright (c) 2026 Cryptopiy"
Page instfiles
LoadLanguageFile "${NSISDIR}\Contrib\Language files\English.nlf"
LoadLanguageFile "${NSISDIR}\Contrib\Language files\Russian.nlf"
LangString Heading ${LANG_ENGLISH} "Preparing the game. It will start automatically."
LangString Heading ${LANG_RUSSIAN} "Подготовка игры. Она откроется автоматически."
LangString Failure ${LANG_ENGLISH} "The game could not start. Check available disk space and close any running copy before retrying."
LangString Failure ${LANG_RUSSIAN} "Игра не запустилась. Проверьте свободное место на диске и закройте запущенную копию игры."
CompletedText "$(^Name)"
Section
  SetDetailsPrint textonly
  DetailPrint "$(Heading)"
  SetDetailsPrint none
  SetOutPath "$INSTDIR"
  SetOverwrite ifdiff
  File /r /x "test" /x "tests" /x "*.d.ts" "payload\*.*"
  SetOutPath "$INSTDIR"
  IfErrors failed
  Exec '"$INSTDIR\NorthRelay.exe"'
  IfErrors failed
  Goto done
  failed:
    MessageBox MB_OK|MB_ICONSTOP "$(Failure)"
    SetErrorLevel 1
    Abort
  done:
SectionEnd
