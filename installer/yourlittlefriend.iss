; installer di yourlittlefriend (Inno Setup 6). si compila con:
;   dotnet publish app -c Release -r win-x64 --self-contained true -p:PublishSingleFile=true -o publish
;   ISCC /DAppVersion=3.2.0 installer\yourlittlefriend.iss
#ifndef AppVersion
  #define AppVersion "3.2.0"
#endif

[Setup]
AppId={{B7E0C1A2-5C3D-4E8F-9A1B-6D2F4C8E7A30}
AppName=YourLittleFriend
AppVersion={#AppVersion}
AppPublisher=andreche42
; cartella predefinita: AppData\Roaming (si può cambiare nella procedura guidata)
DefaultDirName={userappdata}\YourLittleFriend
DisableProgramGroupPage=yes
; installazione per l'utente corrente, senza chiedere i permessi di amministratore
PrivilegesRequired=lowest
; l'app gira solo su windows 10 e 11: su quelli più vecchi l'installer lo dice e si ferma (il testo è in [Messages])
MinVersion=10.0
OutputDir=..\dist
; il file dell'installer si chiama come l'app, con le maiuscole giuste
OutputBaseFilename=YourLittleFriend-setup-{#AppVersion}
Compression=lzma2
SolidCompression=yes
; la grafica è quella dell'app: le schermate stanno in schermate.iss, qui i colori per le finestrelle di avviso e la disinstallazione
WizardStyle=modern dark hidebevels
WizardBackColor=#0F0F0F
WizardSmallImageFile=grafica\omino-piccolo.png
; la lingua (italiano / english) si sceglie nella prima schermata: parte da quella usata l'ultima volta, o da quella di windows
ShowLanguageDialog=no
UsePreviousLanguage=yes
; aggiornamenti: stesso AppId = si installa sopra la versione vecchia, nella stessa cartella (la scheda della cartella
; non compare), e impostazioni e portafile non si toccano. l'app aperta la chiude lo script qui sotto
DisableDirPage=no
DisableReadyPage=yes
DirExistsWarning=no
UsePreviousAppDir=yes
UsePreviousTasks=no
CloseApplications=no
SetupMutex=yourlittlefriend-setup
SetupIconFile=..\app\icon.ico
UninstallDisplayIcon={app}\YourLittleFriend.exe

[Languages]
; la prima è quella di riserva, per chi ha windows in un'altra lingua
Name: "english"; MessagesFile: "compiler:Default.isl"
Name: "italian"; MessagesFile: "compiler:Languages\Italian.isl"

[Messages]
italian.WindowsVersionNotSupported=YourLittleFriend funziona solo su Windows 10 e 11.%n%nQuesto PC ha una versione più vecchia, quindi non installo niente.
english.WindowsVersionNotSupported=YourLittleFriend only works on Windows 10 and 11.%n%nThis PC has an older version, so nothing will be installed.

[CustomMessages]
; ogni testo c'è nelle due lingue con il suo nome (it_ / en_), così la lingua si può cambiare mentre l'installer è aperto: li legge la funzione M
it_WindowTitle=Installazione di YourLittleFriend
en_WindowTitle=YourLittleFriend Setup
it_Cancel=Annulla
en_Cancel=Cancel
it_WorkingNote=Ci vuole meno di un minuto
en_WorkingNote=It takes less than a minute
it_UndoingNote=Rimetto tutto com'era…
en_UndoingNote=Putting everything back…
it_ByeWindowTitle=Disinstallazione di YourLittleFriend
en_ByeWindowTitle=Uninstall YourLittleFriend
it_LeaveTitle=Mi disinstalli davvero?
en_LeaveTitle=Really uninstall me?
it_LeaveNote=Tolgo YourLittleFriend da questo PC
en_LeaveNote=I'll remove YourLittleFriend from this PC
it_LeaveData=Impostazioni e trofei se ne vanno
en_LeaveData=Settings and trophies go away
it_LeaveDataNote=Per tenerli, prima esporta i dati dalle impostazioni
en_LeaveDataNote=To keep them, export your data from the settings first
it_LeaveModels=Ollama e i modelli restano sul PC
en_LeaveModels=Ollama and its models stay on your PC
it_LeaveModelsNote=Puoi toglierli dalle impostazioni di Windows
en_LeaveModelsNote=You can remove them from Windows Settings
it_LeaveNow=Disinstalla
en_LeaveNow=Uninstall
it_ByeTitle=Sto disinstallando…
en_ByeTitle=Uninstalling…
it_ByeNote=Ci vuole un attimo
en_ByeNote=It only takes a moment
it_ByeFiles=La mascotte porta via i file
en_ByeFiles=The mascot is clearing the files away
it_GoneTitle=Ciao ciao!
en_GoneTitle=Bye bye!
it_GoneNote=YourLittleFriend non è più sul PC. Se ti manco, mi reinstalli quando vuoi
en_GoneNote=YourLittleFriend is off your PC. If you miss me, you can reinstall me anytime
it_GoneAlmostNote=Qualche file è rimasto nella cartella dell'app: puoi cancellarla a mano
en_GoneAlmostNote=Some files are still in the app's folder: you can delete it yourself
it_GoneNow=Chiudi
en_GoneNow=Close
it_StopTitle=Vuoi fermare l'installazione?
en_StopTitle=Do you want to stop the installation?
it_StopText=Puoi riaprire l'installer quando vuoi.
en_StopText=You can open the installer again whenever you like.
it_StopYes=Ferma
en_StopYes=Stop
it_StopNo=Continua
en_StopNo=Keep going
it_HelloTitle=Ciao! Ci installiamo?
en_HelloTitle=Hi! Shall we install?
it_HelloNote=YourLittleFriend {#AppVersion}, il piccolo amico che vive nel notch del tuo PC
en_HelloNote=YourLittleFriend {#AppVersion}, the little friend living in your PC's notch
it_InstallNow=Installa
en_InstallNow=Install
it_UpdateTitle=Aggiorniamo YourLittleFriend
en_UpdateTitle=Let's update YourLittleFriend
it_UpdateNote=Dalla versione %1 alla %2. Le tue impostazioni restano come sono
en_UpdateNote=From version %1 to %2. Your settings stay as they are
it_UpdateNow=Aggiorna
en_UpdateNow=Update
it_AgainTitle=YourLittleFriend c'è già
en_AgainTitle=YourLittleFriend is already here
it_AgainNote=La versione %1 è già installata. Le tue impostazioni restano come sono
en_AgainNote=Version %1 is already installed. Your settings stay as they are
it_AgainNow=Reinstalla
en_AgainNow=Reinstall
it_OlderTitle=Hai già una versione più nuova
en_OlderTitle=You already have a newer version
it_OlderNote=Sul PC c'è la %1, questo installer ha la %2. Vuoi tornare indietro?
en_OlderNote=Your PC has %1, this installer has %2. Do you want to go back?
it_OlderNow=Torna alla %1
en_OlderNow=Go back to %1
it_OlderDone=Ora hai la %1
en_OlderDone=You now have %1
it_LanguageCard=Lingua
en_LanguageCard=Language
it_FolderCard=Cartella
en_FolderCard=Folder
it_ChangeFolder=Cambia
en_ChangeFolder=Change
it_StartupTask=Avvia YourLittleFriend all'avvio del PC
en_StartupTask=Start YourLittleFriend when the PC starts
it_DesktopTask=Crea un'icona sul desktop
en_DesktopTask=Create a desktop icon
it_WorkingTitle=Sto installando…
en_WorkingTitle=Installing…
it_UpdatingTitle=Sto aggiornando…
en_UpdatingTitle=Updating…
it_EatingFiles=La mascotte mette a posto i file
en_EatingFiles=The mascot is putting the files in place
it_DoneTitle=Tutto pronto!
en_DoneTitle=All set!
it_DoneNote=Mi trovi in alto, al centro dello schermo: passaci sopra il mouse e mi apro
en_DoneNote=I'm at the top center of your screen: hover over me and I'll open
it_UpdatedTitle=Aggiornato alla %1!
en_UpdatedTitle=Updated to %1!
it_UpdatedNote=Mi trovi dove mi avevi lasciato
en_UpdatedNote=You'll find me where you left me
it_OpenNow=Apri YourLittleFriend adesso
en_OpenNow=Open YourLittleFriend now
it_DoneNow=Fine
en_DoneNow=Done
it_SwitchOn=acceso
en_SwitchOn=on
it_SwitchOff=spento
en_SwitchOff=off
it_DowngradeWarn=Hai già installato una versione più recente (%1) di quella di questo installer (%2).%nVuoi installare comunque la versione più vecchia?
en_DowngradeWarn=A newer version (%1) than this installer's (%2) is already installed.%nDo you want to install the older version anyway?
en_LaunchApp=Launch YourLittleFriend

[Tasks]
; la domanda "vuoi farlo avviare all'avvio del pc?" (si può cambiare anche dalle impostazioni dell'app)
Name: "startup"; Description: "{cm:en_StartupTask}"
; icona sul desktop (attiva di base; si può togliere la spunta)
Name: "desktopicon"; Description: "{cm:en_DesktopTask}"

[Files]
; le immagini delle schermate: servono solo mentre gira l'installer, non finiscono nel PC. devono stare per prime e in un blocco a parte
; (solidbreak qui sotto): altrimenti per leggerne una bisogna prima scompattare tutta l'app, e la finestra ci mette mezzo minuto ad aprirsi
Source: "grafica\*.png"; Flags: dontcopy noencryption
Source: "..\publish\*"; DestDir: "{app}"; Flags: solidbreak ignoreversion recursesubdirs createallsubdirs
; quelle della disinstallazione invece devono restare nel PC, vicino all'app
Source: "grafica\*.png"; Excludes: "omino-25.png,omino-26.png,omino-27.png,omino-28.png,omino-29.png,omino-30.png,omino-31.png,omino-32.png,omino-piccolo.png,scelta-*,acceso.png,spento*"; DestDir: "{app}\disinstalla"; Flags: ignoreversion

[InstallDelete]
; l'immagine della disinstallazione della 3.0.0
Type: files; Name: "{app}\unins000.png"

[Icons]
Name: "{userprograms}\YourLittleFriend"; Filename: "{app}\YourLittleFriend.exe"
Name: "{autodesktop}\YourLittleFriend"; Filename: "{app}\YourLittleFriend.exe"; Tasks: desktopicon; Check: KeepDesktopIcon

[Registry]
Root: HKCU; Subkey: "Software\Microsoft\Windows\CurrentVersion\Run"; ValueType: string; ValueName: "yourlittlefriend"; ValueData: """{app}\YourLittleFriend.exe"""; Flags: uninsdeletevalue; Tasks: startup; Check: KeepStartup
Root: HKCU; Subkey: "Software\Microsoft\Windows\CurrentVersion\Run"; ValueName: "yourlittlefriend"; Flags: deletevalue; Tasks: not startup
; la lingua scelta qui viene usata dall'app al primo avvio
Root: HKCU; Subkey: "Software\yourlittlefriend"; ValueType: string; ValueName: "Language"; ValueData: "{code:ChosenLanguage}"; Flags: uninsdeletekey
; il nome con cui windows mostra le notifiche: lo scrive l'app, qui si toglie soltanto
Root: HKCU; Subkey: "Software\Classes\AppUserModelId\andreche42.YourLittleFriend"; Flags: uninsdeletekey dontcreatekey

[Run]
Filename: "{app}\YourLittleFriend.exe"; Description: "{cm:en_LaunchApp}"; Flags: nowait postinstall skipifsilent

[UninstallDelete]
Type: files; Name: "{userappdata}\yourlittlefriend\settings.json"
Type: files; Name: "{userappdata}\yourlittlefriend\holder.json"
Type: files; Name: "{userappdata}\yourlittlefriend\trophies.json"
Type: files; Name: "{userappdata}\yourlittlefriend\missed.json"
Type: files; Name: "{userappdata}\yourlittlefriend\backup-prima-di-importare.zip"
Type: filesandordirs; Name: "{userappdata}\yourlittlefriend\toast"

[Code]
const
  UninstallKey = 'Software\Microsoft\Windows\CurrentVersion\Uninstall\{B7E0C1A2-5C3D-4E8F-9A1B-6D2F4C8E7A30}_is1';
  RunKey = 'Software\Microsoft\Windows\CurrentVersion\Run';

var
  TasksAdjusted: Boolean;
  HadStartup: Boolean;
  Asking: Boolean;   // disinstallazione: si chiede conferma e alla fine si saluta

#include "schermate.iss"

// versione già installata ('' se è la prima installazione)
function InstalledVersion(): String;
begin
  if not RegQueryStringValue(HKCU, UninstallKey, 'DisplayVersion', Result) then
    Result := '';
end;

// chiude l'app se è aperta (aggiornamento o disinstallazione). i due nomi: fino alla 1.1.3 l'exe era minuscolo
procedure CloseApp();
var
  R: Integer;
begin
  Exec(ExpandConstant('{sys}\taskkill.exe'), '/F /IM YourLittleFriend.exe', '', SW_HIDE, ewWaitUntilTerminated, R);
  Exec(ExpandConstant('{sys}\taskkill.exe'), '/F /IM yourlittlefriend.exe', '', SW_HIDE, ewWaitUntilTerminated, R);
  Sleep(400);
end;

// aggiornamento silenzioso (l'app che si aggiorna da sola): non si tocca quello che l'utente aveva scelto.
// l'avvio automatico resta a chi ce l'aveva (e non si riaccende a chi l'aveva spento)
function KeepStartup(): Boolean;
begin
  Result := (not WizardSilent) or HadStartup;
end;

// e l'icona sul desktop non ricompare a chi l'aveva tolta
function KeepDesktopIcon(): Boolean;
begin
  Result := (not WizardSilent) or FileExists(ExpandConstant('{autodesktop}\YourLittleFriend.lnk'));
end;

// la lingua scelta l'ultima volta, altrimenti quella di windows
procedure ReadLanguage();
begin
  if not RegQueryStringValue(HKCU, 'Software\yourlittlefriend', 'Language', Lang) or ((Lang <> 'it') and (Lang <> 'en')) then
    if ActiveLanguage = 'italian' then Lang := 'it' else Lang := 'en';
end;

// se è già installata una versione più nuova avvisa prima di tornare indietro: lo fa la prima schermata (vedi BuildOptions),
// e solo nell'installazione silenziosa, dove le schermate non ci sono, una finestrella
function InitializeSetup(): Boolean;
var
  OldV, NewV: Int64;
  Old: String;
begin
  Result := True;
  ReadLanguage();
  HadStartup := RegValueExists(HKCU, RunKey, 'yourlittlefriend');
  Old := InstalledVersion();
  if (Old <> '') and StrToVersion(Old, OldV) and StrToVersion('{#AppVersion}', NewV) then
    Older := ComparePackedVersion(OldV, NewV) > 0;
  if Older and WizardSilent then
    Result := MsgBox(FmtMessage(M('DowngradeWarn'), [Old, '{#AppVersion}']), mbConfirmation, MB_YESNO) = IDYES;
end;

procedure InitializeWizard();
var
  Old: String;
begin
  if WizardSilent then
    Exit;
  Old := InstalledVersion();
  // in un aggiornamento gli interruttori rispecchiano com'è adesso (anche se l'hai cambiato dalle impostazioni dell'app)
  BuildScreens(Old, (Old = '') or HadStartup, (Old = '') or FileExists(ExpandConstant('{autodesktop}\YourLittleFriend.lnk')));
end;

// le scelte si fanno tutte nella prima schermata: la pagina delle caselle si salta, riportandoci quello che è stato scelto
function ShouldSkipPage(PageID: Integer): Boolean;
begin
  Result := False;
  if Ui and (PageID = wpSelectTasks) then
  begin
    if StartOn then WizardSelectTasks('startup') else WizardSelectTasks('!startup');
    if DesktopOn then WizardSelectTasks('desktopicon') else WizardSelectTasks('!desktopicon');
    Result := True;
  end;
end;

// prima di iniziare non c'è niente da perdere: si chiude senza chiedere conferma
procedure CancelButtonClick(CurPageID: Integer; var Cancel, Confirm: Boolean);
begin
  if not Ui then
    Exit;
  Confirm := False;
  if CurPageID = wpInstalling then
    Cancel := AskStop();
end;

function NextButtonClick(CurPageID: Integer): Boolean;
begin
  Result := True;
  if Ui and (CurPageID = wpFinished) and (WizardForm.RunList.Items.Count > 0) then
    WizardForm.RunList.Checked[0] := OpenOn;
end;

procedure CurInstallProgressChanged(CurProgress, MaxProgress: Integer);
begin
  ShowProgress(CurProgress, MaxProgress);
end;

// i collegamenti creati dalle versioni vecchie erano tutti minuscoli
procedure CurStepChanged(CurStep: TSetupStep);
begin
  if CurStep = ssPostInstall then
  begin
    // da "App installate" di windows: /SILENT toglie le finestrelle di Inno, /CHIEDI mette le nostre (vedi InitializeUninstall)
    RegWriteStringValue(HKCU, UninstallKey, 'UninstallString', '"' + ExpandConstant('{uninstallexe}') + '" /SILENT /CHIEDI');
    RenameFile(ExpandConstant('{userprograms}\yourlittlefriend.lnk'), ExpandConstant('{userprograms}\YourLittleFriend.lnk'));
    RenameFile(ExpandConstant('{autodesktop}\yourlittlefriend.lnk'), ExpandConstant('{autodesktop}\YourLittleFriend.lnk'));
  end;
end;

procedure DeinitializeSetup();
begin
  StopScreens();
end;

function PrepareToInstall(var NeedsRestart: Boolean): String;
begin
  CloseApp();
  Result := '';
end;

// installazione silenziosa di un aggiornamento: le caselle rispecchiano com'è adesso
procedure CurPageChanged(CurPageID: Integer);
begin
  ShowScreen(CurPageID);
  if (CurPageID = wpSelectTasks) and (not TasksAdjusted) then
  begin
    TasksAdjusted := True;
    if InstalledVersion() <> '' then
    begin
      if RegValueExists(HKCU, RunKey, 'yourlittlefriend') then
        WizardSelectTasks('startup')
      else
        WizardSelectTasks('!startup');
      if FileExists(ExpandConstant('{autodesktop}\YourLittleFriend.lnk')) then
        WizardSelectTasks('desktopicon')
      else
        WizardSelectTasks('!desktopicon');
    end;
  end;
end;

// ---- disinstallazione ----
// le finestrelle di Inno (la domanda e "è stato rimosso") non si possono ridisegnare: si evitano con /SILENT, e con /CHIEDI compaiono
// le nostre. così lo lanciano windows e l'app. solo /SILENT o /VERYSILENT, senza /CHIEDI, toglie tutto senza domande

function HasParam(const Name: String): Boolean;
var
  I: Integer;
begin
  Result := False;
  for I := 1 to ParamCount do
    if CompareText(ParamStr(I), Name) = 0 then
      Result := True;
end;

function InitializeUninstall(): Boolean;
var
  R: Integer;
begin
  ReadLanguage();
  // aperto a mano dalla cartella (unins000.exe): si riapre da solo nel modo giusto
  if (not UninstallSilent) and Exec(ExpandConstant('{uninstallexe}'), '/SILENT /CHIEDI', '', SW_SHOW, ewNoWait, R) then
  begin
    Result := False;
    Exit;
  end;
  Ui := CopyPictures() and not HasParam('/VERYSILENT');
  Asking := HasParam('/CHIEDI') and not HasParam('/VERYSILENT');
  Result := True;
  if Asking then
    if Ui then
      Result := AskGoodbye()
    else
      Result := MsgBox(M('LeaveTitle'), mbConfirmation, MB_YESNO or MB_DEFBUTTON2) = IDYES;
end;

procedure InitializeUninstallProgressForm();
begin
  if Ui then
    BuildGoodbye();
end;

procedure CurUninstallStepChanged(CurUninstallStep: TUninstallStep);
begin
  // l'app si chiude solo dopo il sì
  if CurUninstallStep = usUninstall then
    CloseApp();
  if Ui and Asking and (CurUninstallStep = usPostUninstall) then
    SayGoodbye(not FileExists(ExpandConstant('{app}\YourLittleFriend.exe')));
end;

procedure DeinitializeUninstall();
begin
  StopScreens();
end;
