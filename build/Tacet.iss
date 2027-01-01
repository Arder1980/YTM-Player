; Installer (Inno Setup 6): per user, no administrator rights. Build: ISCC /DVersion=1.0.0 build\Tacet.iss
#ifndef Version
  #define Version "1.0.0"
#endif

[Setup]
AppId={{7B0E6A52-3D0F-4C0B-9E67-5E1B6C8C4F21}
AppName=Tacet
AppVersion={#Version}
AppPublisher=Arder1980
AppPublisherURL=https://github.com/Arder1980/Tacet
DefaultDirName={localappdata}\Programs\Tacet
DisableProgramGroupPage=yes
DisableDirPage=yes
PrivilegesRequired=lowest
ArchitecturesAllowed=x64compatible
ArchitecturesInstallIn64BitMode=x64compatible
MinVersion=10.0.19041
OutputDir=..\artifacts
OutputBaseFilename=Tacet-{#Version}-setup
SetupIconFile=..\src\Tacet\Assets\Tacet.ico
UninstallDisplayIcon={app}\Tacet.exe
Compression=lzma2/max
SolidCompression=yes
WizardStyle=modern
CloseApplications=no

[Languages]
Name: "en"; MessagesFile: "compiler:Default.isl"
Name: "pl"; MessagesFile: "compiler:Languages\Polish.isl"

[CustomMessages]
en.Autostart=Start Tacet with Windows (in the notification area)
pl.Autostart=Uruchamiaj Tacet z systemem Windows (w zasobniku)

[Tasks]
Name: "autostart"; Description: "{cm:Autostart}"; Check: FirstInstall
Name: "desktopicon"; Description: "{cm:CreateDesktopIcon}"; Flags: unchecked

[InstallDelete]
Type: filesandordirs; Name: "{app}\*"

[Files]
Source: "..\artifacts\app\*"; DestDir: "{app}"; Flags: recursesubdirs ignoreversion

[Icons]
Name: "{autoprograms}\Tacet"; Filename: "{app}\Tacet.exe"; AppUserModelID: "Arder1980.Tacet"
Name: "{autodesktop}\Tacet"; Filename: "{app}\Tacet.exe"; AppUserModelID: "Arder1980.Tacet"; Tasks: desktopicon

[Registry]
; Later the app itself turns this on and off, so an update leaves it alone.
Root: HKCU; Subkey: "Software\Microsoft\Windows\CurrentVersion\Run"; ValueType: string; ValueName: "Tacet"; ValueData: """{app}\Tacet.exe"" --tray"; Tasks: autostart; Check: FirstInstall
Root: HKCU; Subkey: "Software\Microsoft\Windows\CurrentVersion\Run"; ValueType: none; ValueName: "Tacet"; Flags: uninsdeletevalue dontcreatekey

[Run]
Filename: "{app}\Tacet.exe"; Description: "{cm:LaunchProgram,Tacet}"; Flags: nowait postinstall skipifsilent

[Code]
var
  Updating: Boolean;

function FirstInstall: Boolean;
begin
  Result := not Updating;
end;

function InitializeSetup: Boolean;
begin
  Updating := FileExists(ExpandConstant('{localappdata}\Programs\Tacet\Tacet.exe'));
  Result := True;
end;

procedure QuitApp;
var
  Code: Integer;
begin
  if FileExists(ExpandConstant('{app}\Tacet.exe')) then
  begin
    Exec(ExpandConstant('{app}\Tacet.exe'), '--quit', '', SW_HIDE, ewWaitUntilTerminated, Code);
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
