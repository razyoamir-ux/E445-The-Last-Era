#define AppName "E445: The Last Era"
#define AppVersion "0.1.0"
#define AppPublisher "E445 Studio"
#define GameExe "E445.exe"

[Setup]
AppId={{A445B0E1-6B3C-4C9D-8E5A-445E20270001}
AppName={#AppName}
AppVersion={#AppVersion}
AppPublisher={#AppPublisher}
DefaultDirName={autopf}\E445 The Last Era
DefaultGroupName={#AppName}
OutputDir=..\build\release
OutputBaseFilename=E445-Setup
Compression=lzma2
SolidCompression=yes
WizardStyle=modern
ArchitecturesInstallIn64BitMode=x64
UninstallDisplayIcon={app}\{#GameExe}

[Files]
Source: "..\build\windows\*"; DestDir: "{app}"; Flags: ignoreversion recursesubdirs createallsubdirs

[Icons]
Name: "{autoprograms}\{#AppName}"; Filename: "{app}\{#GameExe}"
Name: "{autodesktop}\{#AppName}"; Filename: "{app}\{#GameExe}"; Tasks: desktopicon

[Tasks]
Name: "desktopicon"; Description: "Create a desktop shortcut"; GroupDescription: "Additional icons:"

[Run]
Filename: "{app}\{#GameExe}"; Description: "Launch E445"; Flags: postinstall nowait skipifsilent
