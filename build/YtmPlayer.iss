; Installer (Inno Setup 6): per user, no administrator rights. Build: ISCC /DVersion=1.0.0 build\YtmPlayer.iss
#ifndef Version
  #define Version "1.0.0"
#endif

[Setup]
AppId={{C2D9B7E4-61A5-4F38-8B0E-94D7A3F1526C}
AppName=YTM Player
AppVersion={#Version}
AppPublisher=Adam Lemanowicz
AppPublisherURL=https://github.com/Arder1980/YTM-Player
DefaultDirName={localappdata}\Programs\YTM Player
DisableProgramGroupPage=yes
DisableDirPage=yes
PrivilegesRequired=lowest
ArchitecturesAllowed=x64compatible
ArchitecturesInstallIn64BitMode=x64compatible
MinVersion=10.0.19041
OutputDir=..\artifacts
OutputBaseFilename=YTM-Player-{#Version}-setup
SetupIconFile=..\src\YtmPlayer\Assets\App.ico
UninstallDisplayIcon={app}\YtmPlayer.exe
Compression=lzma2/max
SolidCompression=yes
WizardStyle=modern
CloseApplications=no

[Languages]
Name: "en"; MessagesFile: "compiler:Default.isl"
Name: "pl"; MessagesFile: "compiler:Languages\Polish.isl"
Name: "de"; MessagesFile: "compiler:Languages\German.isl"
Name: "fr"; MessagesFile: "compiler:Languages\French.isl"
Name: "es"; MessagesFile: "compiler:Languages\Spanish.isl"
Name: "it"; MessagesFile: "compiler:Languages\Italian.isl"
Name: "ar"; MessagesFile: "compiler:Languages\Arabic.isl"
Name: "ja"; MessagesFile: "compiler:Languages\Japanese.isl"
Name: "ko"; MessagesFile: "compiler:Languages\Korean.isl"
Name: "pt"; MessagesFile: "compiler:Languages\BrazilianPortuguese.isl"
Name: "ru"; MessagesFile: "compiler:Languages\Russian.isl"
Name: "tr"; MessagesFile: "compiler:Languages\Turkish.isl"

[CustomMessages]
en.Autostart=Start YTM Player with Windows (in the notification area)
pl.Autostart=Uruchamiaj YTM Player z systemem Windows (w zasobniku)
de.Autostart=YTM Player mit Windows starten (im Infobereich)
fr.Autostart=Lancer YTM Player avec Windows (dans la zone de notification)
es.Autostart=Iniciar YTM Player con Windows (en el área de notificación)
it.Autostart=Avvia YTM Player con Windows (nell'area di notifica)
ar.Autostart=تشغيل YTM Player مع Windows (في منطقة الإعلام)
ja.Autostart=Windows の起動時に YTM Player を開始する (通知領域)
ko.Autostart=Windows 시작 시 YTM Player 실행 (알림 영역)
pt.Autostart=Iniciar o YTM Player com o Windows (na área de notificação)
ru.Autostart=Запускать YTM Player вместе с Windows (в области уведомлений)
tr.Autostart=YTM Player'ı Windows ile başlat (bildirim alanında)

[Tasks]
Name: "autostart"; Description: "{cm:Autostart}"; Check: FirstInstall
Name: "desktopicon"; Description: "{cm:CreateDesktopIcon}"; Flags: unchecked

[InstallDelete]
Type: filesandordirs; Name: "{app}\*"

[Files]
Source: "..\artifacts\app\*"; DestDir: "{app}"; Flags: recursesubdirs ignoreversion

[Icons]
Name: "{autoprograms}\YTM Player"; Filename: "{app}\YtmPlayer.exe"; AppUserModelID: "Arder1980.YtmPlayer"
Name: "{autodesktop}\YTM Player"; Filename: "{app}\YtmPlayer.exe"; AppUserModelID: "Arder1980.YtmPlayer"; Tasks: desktopicon

[Registry]
; Later the app itself turns this on and off, so an update leaves it alone.
Root: HKCU; Subkey: "Software\Microsoft\Windows\CurrentVersion\Run"; ValueType: string; ValueName: "YTM Player"; ValueData: """{app}\YtmPlayer.exe"" --tray"; Tasks: autostart; Check: FirstInstall
Root: HKCU; Subkey: "Software\Microsoft\Windows\CurrentVersion\Run"; ValueType: none; ValueName: "YTM Player"; Flags: uninsdeletevalue dontcreatekey

[Run]
Filename: "{app}\YtmPlayer.exe"; Description: "{cm:LaunchProgram,YTM Player}"; Flags: nowait postinstall skipifsilent

[Code]
var
  Updating: Boolean;

function FirstInstall: Boolean;
begin
  Result := not Updating;
end;

function InitializeSetup: Boolean;
begin
  Updating := FileExists(ExpandConstant('{localappdata}\Programs\YTM Player\YtmPlayer.exe'));
  Result := True;
end;

procedure QuitApp;
var
  Code: Integer;
begin
  if FileExists(ExpandConstant('{app}\YtmPlayer.exe')) then
  begin
    Exec(ExpandConstant('{app}\YtmPlayer.exe'), '--quit', '', SW_HIDE, ewWaitUntilTerminated, Code);
    Sleep(3000);
  end;
end;

function PrepareToInstall(var NeedsRestart: Boolean): String;
begin
  QuitApp;
  Result := '';
end;

procedure CurUninstallStepChanged(CurUninstallStep: TUninstallStep);
begin
  if CurUninstallStep = usUninstall then QuitApp;
end;
