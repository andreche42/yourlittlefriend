// le schermate dell'installer con la grafica dell'app (tema "Notte"): un pannello sopra a quelle normali di Inno Setup,
// che sotto continuano a fare il lavoro. le immagini stanno in installer\grafica (le disegna disegna.js).
// con l'aggiornamento silenzioso (quello che lancia l'app) qui non succede niente

const
  // colori in formato $BBGGRR, gli stessi di Theme.cs
  ColWindow = $0F0F0F;
  ColCard = $1F1F1F;
  ColPanel = $2B2B2B;
  ColText = $FFFFFF;
  ColDim = $999999;
  ColAccent = $FF6B3A;
  ColAccentText = $F4F4F4;

  WinW = 560;
  WinH = 518;
  CardX = 30;
  CardW = 500;
  FrameMs = 70;

type
  TMood = (Waving, Eating, Jumping);

  // un pulsante disegnato: l'immagine normale e quella col mouse sopra
  THotButton = record
    Button: TBitmapButton;
    Text: TLabel;
    Normal, Hot: String;
    IsHot: Boolean;
  end;

  // una schermata: titolo, spiegazione e il pannello con le schede
  TScreen = record
    Box: TPanel;
    Mascot: TBitmapImage;
    Title, Note: TLabel;
  end;

var
  Host: TSetupForm;                 // la finestra su cui si disegna: installazione o disinstallazione
  Ui: Boolean;                      // le schermate nuove ci sono (falso se è silenzioso)
  Cover: TPanel;
  Options, Progress, Done: TScreen;
  Hots: array of THotButton;
  ItButton, EnButton, FolderButton, StartSwitch, DesktopSwitch, InstallButton, CancelOptions, CancelProgress, OpenSwitch, DoneButton: Integer;
  Lang: String;                     // 'it' o 'en'
  OldVersion: String;
  Older: Boolean;                   // questo installer è più vecchio della versione già installata
  StartOn, DesktopOn, OpenOn, NewLanguage: Boolean;
  FolderNote, PercentText: TLabel;
  BarFill, BarTip: TPanel;
  BarFull: Boolean;
  BarEnd: TBitmapImage;
  NextClick: TNotifyEvent;
  TimerId: Longword;
  Tick, LastFrame: Integer;
  Mood: TMood;                      // cosa sta facendo l'omino
  Mascot: TBitmapImage;             // l'omino della schermata che si vede
  AskForm: TSetupForm;              // disinstallazione: la finestra della domanda e quella dei saluti
  YesButton, NoButton: Integer;
  HiddenYes, HiddenNo, HiddenEnter: TNewButton;

function SetTimer(Wnd, Id, Elapse, Proc: Longword): Longword; external 'SetTimer@user32.dll stdcall';
function KillTimer(Wnd, Id: Longword): Longword; external 'KillTimer@user32.dll stdcall';
function GetCursorPos(var P: TPoint): Boolean; external 'GetCursorPos@user32.dll stdcall';
function WindowFromPoint(X, Y: Longint): Longword; external 'WindowFromPoint@user32.dll stdcall';
function SetWindowPos(Wnd: Longword; After: Longint; X, Y, W, H: Longint; Flags: Longword): Boolean; external 'SetWindowPos@user32.dll stdcall';
function DwmSetWindowAttribute(Wnd, Attr: Longword; var Value: Longword; Size: Longword): Longint;
  external 'DwmSetWindowAttribute@dwmapi.dll stdcall delayload';

// un testo nella lingua scelta (vedi [CustomMessages])
function M(const Name: String): String;
begin
  Result := CustomMessage(Lang + '_' + Name);
end;

function ChosenLanguage(Param: String): String;
begin
  Result := Lang;
end;

// pixel del disegno -> pixel dello schermo (125%, 150%...)
function Px(N: Integer): Integer;
begin
  Result := (N * Host.Font.PixelsPerInch + 48) div 96;
end;

