; E445 compressed Windows x64 installer
; Compile after the Unity player exists at Build/Windows/E445.exe.

#define AppName "E445: THE LAST ERA"
#define AppVersion "0.1.0"
#define AppExe "E445.exe"

[Setup]
AppId={{8E445A21-5F13-4D43-9B1E-445A20261120}
AppName={#AppName}
AppVersion={#AppVersion}
AppPublisher=E445 Studio
DefaultDirName={localappdata}\Programs\E445 The Last Era
DefaultGroupName=E445: THE LAST ERA
DisableProgramGroupPage=yes
PrivilegesRequired=lowest
ArchitecturesAllowed=x64
ArchitecturesInstallIn64BitMode=x64
MinVersion=6.1
OutputDir=..\Release
OutputBaseFilename=E445-Setup
Compression=lzma2/ultra64
SolidCompression=yes
WizardStyle=modern
UninstallDisplayIcon={app}\{#AppExe}
ExtraDiskSpaceRequired=3221225472
SetupLogging=yes
CloseApplications=yes

[Languages]
Name: "english"; MessagesFile: "compiler:Default.isl"

[Tasks]
Name: "desktopicon"; Description: "ساخت میان‌بر روی دسکتاپ"; GroupDescription: "میان‌برها:"; Flags: unchecked

[Files]
Source: "..\Build\Windows\*"; DestDir: "{app}"; Flags: ignoreversion recursesubdirs createallsubdirs

[Icons]
Name: "{group}\E445: THE LAST ERA"; Filename: "{app}\{#AppExe}"; WorkingDir: "{app}"
Name: "{autodesktop}\E445: THE LAST ERA"; Filename: "{app}\{#AppExe}"; WorkingDir: "{app}"; Tasks: desktopicon

[Run]
Filename: "{app}\{#AppExe}"; Description: "اجرای E445: THE LAST ERA"; Flags: postinstall nowait skipifsilent
