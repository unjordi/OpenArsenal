; Instalador de Windows x64 de OpenArsenal (NSIS). Por usuario, sin administrador. No trae datos originales: tras copiar el juego pide la copia de ARSENAL —
; Extended Power (arsenal2.adf, la carpeta instalada en un .zip) y la importa con el propio juego (OpenArsenal.exe --headless -- --importar).
; Lo arma herramientas/instalador-windows.sh con /DVERSION /DORIGEN /DSALIDA.
; En silencio: OpenArsenal-….exe /S /ADF=C:\ruta\arsenal2.adf [/D=C:\destino]; sale con 4 si la copia no sirve y con 5 si el juego no arrancó. Sin /ADF instala solo el juego, que pide la copia al abrir.
; /ACTUALIZAR=PID es como lo abre el propio juego (godot/Instalacion/Actualizador.cs): espera a que ese proceso termine, instala donde ya estaba sin preguntar nada y vuelve a abrir el juego.
Unicode true
!include "MUI2.nsh"
!include "LogicLib.nsh"
!include "FileFunc.nsh"
!include "TextFunc.nsh"
!include "nsDialogs.nsh"
!insertmacro GetParameters
!insertmacro GetOptions
!insertmacro TrimNewLines
!insertmacro un.GetParameters

Name "OpenArsenal ${VERSION}"
OutFile "${SALIDA}"
InstallDir "$LOCALAPPDATA\Programs\OpenArsenal"
InstallDirRegKey HKCU "Software\OpenArsenal" "Dir"
RequestExecutionLevel user
SetCompressor /SOLID lzma

Var Adf          ; la copia elegida
Var Proceso      ; el juego importando (0 = no corre)
Var Campo
Var Examinar
Var Barra
Var Estado
Var Siguiente
Var Actualizar   ; el proceso del juego que se cierra; vacío al instalar a mano

!define MUI_ABORTWARNING
!define MUI_PAGE_CUSTOMFUNCTION_PRE SaltarAlActualizar
!insertmacro MUI_PAGE_DIRECTORY
!insertmacro MUI_PAGE_INSTFILES
Page custom PaginaCopia SalirDeCopia
!define MUI_FINISHPAGE_RUN "$INSTDIR\OpenArsenal.exe"
!define MUI_PAGE_CUSTOMFUNCTION_PRE SaltarAlActualizar
!insertmacro MUI_PAGE_FINISH
!insertmacro MUI_UNPAGE_CONFIRM
!insertmacro MUI_UNPAGE_INSTFILES
!insertmacro MUI_LANGUAGE "Spanish"

Function .onInit
  InitPluginsDir
  StrCpy $Proceso 0
  ${GetParameters} $0
  ClearErrors
  ${GetOptions} $0 "/ADF=" $Adf
  ${If} ${Errors}
    StrCpy $Adf ""
    ${If} ${FileExists} "$EXEDIR\arsenal2.adf"   ; junto al instalador: ya sale elegida
    ${AndIfNot} ${Silent}
      StrCpy $Adf "$EXEDIR\arsenal2.adf"
    ${EndIf}
  ${EndIf}
  ClearErrors
  ${GetOptions} $0 "/ACTUALIZAR=" $Actualizar
  ${If} ${Errors}
    StrCpy $Actualizar ""
  ${Else}
    System::Call 'kernel32::OpenProcess(i 0x00100000, i 0, i $Actualizar) p .r1'   ; SYNCHRONIZE
    ${If} $1 <> 0
      System::Call 'kernel32::WaitForSingleObject(p r1, i 60000)'
      System::Call 'kernel32::CloseHandle(p r1)'
    ${EndIf}
  ${EndIf}
FunctionEnd

Function SaltarAlActualizar
  ${If} $Actualizar != ""
    Abort
  ${EndIf}
FunctionEnd

Function .onInstSuccess
  ${If} $Actualizar != ""
    Exec '"$INSTDIR\OpenArsenal.exe"'
  ${EndIf}
FunctionEnd

; Arranca el juego importando $Adf; $Proceso = su manejador, 0 si no arrancó
Function Importar
  Delete "$PLUGINSDIR\avance.txt"
  System::Alloc 68                                   ; STARTUPINFOW (el instalador es de 32 bits)
  Pop $1
  System::Call '*$1(i 68)'
  System::Alloc 16                                   ; PROCESS_INFORMATION
  Pop $2
  StrCpy $3 '"$INSTDIR\OpenArsenal.exe" --headless -- --importar "$Adf" --avance "$PLUGINSDIR\avance.txt"'
  System::Call 'kernel32::CreateProcessW(p 0, w r3, p 0, p 0, i 0, i 0x08000000, p 0, w "$INSTDIR", p r1, p r2) i .r4'
  StrCpy $Proceso 0
  ${If} $4 <> 0
    System::Call '*$2(p .r5, p .r6)'
    System::Call 'kernel32::CloseHandle(p r6)'
    StrCpy $Proceso $5
  ${EndIf}
  System::Free $1
  System::Free $2
