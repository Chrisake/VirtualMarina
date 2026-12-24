; The installer of the VirtualMarina Designer. Built by VirtualMarina.Designer.Setup.csproj, which publishes the
; designer first and passes AppVersion, FileVersion and PublishDir; it is not meant to be compiled on its own.

#ifndef PublishDir
  #error Build VirtualMarina.Designer.Setup.csproj rather than this script
#endif

#define AppName "VirtualMarina Designer"
#define AppExe "VirtualMarina.Designer.exe"

[Setup]
; Identifies the program to Windows across versions, so that a newer setup upgrades it in place. Never change it.
AppId={{7C1E5B0A-94D3-4F6E-8A27-3B5D90C6F142}
AppName={#AppName}
AppVersion={#AppVersion}
AppPublisher=VirtualMarina
VersionInfoVersion={#FileVersion}
VersionInfoDescription={#AppName} Setup

; For the current user unless asked otherwise, which needs no administrator.
PrivilegesRequired=lowest
PrivilegesRequiredOverridesAllowed=dialog commandline
DefaultDirName={autopf}\{#AppName}
DisableProgramGroupPage=yes
SetupIconFile=..\VirtualMarina.Designer.Common\designer.ico
UninstallDisplayName={#AppName}
UninstallDisplayIcon={app}\{#AppExe}

; What .NET 8 runs on: 64-bit Windows 10 1607 or later. Inno Setup 6.3 renamed the architecture, to cover Arm64 too.
MinVersion=10.0.14393
#if Ver >= 0x06030000
ArchitecturesAllowed=x64compatible
ArchitecturesInstallIn64BitMode=x64compatible
#else
ArchitecturesAllowed=x64
ArchitecturesInstallIn64BitMode=x64
#endif

WizardStyle=modern
Compression=lzma2/max
SolidCompression=yes

[Languages]
Name: "en"; MessagesFile: "compiler:Default.isl"
; Inno Setup ships no Greek translation. What ours leaves out falls back to the English in front of it.
Name: "el"; MessagesFile: "compiler:Default.isl,Languages\Greek.isl"

[Tasks]
Name: "desktopicon"; Description: "{cm:CreateDesktopIcon}"; GroupDescription: "{cm:AdditionalIcons}"

[Files]
Source: "{#PublishDir}\*"; DestDir: "{app}"; Excludes: "*.pdb,*.xml"; Flags: ignoreversion recursesubdirs createallsubdirs
Source: "..\..\LICENSE"; DestDir: "{app}"; DestName: "LICENSE.txt"; Flags: ignoreversion

[Icons]
Name: "{autoprograms}\{#AppName}"; Filename: "{app}\{#AppExe}"
Name: "{autodesktop}\{#AppName}"; Filename: "{app}\{#AppExe}"; Tasks: desktopicon

[Run]
Filename: "{app}\{#AppExe}"; Description: "{cm:LaunchProgram,{#AppName}}"; Flags: nowait postinstall skipifsilent
