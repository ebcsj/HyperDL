#define AppName "HyperDL"
#define AppVersion "1.4.1.0"
#define AppPublisher "Kerby Chow"

[Setup]
AppId={{B9B178A3-0C48-4E9F-96DF-6CB3BA034AF3}
AppName={#AppName}
AppVersion={#AppVersion}
AppPublisher={#AppPublisher}
DefaultDirName={localappdata}\Programs\HyperDL
DefaultGroupName=HyperDL
ArchitecturesAllowed=x64compatible
ArchitecturesInstallIn64BitMode=x64compatible
PrivilegesRequired=lowest
Uninstallable=yes
UninstallDisplayName=HyperDL
UninstallDisplayIcon={app}\HyperDL.exe
AppMutex=HyperDL.SingleInstance.v2
CloseApplications=yes
RestartApplications=no
OutputDir=Output
OutputBaseFilename=HyperDL_Setup
Compression=lzma2
SolidCompression=yes
WizardStyle=modern

[Tasks]
Name: "desktopicon"; Description: "Create a desktop shortcut"; GroupDescription: "Additional shortcuts:"; Flags: unchecked

[Registry]
Root: HKCU; Subkey: "Software\Classes\hyperdl"; ValueType: string; ValueName: ""; ValueData: "URL:HyperDL Download Protocol"; Flags: uninsdeletekey
Root: HKCU; Subkey: "Software\Classes\hyperdl"; ValueType: string; ValueName: "URL Protocol"; ValueData: ""
Root: HKCU; Subkey: "Software\Classes\hyperdl\DefaultIcon"; ValueType: string; ValueName: ""; ValueData: "{app}\HyperDL.exe,0"
Root: HKCU; Subkey: "Software\Classes\hyperdl\shell\open\command"; ValueType: string; ValueName: ""; ValueData: """{app}\HyperDL.exe"" ""%1"""
; Runtime native-messaging registration is per-browser. Remove both supported
; browser registrations on uninstall; user settings/history are left intact.
Root: HKCU; Subkey: "Software\Google\Chrome\NativeMessagingHosts\com.ebcsj.hyperdl"; Flags: uninsdeletekey
Root: HKCU; Subkey: "Software\Microsoft\Edge\NativeMessagingHosts\com.ebcsj.hyperdl"; Flags: uninsdeletekey

[UninstallDelete]
; The native-host manifest is integration data, not user download history.
Type: files; Name: "{localappdata}\HyperDL\com.ebcsj.hyperdl.json"

[Files]
; Debug symbols (.pdb) embed local build paths and are not needed at runtime,
; so they are never shipped in the installer or the portable package.
Source: "..\artifacts\publish\HyperDL\*"; DestDir: "{app}"; Excludes: "*.pdb"; Flags: ignoreversion recursesubdirs createallsubdirs

[Icons]
Name: "{group}\HyperDL"; Filename: "{app}\HyperDL.exe"; WorkingDir: "{app}"
Name: "{group}\Uninstall HyperDL"; Filename: "{uninstallexe}"
Name: "{autodesktop}\HyperDL"; Filename: "{app}\HyperDL.exe"; WorkingDir: "{app}"; Tasks: desktopicon

[Run]
Filename: "{app}\HyperDL.exe"; Description: "Launch HyperDL"; Flags: nowait postinstall skipifsilent