FunctionEnd

; $1 = avance de 0 a 100, $2 = mensaje (vacíos si el archivo no está o se está escribiendo)
Function LeerAvance
  StrCpy $1 ""
  StrCpy $2 ""
  ClearErrors
  FileOpen $0 "$PLUGINSDIR\avance.txt" r
  ${IfNot} ${Errors}
    FileReadUTF16LE $0 $1
    FileReadUTF16LE $0 $2
    FileClose $0
    ${TrimNewLines} $1 $1
    ${TrimNewLines} $2 $2
  ${EndIf}
FunctionEnd

Section "OpenArsenal"
  ${If} $Actualizar != ""
    SetAutoClose true
  ${EndIf}
  SetOutPath "$INSTDIR"
  RMDir /r "$INSTDIR\data_OpenArsenal.Godot_windows_x86_64"
  File /r "${ORIGEN}\*.*"
  WriteUninstaller "$INSTDIR\desinstalar.exe"
  CreateDirectory "$SMPROGRAMS\OpenArsenal"
  CreateShortcut "$SMPROGRAMS\OpenArsenal\OpenArsenal.lnk" "$INSTDIR\OpenArsenal.exe"
  CreateShortcut "$SMPROGRAMS\OpenArsenal\Desinstalar OpenArsenal.lnk" "$INSTDIR\desinstalar.exe"
  CreateDirectory "$APPDATA\Godot\app_userdata\OpenArsenal\logs"   ; user://logs: godot.log es la última corrida
  CreateShortcut "$SMPROGRAMS\OpenArsenal\Registros de OpenArsenal.lnk" "$APPDATA\Godot\app_userdata\OpenArsenal\logs"
  WriteRegStr HKCU "Software\OpenArsenal" "Dir" "$INSTDIR"
  WriteRegStr HKCU "Software\Microsoft\Windows\CurrentVersion\Uninstall\OpenArsenal" "DisplayName" "OpenArsenal"
  WriteRegStr HKCU "Software\Microsoft\Windows\CurrentVersion\Uninstall\OpenArsenal" "DisplayVersion" "${VERSION}"
  WriteRegStr HKCU "Software\Microsoft\Windows\CurrentVersion\Uninstall\OpenArsenal" "UninstallString" '"$INSTDIR\desinstalar.exe"'
  WriteRegStr HKCU "Software\Microsoft\Windows\CurrentVersion\Uninstall\OpenArsenal" "QuietUninstallString" '"$INSTDIR\desinstalar.exe" /S'
  WriteRegDWORD HKCU "Software\Microsoft\Windows\CurrentVersion\Uninstall\OpenArsenal" "NoModify" 1
  ${If} ${Silent}
  ${AndIf} $Adf != ""
    Call Importar
    StrCpy $6 5
    ${If} $Proceso <> 0
      System::Call 'kernel32::WaitForSingleObject(p $Proceso, i -1)'
      System::Call 'kernel32::GetExitCodeProcess(p $Proceso, *i .r6)'
      System::Call 'kernel32::CloseHandle(p $Proceso)'
    ${EndIf}
    ${If} $6 <> 0
      SetErrorLevel $6
    ${EndIf}
  ${EndIf}
SectionEnd

; ── la copia original ──
Function PaginaCopia
  Call SaltarAlActualizar
  ; al actualizar, los datos ya están: el juego los rehace solo si cambió el importador
  ${If} ${FileExists} "$APPDATA\OpenArsenal\original.txt"
    Abort
  ${EndIf}
  !insertmacro MUI_HEADER_TEXT "Tu copia de ARSENAL" "OpenArsenal usa los datos del juego original; el instalador no los trae."
  nsDialogs::Create 1018
  Pop $0
  ${NSD_CreateLabel} 0 0 100% 30u "Elige el arsenal2.adf de tu copia de ARSENAL — Extended Power, o un .zip que lo traiga. También puedes escribir la carpeta donde está instalado."
  Pop $0
  ${NSD_CreateText} 0 36u 78% 13u "$Adf"
  Pop $Campo
  ${NSD_CreateBrowseButton} 80% 35u 20% 15u "Examinar…"
  Pop $Examinar
  ${NSD_OnClick} $Examinar Elegir
  ${NSD_CreateProgressBar} 0 62u 100% 10u ""
  Pop $Barra
  ${NSD_CreateLabel} 0 78u 100% 40u ""
  Pop $Estado
  GetDlgItem $Siguiente $HWNDPARENT 1
  SendMessage $Siguiente ${WM_SETTEXT} 0 "STR:Importar"
  GetDlgItem $0 $HWNDPARENT 3                        ; sin «Atrás»: el juego ya está copiado
  EnableWindow $0 0
  nsDialogs::Show
