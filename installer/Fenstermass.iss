#define AppVersion "2.1.0"
[Setup]
AppId={{ABDED584-B1A8-47FF-AFAF-1F12CF2FC177}
AppName=Fenstermaß
AppVersion={#AppVersion}
AppPublisher=BeierFabianIntellicon
AppPublisherURL=https://github.com/BeierFabianIntellicon/fenstermass
AppSupportURL=https://github.com/BeierFabianIntellicon/fenstermass/issues
DefaultDirName={localappdata}\Programs\Fenstermass
DefaultGroupName=Fenstermaß
DisableProgramGroupPage=yes
PrivilegesRequired=lowest
ArchitecturesAllowed=x64compatible
ArchitecturesInstallIn64BitMode=x64compatible
MinVersion=10.0.22000
WizardStyle=modern
SetupIconFile=..\assets\Fenstermass.ico
UninstallDisplayIcon={app}\Fenstermass.exe
OutputDir=..\dist
OutputBaseFilename=Fenstermass-Setup-{#AppVersion}-x64
VersionInfoVersion={#AppVersion}.0
VersionInfoProductName=Fenstermaß
Compression=lzma2
SolidCompression=yes
CloseApplications=yes
RestartApplications=no

[Languages]
Name: "de"; MessagesFile: "compiler:Languages\German.isl"
[Tasks]
Name: "desktopicon"; Description: "Verknüpfung auf dem Desktop erstellen"; Flags: unchecked
[Files]
Source: "..\dist\Fenstermass.exe"; DestDir: "{app}"; Flags: ignoreversion
[Icons]
Name: "{autoprograms}\Fenstermaß"; Filename: "{app}\Fenstermass.exe"
Name: "{autodesktop}\Fenstermaß"; Filename: "{app}\Fenstermass.exe"; Tasks: desktopicon
[Run]
Filename: "{app}\Fenstermass.exe"; Description: "Fenstermaß starten"; Flags: nowait postinstall skipifsilent

[Code]
function StopResidentApp: Boolean;
var
  AppExe: String;
  MajorMinor, BuildRevision: Cardinal;
  ResultCode: Integer;
begin
  Result := True;
  AppExe := ExpandConstant('{app}\Fenstermass.exe');
  if GetVersionNumbers(AppExe, MajorMinor, BuildRevision) and (MajorMinor >= $00020001) then
    Result := Exec(AppExe, '--exit', '', SW_HIDE, ewWaitUntilTerminated, ResultCode) and (ResultCode = 0);
end;

function PrepareToInstall(var NeedsRestart: Boolean): String;
begin
  if not StopResidentApp then
    Result := 'Fenstermaß konnte seine Menüeinträge noch nicht entfernen. Bitte erneut versuchen.';
end;

function InitializeUninstall: Boolean;
begin
  Result := StopResidentApp;
  if not Result then
    MsgBox('Fenstermaß konnte seine Menüeinträge noch nicht entfernen. Bitte erneut versuchen.', mbError, MB_OK);
end;