procedure LoadPng(Image: TPngImage; const Name: String);
var
  F: String;
begin
  F := ExpandConstant('{tmp}\') + Name + '.png';
  Image.LoadFromFile(F);
end;

function Box(Parent: TWinControl; X, Y, W, H, Color: Integer): TPanel;
begin
  Result := TPanel.Create(Host);
  Result.Parent := Parent;
  Result.StyleElements := [];
  Result.ParentBackground := False;
  Result.BevelOuter := bvNone;
  Result.Color := Color;
  Result.SetBounds(Px(X), Px(Y), Px(W), Px(H));
end;

function Picture(Parent: TWinControl; const Name: String; X, Y, W, H: Integer): TBitmapImage;
begin
  Result := TBitmapImage.Create(Host);
  Result.Parent := Parent;
  Result.Stretch := True;
  Result.SetBounds(Px(X), Px(Y), Px(W), Px(H));
  LoadPng(Result.PngImage, Name);
end;

function Text(Parent: TWinControl; const S: String; X, Y, W, H, Size, Color: Integer; Bold: Boolean; Align: TAlignment): TLabel;
begin
  Result := TLabel.Create(Host);
  Result.Parent := Parent;
  Result.StyleElements := [];
  Result.Transparent := True;
  Result.AutoSize := False;
  Result.ShowAccelChar := False;
  Result.WordWrap := True;
  Result.Alignment := Align;
  Result.Font.Name := 'Segoe UI';
  Result.Font.Height := -Px(Size);
  Result.Font.Color := Color;
  if Bold then
    Result.Font.Style := [fsBold];
  Result.SetBounds(Px(X), Px(Y), Px(W), Px(H));
  Result.Caption := S;
end;

// una scheda come nelle impostazioni: icona, titolo e una riga di spiegazione (che si può lasciare vuota)
function Card(Parent: TWinControl; Y, H: Integer; const Background, Icon, Title, Note: String; var NoteText: TLabel): TPanel;
var
  Glyph: TLabel;
begin
  Result := Box(Parent, CardX, Y, CardW, H, ColCard);
  Picture(Result, Background, 0, 0, CardW, H);
  Glyph := Text(Result, Icon, 0, 18, 54, 24, 18, ColText, False, taCenter);
  // le icone sono caratteri di un font che c'è già in windows (Fluent su 11, MDL2 su 10), come nell'app
  if FontExists('Segoe Fluent Icons') then
    Glyph.Font.Name := 'Segoe Fluent Icons'
  else
    Glyph.Font.Name := 'Segoe MDL2 Assets';
  if Note = '' then
    Text(Result, Title, 54, 17, 330, 22, 15, ColText, False, taLeftJustify)
  else
  begin
    Text(Result, Title, 54, 8, 330, 22, 15, ColText, False, taLeftJustify);
    NoteText := Text(Result, Note, 54, 29, 330, 18, 12, ColDim, False, taLeftJustify);
    NoteText.WordWrap := False;
  end;
end;

procedure AnyClick(Sender: TObject); forward;

// il pulsante ha 2 pixel in più per lato: windows ci disegna il contorno quando ci si arriva con il tasto Tab
function Hot(Parent: TWinControl; const Normal, HotImage, Caption, Spoken: String; X, Y, W, H, Size, Color: Integer): Integer;
var
  B: THotButton;
begin
  B.Button := TBitmapButton.Create(Host);
  B.Button.Parent := Parent;
  B.Button.Stretch := True;
  B.Button.Cursor := crHand;
  B.Button.Caption := Spoken;   // non si vede: lo legge il lettore di schermo
  B.Button.OnClick := @AnyClick;
  B.Button.SetBounds(Px(X) - 2, Px(Y) - 2, Px(W) + 4, Px(H) + 4);
  LoadPng(B.Button.PngImage, Normal);
  if Caption <> '' then
  begin
    B.Text := Text(B.Button, Caption, 0, 0, W, H, Size, Color, False, taCenter);
    B.Text.WordWrap := False;
    B.Text.Layout := tlCenter;
    B.Text.SetBounds(2, 1, Px(W), Px(H));
    B.Text.Cursor := crHand;
    B.Text.OnClick := @AnyClick;   // la scritta sta sopra al pulsante e prende lei il clic
  end;
  B.Normal := Normal;
  B.Hot := HotImage;
  B.IsHot := False;
  Result := GetArrayLength(Hots);
  SetArrayLength(Hots, Result + 1);
  Hots[Result] := B;
end;

procedure SetLook(I: Integer; const Normal, HotImage: String);
begin
  Hots[I].Normal := Normal;
  Hots[I].Hot := HotImage;
  if Hots[I].IsHot then
    LoadPng(Hots[I].Button.PngImage, HotImage)
  else
    LoadPng(Hots[I].Button.PngImage, Normal);
end;

procedure SetSwitch(I: Integer; IsOn: Boolean; const Title: String);
begin
  if IsOn then
  begin
    SetLook(I, 'acceso', 'acceso');
    Hots[I].Button.Caption := Title + ': ' + M('SwitchOn');
  end
  else
  begin
    SetLook(I, 'spento', 'spento-su');
    Hots[I].Button.Caption := Title + ': ' + M('SwitchOff');
  end;
end;

// ---- cosa fanno i pulsanti ----

procedure GoNext();
begin
  NextClick(WizardForm.NextButton);
end;

procedure SwitchStart();
begin
  StartOn := not StartOn;
  SetSwitch(StartSwitch, StartOn, M('StartupTask'));
end;

procedure SwitchDesktop();
begin
  DesktopOn := not DesktopOn;
  SetSwitch(DesktopSwitch, DesktopOn, M('DesktopTask'));
end;

procedure SwitchOpen();
begin
  OpenOn := not OpenOn;
  SetSwitch(OpenSwitch, OpenOn, M('OpenNow'));
end;

procedure ShowFolder();
begin
  FolderNote.Caption := MinimizePathName(WizardForm.DirEdit.Text, FolderNote.Font, FolderNote.Width);
end;

procedure ChangeFolder();
begin
  WizardForm.DirBrowseButton.OnClick(WizardForm.DirBrowseButton);
  ShowFolder();
end;

// le schermate si rifanno da capo nell'altra lingua, ma un attimo dopo (vedi OnTimer): qui si è ancora dentro al clic di un pulsante che sparirà
procedure PickLanguage(const New: String);
begin
  if Lang = New then
    Exit;
  Lang := New;
  NewLanguage := True;
end;

procedure Press(I: Integer);
begin
  if AskForm <> nil then
  begin
    // come un clic (WM_COMMAND) sul pulsante nascosto che chiude la finestra
    if I = YesButton then PostMessage(AskForm.Handle, $111, 0, HiddenYes.Handle) else PostMessage(AskForm.Handle, $111, 0, HiddenNo.Handle);
    Exit;
  end;
  if I = ItButton then PickLanguage('it')
  else if I = EnButton then PickLanguage('en')
  else if I = FolderButton then ChangeFolder()
  else if I = StartSwitch then SwitchStart()
  else if I = DesktopSwitch then SwitchDesktop()
  else if I = OpenSwitch then SwitchOpen()
  else if (I = InstallButton) or (I = DoneButton) then GoNext()
  else if (I = CancelOptions) or (I = CancelProgress) then WizardForm.Close;
end;

// si può cliccare sul pulsante o sulla sua scritta
procedure AnyClick(Sender: TObject);
var
  I: Integer;
begin
  for I := 0 to GetArrayLength(Hots) - 1 do
    if (Sender = Hots[I].Button) or (Sender = Hots[I].Text) then
    begin
      Press(I);
      Exit;
    end;
end;

// Invio preme il pulsante "Avanti" nascosto: se però ci si è spostati con Tab su un altro pulsante, vale quello.
// nella disinstallazione un pulsante scelto c'è sempre
procedure EnterKey(Sender: TObject);
var
  I: Integer;
begin
  for I := 0 to GetArrayLength(Hots) - 1 do
    if Hots[I].Button.Focused then
    begin
      Press(I);
      Exit;
    end;
  if AskForm = nil then
    GoNext();
end;

// ---- omino e mouse ----

function FrameName(I: Integer): String;
begin
  Result := Format('omino-%.2d', [I]);
end;

function MascotFrame(): Integer;
var
  T: Integer;
begin
  if Mood = Eating then
  begin
    // mangia i file: 9-16 il foglio cade in bocca, 17-24 mastica
    T := Tick mod 16;
    Result := 9 + T;
  end
  else if Mood = Jumping then
  begin
    // salta contento, poi un attimo di pausa
    T := Tick mod 20;
    if T < 8 then Result := 25 + T else Result := 25;
  end
  else
  begin
    // saluta, poi ogni tanto sbatte gli occhi
    T := Tick mod 90;
    if T < 24 then Result := 3 + (T div 2) mod 6
    else if (T = 48) or (T = 50) or (T = 72) or (T = 74) then Result := 1
    else if (T = 49) or (T = 73) then Result := 2
    else Result := 0;
  end;
end;

procedure DrawMascot();
var
  F: Integer;
begin
  if Mascot = nil then
    Exit;
  F := MascotFrame();
  if F = LastFrame then
    Exit;
  LastFrame := F;
  LoadPng(Mascot.PngImage, FrameName(F));
end;

procedure CheckMouse();
var
  P: TPoint;
  Under: Longword;
  I: Integer;
  Now: Boolean;
begin
  if not GetCursorPos(P) then
    Exit;
  Under := WindowFromPoint(P.X, P.Y);
  for I := 0 to GetArrayLength(Hots) - 1 do
  begin
    Now := Hots[I].Button.Handle = Under;
    if Now <> Hots[I].IsHot then
    begin
      Hots[I].IsHot := Now;
      SetLook(I, Hots[I].Normal, Hots[I].Hot);
    end;
  end;
end;

// l'omino da muovere, e cosa fa
procedure SetMascot(const S: TScreen; NewMood: TMood);
begin
  Mascot := S.Mascot;
  Mood := NewMood;
  Tick := 0;
  LastFrame := -1;
  DrawMascot();
end;

procedure ChangeLanguage(); forward;
procedure FollowUninstall(); forward;

procedure OnTimer(Wnd, Msg, Id, Time: Longword);
begin
  try
    if NewLanguage then
      ChangeLanguage();
    Tick := Tick + 1;
    DrawMascot();
    CheckMouse();
    if IsUninstaller then
      FollowUninstall();
  except
    // è solo grafica: se qualcosa va storto l'installazione deve andare avanti lo stesso
    KillTimer(0, TimerId);
  end;
end;

// ---- costruzione ----

// l'omino nel notch in alto (Zoom in percentuale), titolo e spiegazione al centro
function Screen(Zoom: Integer; const Title, Note: String; Frame: Integer): TScreen;
var
  W, H: Integer;
begin
  Result.Box := Box(Cover, 0, 0, WinW, WinH, ColWindow);
  Result.Box.Visible := False;
  W := 240 * Zoom div 100;
  H := 130 * Zoom div 100;
  Result.Mascot := Picture(Result.Box, FrameName(Frame), (WinW - W) div 2, 0, W, H);
  Result.Title := Text(Result.Box, Title, 20, H + 8, WinW - 40, 34, 24, ColText, True, taCenter);
  Result.Note := Text(Result.Box, Note, CardX, H + 42, CardW, 40, 14, ColDim, False, taCenter);
end;

procedure BuildOptions(const Old: String);
var
  C: TPanel;
  Y: Integer;
  Title, Note, Action: String;
  L: TLabel;
begin
  if Old = '' then
  begin
    Title := M('HelloTitle');
    Note := M('HelloNote');
    Action := M('InstallNow');
  end
  else if Older then
  begin
    Title := M('OlderTitle');
    Note := FmtMessage(M('OlderNote'), [Old, '{#AppVersion}']);
    Action := FmtMessage(M('OlderNow'), ['{#AppVersion}']);
  end
  else if Old = '{#AppVersion}' then
  begin
    Title := M('AgainTitle');
    Note := FmtMessage(M('AgainNote'), [Old]);
    Action := M('AgainNow');
  end
  else
  begin
    Title := M('UpdateTitle');
    Note := FmtMessage(M('UpdateNote'), [Old, '{#AppVersion}']);
    Action := M('UpdateNow');
  end;
  Options := Screen(100, Title, Note, 0);
  Y := 206;

  C := Card(Options.Box, Y, 56, 'scheda', #$E774, M('LanguageCard'), '', L);
  Y := Y + 62;
  if Lang = 'it' then
  begin
    ItButton := Hot(C, 'scelta-pieno', 'scelta-pieno-su', 'Italiano', 'Italiano', 320, 12, 78, 31, 14, ColAccentText);
    EnButton := Hot(C, 'scelta-grigio', 'scelta-grigio-su', 'English', 'English', 404, 12, 78, 31, 14, ColText);
  end
  else
  begin
    ItButton := Hot(C, 'scelta-grigio', 'scelta-grigio-su', 'Italiano', 'Italiano', 320, 12, 78, 31, 14, ColText);
    EnButton := Hot(C, 'scelta-pieno', 'scelta-pieno-su', 'English', 'English', 404, 12, 78, 31, 14, ColAccentText);
  end;

  // in un aggiornamento la cartella resta quella: la scheda non serve
  if Old = '' then
  begin
    C := Card(Options.Box, Y, 56, 'scheda', #$E8B7, M('FolderCard'), ' ', FolderNote);
    Y := Y + 62;
    FolderButton := Hot(C, 'scelta-grigio', 'scelta-grigio-su', M('ChangeFolder'), M('ChangeFolder'), 404, 12, 78, 31, 14, ColText);
    ShowFolder();
  end;

  C := Card(Options.Box, Y, 56, 'scheda', #$E7E8, M('StartupTask'), '', L);
  Y := Y + 62;
  StartSwitch := Hot(C, 'spento', 'spento-su', '', '', 436, 16, 46, 24, 14, ColText);
  SetSwitch(StartSwitch, StartOn, M('StartupTask'));

  C := Card(Options.Box, Y, 56, 'scheda', #$E7F4, M('DesktopTask'), '', L);
  DesktopSwitch := Hot(C, 'spento', 'spento-su', '', '', 436, 16, 46, 24, 14, ColText);
  SetSwitch(DesktopSwitch, DesktopOn, M('DesktopTask'));

  CancelOptions := Hot(Options.Box, 'tasto-grigio', 'tasto-grigio-su', M('Cancel'), M('Cancel'), 282, 466, 120, 34, 14, ColText);
  InstallButton := Hot(Options.Box, 'tasto-pieno', 'tasto-pieno-su', Action, Action, 410, 466, 120, 34, 14, ColAccentText);
end;

// la scheda con la percentuale e la barra
procedure BuildBar(const Icon, Title: String);
var
  C: TPanel;
  L: TLabel;
begin
  C := Card(Progress.Box, 290, 92, 'scheda-alta', Icon, Title, '', L);
  PercentText := Text(C, '0%', 392, 17, 90, 22, 15, ColDim, False, taRightJustify);
  // la barra: due punte tonde e in mezzo un rettangolo
  Picture(C, 'punta-vuota', 472, 58, 10, 10);
  Picture(C, 'punta-piena', 18, 58, 10, 10);
  Box(C, 23, 58, 454, 10, ColPanel);
  BarFill := Box(C, 23, 58, 0, 10, ColAccent);
  // la punta che avanza sta in un pannellino: le immagini da sole finirebbero sotto ai pannelli
  BarTip := Box(C, 18, 58, 10, 10, ColPanel);
  BarEnd := Picture(BarTip, 'punta-avanti', 0, 0, 10, 10);
end;

procedure BuildProgress(const Old: String);
var
  Title: String;
begin
  if (Old = '') or Older then
    Title := M('WorkingTitle')
  else
    Title := M('UpdatingTitle');
  Progress := Screen(150, Title, M('WorkingNote'), 9);
  BuildBar(#$E896, M('EatingFiles'));
  CancelProgress := Hot(Progress.Box, 'tasto-grigio', 'tasto-grigio-su', M('Cancel'), M('Cancel'), 410, 466, 120, 34, 14, ColText);
end;

procedure BuildDone(const Old: String);
var
  C: TPanel;
  L: TLabel;
begin
  if Old = '' then
    Done := Screen(150, M('DoneTitle'), M('DoneNote'), 25)
  else if Older then
    Done := Screen(150, FmtMessage(M('OlderDone'), ['{#AppVersion}']), M('UpdatedNote'), 25)
  else
    Done := Screen(150, FmtMessage(M('UpdatedTitle'), ['{#AppVersion}']), M('UpdatedNote'), 25);
  C := Card(Done.Box, 306, 56, 'scheda', #$E768, M('OpenNow'), '', L);
  OpenOn := True;
  OpenSwitch := Hot(C, 'acceso', 'acceso', '', '', 436, 16, 46, 24, 14, ColText);
  SetSwitch(OpenSwitch, OpenOn, M('OpenNow'));
  DoneButton := Hot(Done.Box, 'tasto-pieno', 'tasto-pieno-su', M('DoneNow'), M('DoneNow'), 410, 466, 120, 34, 14, ColAccentText);
end;

procedure HideOld(B: TNewButton);
begin
  B.TabStop := False;
  B.Anchors := [akLeft, akTop];
  B.Left := -Px(400);
end;

// tutte le schermate, nella lingua scelta
procedure BuildCover();
begin
  SetArrayLength(Hots, 0);
  FolderButton := -1;
  Cover := Box(WizardForm, 0, 0, WinW, WinH, ColWindow);
  Cover.BringToFront;
  BuildOptions(OldVersion);
  BuildProgress(OldVersion);
  BuildDone(OldVersion);
  WizardForm.Caption := M('WindowTitle');
end;

procedure ChangeLanguage();
var
  Before: TPanel;
begin
  NewLanguage := False;
  Before := Cover;
  BuildCover();
  Options.Box.Visible := True;
  SetMascot(Options, Waving);
  if Lang = 'it' then
    WizardForm.ActiveControl := Hots[ItButton].Button
  else
    WizardForm.ActiveControl := Hots[EnButton].Button;
  Before.Free;
end;

// barra del titolo dello stesso colore della finestra (windows 11), come TitleBar.cs
procedure ColorTitleBar();
var
  Color: Longword;
begin
  try
    Color := ColWindow;
    DwmSetWindowAttribute(Host.Handle, 35, Color, 4);
  except
  end;
end;

procedure BuildScreens(const Old: String; StartNow, DesktopNow: Boolean);
begin
  Ui := True;
  Host := WizardForm;
  OldVersion := Old;
  StartOn := StartNow;
  DesktopOn := DesktopNow;
  ExtractTemporaryFiles('*.png');
  WizardForm.ClientWidth := Px(WinW);
  WizardForm.ClientHeight := Px(WinH);
  BuildCover();

  // i pulsanti veri restano (servono per Invio ed Esc) ma fuori dalla finestra
  HideOld(WizardForm.NextButton);
  HideOld(WizardForm.BackButton);
  HideOld(WizardForm.CancelButton);
  NextClick := WizardForm.NextButton.OnClick;
  WizardForm.NextButton.OnClick := @EnterKey;

  ColorTitleBar();
  TimerId := SetTimer(0, 0, FrameMs, CreateCallback(@OnTimer));
end;

// mostra la schermata giusta. se spunta una pagina di Inno che qui non è disegnata si vede quella originale
procedure ShowScreen(PageID: Integer);
begin
  if not Ui then
    Exit;
  Options.Box.Visible := PageID = wpSelectDir;
  Progress.Box.Visible := (PageID = wpPreparing) or (PageID = wpInstalling);
  Done.Box.Visible := PageID = wpFinished;
  Cover.Visible := Options.Box.Visible or Progress.Box.Visible or Done.Box.Visible;
  // sotto c'è la pagina originale: va nascosta anche al tasto Tab
  WizardForm.OuterNotebook.Visible := not Cover.Visible;
  if not Cover.Visible then
  begin
    WizardForm.NextButton.Left := Px(WinW - 180);
    WizardForm.CancelButton.Left := Px(WinW - 95);
    Exit;
  end;
  if Progress.Box.Visible then SetMascot(Progress, Eating)
  else if Done.Box.Visible then SetMascot(Done, Jumping)
  else SetMascot(Options, Waving);
  // tornando a una versione più vecchia Invio annulla: si va avanti solo scegliendolo
  if Options.Box.Visible and Older then
    WizardForm.ActiveControl := Hots[CancelOptions].Button
  else if Options.Box.Visible then
    WizardForm.ActiveControl := Hots[InstallButton].Button
  else if Done.Box.Visible then
    WizardForm.ActiveControl := Hots[DoneButton].Button;
end;

// durante l'installazione "Annulla" chiede conferma
function AskStop(): Boolean;
var
  Labels: TArrayOfString;
begin
  SetArrayLength(Labels, 2);
  Labels[0] := M('StopNo');    // il primo è quello che si preme con Invio: continuare
  Labels[1] := M('StopYes');
  Result := TaskDialogMsgBox(M('StopTitle'), M('StopText'), mbConfirmation, MB_YESNO, Labels, 0) = IDNO;
  if Result then
    Progress.Note.Caption := M('UndoingNote');
end;

procedure ShowProgress(Current, Max: Integer);
var
  Part: Integer;
begin
  if (not Ui) or (Max <= 0) then
    Exit;
  Part := Current;
  while Max > 1000000 do
  begin
    Max := Max div 2;
    Part := Part div 2;
  end;
  Part := Part * 1000 div Max;
  PercentText.Caption := IntToStr(Part div 10) + '%';
  BarFill.Width := Px(454) * Part div 1000;
  BarTip.Left := Px(18) + BarFill.Width;
  if (Part >= 1000) and (not BarFull) then
  begin
    BarFull := True;
    LoadPng(BarEnd.PngImage, 'punta-piena');
  end;
end;

procedure StopScreens();
begin
  if TimerId <> 0 then
    KillTimer(0, TimerId);
  TimerId := 0;
  Mascot := nil;
end;

// ---- disinstallazione ----
// tre finestre uguali, una al posto dell'altra: la domanda, l'avanzamento (sopra a quella di Inno) e i saluti.
// le immagini stanno nella cartella dell'app, che sta per sparire: prima di tutto si copiano in quella temporanea

function CopyPictures(): Boolean;
var
  From: String;
  F: TFindRec;
begin
  From := ExpandConstant('{app}\disinstalla\');
  Result := FindFirst(From + '*.png', F);
  if Result then
  try
    repeat
      Result := CopyFile(From + F.Name, ExpandConstant('{tmp}\') + F.Name, False) and Result;
    until not FindNext(F);
  finally
    FindClose(F);
  end;
end;

procedure StartScreen(Form: TSetupForm);
begin
  StopScreens();
  Host := Form;
  Host.Caption := M('ByeWindowTitle');
  Host.ClientWidth := Px(WinW);
  Host.ClientHeight := Px(WinH);
  // davanti a tutto, come le finestre dell'app: altrimenti quelle la coprono (-1 = HWND_TOPMOST, $13 = senza spostarla né attivarla)
  SetWindowPos(Host.Handle, -1, 0, 0, 0, 0, $13);
  SetArrayLength(Hots, 0);
  Cover := Box(Host, 0, 0, WinW, WinH, ColWindow);
  Cover.BringToFront;
  ColorTitleBar();
  TimerId := SetTimer(0, 0, FrameMs, CreateCallback(@OnTimer));
end;

// i pulsanti veri che chiudono la finestra: stanno fuori, li premono quelli disegnati
function HiddenButton(Answer: Integer): TNewButton;
begin
  Result := TNewButton.Create(Host);
  Result.Parent := Host;
  Result.ModalResult := Answer;
  HideOld(Result);
end;

// mostra una finestra e aspetta un clic. Esc e la x valgono come "Annulla"
function RunScreen(const S: TScreen; NewMood: TMood; First: Integer): Boolean;
begin
  HiddenYes := HiddenButton(mrOk);
  HiddenNo := HiddenButton(mrCancel);
  HiddenNo.Cancel := True;
  HiddenEnter := HiddenButton(mrNone);
  HiddenEnter.Default := True;
  HiddenEnter.OnClick := @EnterKey;
  S.Box.Visible := True;
  SetMascot(S, NewMood);
  AskForm.ActiveControl := Hots[First].Button;
  try
    Result := AskForm.ShowModal() = mrOk;
  finally
    Mascot := nil;
    SetArrayLength(Hots, 0);
    AskForm.Free;
    AskForm := nil;
  end;
end;

function AskGoodbye(): Boolean;
var
  S: TScreen;
  L: TLabel;
begin
  AskForm := CreateCustomForm(ScaleX(WinW), ScaleY(WinH), False, False);
  StartScreen(AskForm);
  S := Screen(150, M('LeaveTitle'), M('LeaveNote'), 0);
  Card(S.Box, 290, 56, 'scheda', #$E74D, M('LeaveData'), M('LeaveDataNote'), L);
  Card(S.Box, 352, 56, 'scheda', #$E8B7, M('LeaveModels'), M('LeaveModelsNote'), L);
  NoButton := Hot(S.Box, 'tasto-grigio', 'tasto-grigio-su', M('Cancel'), M('Cancel'), 282, 466, 120, 34, 14, ColText);
  YesButton := Hot(S.Box, 'tasto-pieno', 'tasto-pieno-su', M('LeaveNow'), M('LeaveNow'), 410, 466, 120, 34, 14, ColAccentText);
  Result := RunScreen(S, Waving, NoButton);   // Invio annulla: si disinstalla solo scegliendolo
end;

procedure BuildGoodbye();
begin
  StartScreen(UninstallProgressForm);
  Progress := Screen(150, M('ByeTitle'), M('ByeNote'), 9);
  BuildBar(#$E74D, M('ByeFiles'));
  Progress.Box.Visible := True;
  SetMascot(Progress, Eating);
end;

// la barra segue quella di Inno, che sta sotto
procedure FollowUninstall();
begin
  if (AskForm = nil) and (Mascot <> nil) then
    ShowProgress(UninstallProgressForm.ProgressBar.Position, UninstallProgressForm.ProgressBar.Max);
end;

// qui la finestra di Inno non c'è già più
procedure SayGoodbye(Clean: Boolean);
var
  S: TScreen;
  Note: String;
begin
  AskForm := CreateCustomForm(ScaleX(WinW), ScaleY(WinH), False, False);
  StartScreen(AskForm);
  if Clean then Note := M('GoneNote') else Note := M('GoneAlmostNote');
  S := Screen(150, M('GoneTitle'), Note, 0);
  YesButton := Hot(S.Box, 'tasto-pieno', 'tasto-pieno-su', M('GoneNow'), M('GoneNow'), 410, 466, 120, 34, 14, ColAccentText);
  RunScreen(S, Waving, YesButton);
end;
