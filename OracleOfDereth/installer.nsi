; Canonical installer for both release and local hot-reload builds.
Unicode true
RequestExecutionLevel admin
SetCompressor LZMA

!include "MUI2.nsh"
!include "LogicLib.nsh"

!define APPNAME "OracleOfDereth"
!define SOFTWARECOMPANY "AdvisEveldan"
!define VERSION "2.5.0.0"
!define APPGUID "{153809C7-5D30-12E1-8730-11111104AC1E}"
!define ASSEMBLY "OracleOfDereth.dll"
!define LOADER "OracleOfDereth.Loader.dll"
!define CLASSNAME "OracleOfDereth.LoaderCore"
!ifndef BUILDPATH
    !define BUILDPATH "..\bin\net48"
!endif
!ifndef INSTALLEROUTPUT
    !define INSTALLEROUTPUT "..\OracleOfDerethInstaller-${VERSION}-hotreload.exe"
!endif

Name "Oracle of Dereth ${VERSION} (hot reload)"
OutFile "${INSTALLEROUTPUT}"
InstallDir "C:\Games\Decal Plugins\${APPNAME}"
ShowInstDetails show

!define MUI_ABORTWARNING
!insertmacro MUI_PAGE_WELCOME
!insertmacro MUI_PAGE_DIRECTORY
!insertmacro MUI_PAGE_INSTFILES
!insertmacro MUI_PAGE_FINISH
!insertmacro MUI_UNPAGE_CONFIRM
!insertmacro MUI_UNPAGE_INSTFILES
!insertmacro MUI_LANGUAGE "English"

Var PreviousEnabled

Function .onInit
    SetRegView 32
    ; Follow the actual Decal registration when upgrading an existing install.
    ReadRegStr $0 HKLM "Software\Decal\Plugins\${APPGUID}" "Path"
    ${If} $0 != ""
        StrCpy $INSTDIR $0
    ${Else}
        ReadRegStr $0 HKLM "Software\${SOFTWARECOMPANY}\${APPNAME}" ""
        ${If} $0 != ""
            StrCpy $INSTDIR $0
        ${EndIf}
    ${EndIf}
    ClearErrors
    ReadRegDWORD $PreviousEnabled HKLM "Software\Decal\Plugins\${APPGUID}" "Enabled"
    ${If} ${Errors}
        StrCpy $PreviousEnabled 1
    ${EndIf}
FunctionEnd

Section "Oracle of Dereth" CoreSection
    SetRegView 32
    SetOverwrite on
    SetOutPath "$INSTDIR"
    ; The bootstrap is stable. Close clients before replacing its DLL; subsequent
    ; plugin-only updates are read from bytes and reload without a client restart.
    File "${BUILDPATH}\${LOADER}"
    File "${BUILDPATH}\OracleOfDereth.Loader.pdb"
    File "${BUILDPATH}\${ASSEMBLY}"
    File "${BUILDPATH}\OracleOfDereth.pdb"

    WriteRegStr HKLM "Software\${SOFTWARECOMPANY}\${APPNAME}" "" "$INSTDIR"
    WriteRegStr HKLM "Software\${SOFTWARECOMPANY}\${APPNAME}" "Version" "${VERSION}"

    ; Reuse the plugin's existing identity so enable/disable and lifecycle remain
    ; managed by Decal, with no second plugin or network filter to double-load it.
    WriteRegStr HKLM "Software\Decal\Plugins\${APPGUID}" "" "Oracle Of Dereth"
    WriteRegDWORD HKLM "Software\Decal\Plugins\${APPGUID}" "Enabled" $PreviousEnabled
    WriteRegStr HKLM "Software\Decal\Plugins\${APPGUID}" "Object" "${CLASSNAME}"
    WriteRegStr HKLM "Software\Decal\Plugins\${APPGUID}" "Assembly" "${LOADER}"
    WriteRegStr HKLM "Software\Decal\Plugins\${APPGUID}" "Path" "$INSTDIR"
    WriteRegStr HKLM "Software\Decal\Plugins\${APPGUID}" "Surrogate" "{71A69713-6593-47EC-0002-0000000DECA1}"
    WriteRegStr HKLM "Software\Decal\Plugins\${APPGUID}" "Uninstaller" "${APPNAME}"

    WriteRegStr HKLM "Software\Microsoft\Windows\CurrentVersion\Uninstall\${APPNAME}" "DisplayName" "Oracle of Dereth ${VERSION} (hot reload)"
    WriteRegStr HKLM "Software\Microsoft\Windows\CurrentVersion\Uninstall\${APPNAME}" "DisplayVersion" "${VERSION}"
    WriteRegStr HKLM "Software\Microsoft\Windows\CurrentVersion\Uninstall\${APPNAME}" "InstallLocation" "$INSTDIR"
    WriteRegStr HKLM "Software\Microsoft\Windows\CurrentVersion\Uninstall\${APPNAME}" "UninstallString" '$\"$INSTDIR\uninstall.exe$\"'
    WriteUninstaller "$INSTDIR\uninstall.exe"
SectionEnd

Function un.onInit
    SetRegView 32
FunctionEnd

Section Uninstall
    SetRegView 32
    DeleteRegKey HKLM "Software\${SOFTWARECOMPANY}\${APPNAME}"
    DeleteRegKey HKLM "Software\Decal\Plugins\${APPGUID}"
    DeleteRegKey HKLM "Software\Microsoft\Windows\CurrentVersion\Uninstall\${APPNAME}"
    Delete "$INSTDIR\uninstall.exe"
    Delete "$INSTDIR\${LOADER}"
    Delete "$INSTDIR\OracleOfDereth.Loader.pdb"
    Delete "$INSTDIR\${ASSEMBLY}"
    Delete "$INSTDIR\OracleOfDereth.pdb"
    ; Remove only an empty install directory; character settings and logs remain.
    RMDir "$INSTDIR"
SectionEnd