FunctionEnd

Function Elegir
  ${NSD_GetText} $Campo $0
  nsDialogs::SelectFileDialog open "$0" "ARSENAL (arsenal2.adf, .zip)|*.adf;*.zip|Todos|*.*"
  Pop $0
  ${If} $0 != ""
    ${NSD_SetText} $Campo "$0"
  ${EndIf}
FunctionEnd

; «Importar»: arranca la importación y se queda en la página; Vigilar pasa a la siguiente al terminar
Function SalirDeCopia
  ${If} $Proceso == "listo"
    Return
  ${EndIf}
  ${If} $Proceso <> 0
    Abort
  ${EndIf}
  ${NSD_GetText} $Campo $Adf
  ${If} $Adf == ""
    MessageBox MB_YESNO|MB_ICONQUESTION "No elegiste tu copia. ¿Terminar sin importarla? El juego te la pedirá al abrirlo." IDYES sin
    Abort
    sin:
    Return
  ${EndIf}
  Call Importar
  ${If} $Proceso = 0
    ${NSD_SetText} $Estado "No se pudo abrir $INSTDIR\OpenArsenal.exe."
    Abort
  ${EndIf}
  EnableWindow $Campo 0
  EnableWindow $Examinar 0
  EnableWindow $Siguiente 0
  ${NSD_SetText} $Estado "Leyendo tu copia…"
  ${NSD_CreateTimer} Vigilar 300
  Abort
FunctionEnd

Function Vigilar
  Call LeerAvance
  ${If} $1 != ""
    SendMessage $Barra ${PBM_SETPOS} $1 0
    ${NSD_SetText} $Estado "$2"
  ${EndIf}
  System::Call 'kernel32::GetExitCodeProcess(p $Proceso, *i .r6)'
  ${If} $6 = 259                                     ; STILL_ACTIVE
    Return
  ${EndIf}
  ${NSD_KillTimer} Vigilar
  System::Call 'kernel32::CloseHandle(p $Proceso)'
  EnableWindow $Siguiente 1
  ${If} $6 = 0
    StrCpy $Proceso "listo"
    SendMessage $HWNDPARENT 0x408 1 0                ; a la página siguiente
    Return
  ${EndIf}
  StrCpy $Proceso 0
  EnableWindow $Campo 1
  EnableWindow $Examinar 1
  SendMessage $Barra ${PBM_SETPOS} 0 0
  Call LeerAvance
  ${If} $2 == ""
    StrCpy $2 "La importación se cerró con el código $6."
  ${EndIf}
  ${NSD_SetText} $Estado "$2"
FunctionEnd

Section "Uninstall"
  Delete "$SMPROGRAMS\OpenArsenal\OpenArsenal.lnk"
  Delete "$SMPROGRAMS\OpenArsenal\Desinstalar OpenArsenal.lnk"
  Delete "$SMPROGRAMS\OpenArsenal\Registros de OpenArsenal.lnk"
  RMDir "$SMPROGRAMS\OpenArsenal"
  RMDir /r "$INSTDIR"
  DeleteRegKey HKCU "Software\Microsoft\Windows\CurrentVersion\Uninstall\OpenArsenal"
  DeleteRegKey HKCU "Software\OpenArsenal"
  ; los datos importados de la copia original y la ruta elegida: solo con /PURGAR (en silencio) o si el usuario lo confirma
  ${un.GetParameters} $0
  ${If} $0 == "/PURGAR"
    RMDir /r "$APPDATA\OpenArsenal"
  ${ElseIfNot} ${Silent}
    MessageBox MB_YESNO "¿Borrar también los datos importados de tu copia de ARSENAL ($APPDATA\OpenArsenal)?" IDNO fin
    RMDir /r "$APPDATA\OpenArsenal"
    fin:
  ${EndIf}
SectionEnd
