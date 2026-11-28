#ifndef AppVersion
  #error Compile through Packaging, which passes AppVersion, FileVersion, Architecture, SetupArch, SourceDir, RepoRoot, OutputDir and OutputName.
#endif

#define AppGuid "A2C1B8B4-003F-4278-98C4-452DC74E1264"
#define AppName "Nekosia API App"
#define AppExeName "Nekosia API.exe"

[Setup]
AppId={{{#AppGuid}}
; The same name as the mutex created in Desktop.cs
AppMutex=NekosiaApiApp.Installer
AppName={#AppName}
AppVersion={#AppVersion}
VersionInfoVersion={#FileVersion}
VersionInfoDescription={#AppName} Setup
AppPublisher=Nekosia
AppPublisherURL=https://nekosia.cat
AppSupportURL=https://nekosia.cat/#support
AppUpdatesURL=https://github.com/Nekosia-API/Anime-Images-App/releases
AppCopyright=Copyright (C) 2024-2026 Nekosia
DefaultDirName={autopf}\{#AppName}
OutputDir={#OutputDir}
OutputBaseFilename={#OutputName}
LicenseFile={#RepoRoot}\LICENSE
ArchitecturesAllowed={#Architecture}
#if Architecture != "x86compatible"
ArchitecturesInstallIn64BitMode={#Architecture}
#endif
SetupArchitecture={#SetupArch}
MinVersion=10.0.18362
PrivilegesRequired=lowest
DisableProgramGroupPage=yes
CloseApplications=yes
Compression=lzma2/max
SolidCompression=yes
WizardStyle=modern dynamic
SetupIconFile={#RepoRoot}\NekosApp\Resources\Images\catgirl.ico
UninstallDisplayIcon={app}\{#AppExeName}
UninstallDisplayName={#AppName}

[Languages]
Name: "english"; MessagesFile: "compiler:Default.isl"
Name: "polish"; MessagesFile: "compiler:Languages\Polish.isl"

[Tasks]
Name: "desktopicon"; Description: "{cm:CreateDesktopIcon}"; GroupDescription: "{cm:AdditionalIcons}"; Flags: unchecked

[Files]
Source: "{#SourceDir}\*"; DestDir: "{app}"; Flags: ignoreversion recursesubdirs createallsubdirs

[Icons]
Name: "{autoprograms}\{#AppName}"; Filename: "{app}\{#AppExeName}"
Name: "{autodesktop}\{#AppName}"; Filename: "{app}\{#AppExeName}"; Tasks: desktopicon

[Registry]
; The app writes this value when "Start at login" is enabled
Root: HKCU; Subkey: "Software\Microsoft\Windows\CurrentVersion\Run"; ValueName: "NekosiaAPI"; ValueType: none; Flags: dontcreatekey uninsdeletevalue

[Run]
Filename: "{app}\{#AppExeName}"; WorkingDir: "{app}"; Description: "{cm:LaunchProgram,{#AppName}}"; Flags: nowait postinstall skipifsilent
