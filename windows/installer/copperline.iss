; Copperline installer for Windows 10/11 x64 (Inno Setup 6).
; Built by GitHub Actions: ISCC /DAppVersion=2.0.0 windows\installer\copperline.iss
#ifndef AppVersion
  #define AppVersion "2.0.0"
#endif

[Setup]
AppId={{8C1E2B5A-6D3F-4B8E-9A71-3C0F5D2E4B19}
AppName=Copperline
AppVersion={#AppVersion}
AppVerName=Copperline {#AppVersion}
AppPublisher=masluny
AppPublisherURL=https://github.com/masluny/Copperline
DefaultDirName={autopf}\Copperline
DefaultGroupName=Copperline
DisableProgramGroupPage=yes
; Per-user by default, so no administrator prompt; an admin can choose all users.
PrivilegesRequired=lowest
PrivilegesRequiredOverridesAllowed=dialog
ArchitecturesAllowed=x64compatible
ArchitecturesInstallIn64BitMode=x64compatible
; Windows 10 1903 and later ship .NET Framework 4.8.
MinVersion=10.0.18362
OutputDir=..\..\dist
OutputBaseFilename=Copperline-{#AppVersion}-Windows-Setup
SetupIconFile=..\src\Copperline.ico
UninstallDisplayIcon={app}\Copperline.exe
UninstallDisplayName=Copperline
WizardStyle=modern
Compression=lzma2/max
SolidCompression=yes
CloseApplications=yes

[Languages]
Name: "polish"; MessagesFile: "compiler:Languages\Polish.isl"
Name: "english"; MessagesFile: "compiler:Default.isl"

[Tasks]
Name: "desktopicon"; Description: "{cm:CreateDesktopIcon}"; GroupDescription: "{cm:AdditionalIcons}"; Flags: unchecked

[Files]
Source: "..\out\Copperline.exe"; DestDir: "{app}"; Flags: ignoreversion
Source: "..\out\CopperDSP.dll"; DestDir: "{app}"; Flags: ignoreversion

[Icons]
Name: "{autoprograms}\Copperline"; Filename: "{app}\Copperline.exe"
Name: "{autodesktop}\Copperline"; Filename: "{app}\Copperline.exe"; Tasks: desktopicon

[Run]
Filename: "{app}\Copperline.exe"; Description: "{cm:LaunchProgram,Copperline}"; Flags: nowait postinstall skipifsilent
