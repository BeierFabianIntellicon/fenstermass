#define AppVersion "2.0.0"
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
