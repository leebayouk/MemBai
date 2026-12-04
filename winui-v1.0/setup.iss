; MemBai - Inno Setup script
; Makes a real setup.exe installer from the published standalone build.
; Free Inno Setup: https://jrsoftware.org/isdl.php
;
; How to use it (on your Windows PC):
; 1. In Visual Studio, publish the project with the "Standalone" profile
;    (right-click project > Publish). That puts one big .exe in
;    bin\Publish\ (MemBai.exe).
; 2. Install Inno Setup (free) and open this file in Inno Setup Compiler.
; 3. Press Ctrl+F9 (Compile). It writes MemBai-Setup.exe next to this script.
; 4. Run that setup.exe on any Windows 10/11 PC. It installs MemBai,
;    creates a Start Menu shortcut and a desktop shortcut, and you can
;    uninstall it from Settings > Apps like any other app.
; Your settings stay in LocalSettings, so installing or uninstalling
; never deletes them.

#define MyAppName "MemBai"
#define MyAppVersion "1.0"
#define MyAppExeName "MemBai.exe"

[Setup]
AppId={{3F7A1B2C-9D4E-4A6B-8C3D-2E5F6A7B8C9D}
AppName={#MyAppName}
AppVersion={#MyAppVersion}
DefaultDirName={autopf}\{#MyAppName}
DefaultGroupName={#MyAppName}
DisableProgramGroupPage=yes
OutputDir=.
OutputBaseFilename=MemBai-Setup
SetupIconFile=Assets\MemBai.ico
Compression=lzma
SolidCompression=yes
WizardStyle=modern
ArchitecturesAllowed=x64compatible
ArchitecturesInstallIn64BitMode=x64compatible
UninstallDisplayName={#MyAppName}
UninstallDisplayIcon={app}\{#MyAppExeName}

[Languages]
Name: "english"; MessagesFile: "compiler:Default.isl"

[Tasks]
Name: "desktopicon"; Description: "{cm:CreateDesktopIcon}"; GroupDescription: "{cm:AdditionalIcons}"; Flags: unchecked

[Files]
Source: "bin\Publish\{#MyAppExeName}"; DestDir: "{app}"; Flags: ignoreversion
; The icon is taken from the source Assets folder, not the publish
; output: a single-file publish does not copy it to bin\Publish.
Source: "Assets\MemBai.ico"; DestDir: "{app}\Assets"; Flags: ignoreversion

[Icons]
Name: "{group}\{#MyAppName}"; Filename: "{app}\{#MyAppExeName}"
Name: "{autodesktop}\{#MyAppName}"; Filename: "{app}\{#MyAppExeName}"; Tasks: desktopicon

[Run]
Filename: "{app}\{#MyAppExeName}"; Description: "{cm:LaunchProgram,{#StringChange(MyAppName, '&', '&&')}}"; Flags: nowait postinstall skipifsilent
