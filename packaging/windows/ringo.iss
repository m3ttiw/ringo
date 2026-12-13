; Per-user installer, no admin rights needed.
; Built by the release workflow: ISCC /DAppVersion=1.2.3 packaging\windows\ringo.iss

#ifndef AppVersion
  #define AppVersion "0.0.0"
#endif

[Setup]
AppId={{6C1F0A52-8D3B-4E7A-9B61-2F4C8E0D7A13}
AppName=Ringo
AppVersion={#AppVersion}
AppPublisher=Mattia Patruno
AppPublisherURL=https://github.com/m3ttiw/ringo
DefaultDirName={localappdata}\Programs\Ringo
DisableProgramGroupPage=yes
DisableDirPage=yes
PrivilegesRequired=lowest
ArchitecturesAllowed=x64compatible
ArchitecturesInstallIn64BitMode=x64compatible
OutputDir=..\..\dist
OutputBaseFilename=ringo-{#AppVersion}-setup-win-x64
SetupIconFile=..\..\src\Ringo\Assets\ringo.ico
UninstallDisplayIcon={app}\Ringo.exe
Compression=lzma2
SolidCompression=yes
WizardStyle=modern
CloseApplications=yes

[Languages]
Name: "en"; MessagesFile: "compiler:Default.isl"
Name: "it"; MessagesFile: "compiler:Languages\Italian.isl"

[CustomMessages]
en.AutoStart=Start Ringo when I sign in to Windows
it.AutoStart=Avvia Ringo all'accesso a Windows

[Tasks]
Name: "autostart"; Description: "{cm:AutoStart}"

[Files]
Source: "..\..\dist\win-x64\Ringo.exe"; DestDir: "{app}"; Flags: ignoreversion

[Icons]
Name: "{autoprograms}\Ringo"; Filename: "{app}\Ringo.exe"

[Registry]
Root: HKCU; Subkey: "Software\Microsoft\Windows\CurrentVersion\Run"; ValueType: string; ValueName: "Ringo"; ValueData: """{app}\Ringo.exe"""; Tasks: autostart

[Run]
Filename: "{app}\Ringo.exe"; Description: "{cm:LaunchProgram,Ringo}"; Flags: nowait postinstall skipifsilent

[UninstallRun]
Filename: "{sys}\taskkill.exe"; Parameters: "/im Ringo.exe /f"; Flags: runhidden; RunOnceId: "StopRingo"
Filename: "{sys}\reg.exe"; Parameters: "delete HKCU\Software\Microsoft\Windows\CurrentVersion\Run /v Ringo /f"; Flags: runhidden; RunOnceId: "RemoveAutostart"
