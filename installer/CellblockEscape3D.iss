; Inno Setup script for the Windows installer (CellblockEscape3D-Setup.exe).
; Build:  iscc installer\CellblockEscape3D.iss   (SourceDir = the Unity "Build" folder)

#ifndef AppVersion
  #define AppVersion "1.0.0"
#endif
#ifndef SourceDir
  #define SourceDir "..\Build"
#endif
#ifndef OutDir
  #define OutDir ".."
#endif

[Setup]
AppId={{6E2D9B14-3F7A-4C85-A1D0-8B5C7E93F2A6}
AppName=Cellblock Escape 3D
AppVersion={#AppVersion}
AppVerName=Cellblock Escape 3D {#AppVersion}
AppPublisher=WilBrown Creative
AppPublisherURL=https://wilbrown.net/cellblockescape/
AppSupportURL=https://github.com/willowbrown/CellblockEscape3D/issues
AppUpdatesURL=https://github.com/willowbrown/CellblockEscape3D/releases
VersionInfoVersion={#AppVersion}
DefaultDirName={autopf}\Cellblock Escape 3D
DefaultGroupName=Cellblock Escape 3D
DisableProgramGroupPage=yes
PrivilegesRequired=lowest
PrivilegesRequiredOverridesAllowed=dialog
ArchitecturesAllowed=x64compatible
ArchitecturesInstallIn64BitMode=x64compatible
OutputDir={#OutDir}
OutputBaseFilename=CellblockEscape3D-Setup
UninstallDisplayIcon={app}\CellblockEscape3D.exe
SetupIconFile=icon.ico
UninstallDisplayName=Cellblock Escape 3D
Compression=lzma2
SolidCompression=yes
WizardStyle=modern
CloseApplications=yes

[Languages]
Name: "english"; MessagesFile: "compiler:Default.isl"

[Tasks]
Name: "desktopicon"; Description: "Create a &desktop shortcut"; GroupDescription: "Shortcuts:"; Flags: unchecked

[Files]
Source: "{#SourceDir}\*"; DestDir: "{app}"; Flags: ignoreversion recursesubdirs createallsubdirs

[Icons]
Name: "{autoprograms}\Cellblock Escape 3D"; Filename: "{app}\CellblockEscape3D.exe"; IconFilename: "{app}\CellblockEscape3D.exe"
Name: "{autodesktop}\Cellblock Escape 3D"; Filename: "{app}\CellblockEscape3D.exe"; IconFilename: "{app}\CellblockEscape3D.exe"; Tasks: desktopicon

[Run]
Filename: "{app}\CellblockEscape3D.exe"; Description: "Start Cellblock Escape 3D"; Flags: nowait postinstall skipifsilent
