[Setup]
AppId=Kompikus.AltKeys
AppName=AltKeys
AppVersion=1.0.0
AppPublisher=Kompikus
AppPublisherURL=https://github.com/Kompikus/AltKeys
DefaultDirName={localappdata}\Programs\AltKeys
PrivilegesRequired=lowest
DisableProgramGroupPage=yes
OutputDir=..\dist
OutputBaseFilename=AltKeys-Setup
SetupIconFile=..\app.ico
UninstallDisplayIcon={app}\AltKeys.exe
Compression=lzma2/max
SolidCompression=yes
MinVersion=10.0

[Languages]
Name: "ru"; MessagesFile: "compiler:Languages\Russian.isl"
Name: "en"; MessagesFile: "compiler:Default.isl"

[CustomMessages]
ru.StartAtLogin=Запускать AltKeys при входе в Windows
en.StartAtLogin=Start AltKeys when I sign in to Windows

[Tasks]
Name: "startup"; Description: "{cm:StartAtLogin}"

[Files]
Source: "..\dist\AltKeys.exe"; DestDir: "{app}"; Flags: ignoreversion

[Icons]
Name: "{userprograms}\AltKeys"; Filename: "{app}\AltKeys.exe"

[Registry]
Root: HKCU; Subkey: "Software\Microsoft\Windows\CurrentVersion\Run"; ValueType: string; ValueName: "AltKeys"; ValueData: """{app}\AltKeys.exe"" --tray"; Tasks: startup

[Code]
procedure ClearInstalledStartup;
var
  Command: String;
  Key: String;
begin
  Key := 'Software\Microsoft\Windows\CurrentVersion\Run';
  if RegQueryStringValue(HKCU, Key, 'AltKeys', Command) and
     (CompareText(Command, ExpandConstant('"{app}\AltKeys.exe" --tray')) = 0) then
    RegDeleteValue(HKCU, Key, 'AltKeys');
end;

procedure CurStepChanged(CurStep: TSetupStep);
begin
  if (CurStep = ssPostInstall) and not WizardIsTaskSelected('startup') then
    ClearInstalledStartup;
end;

procedure CurUninstallStepChanged(CurUninstallStep: TUninstallStep);
begin
  if CurUninstallStep = usUninstall then
    ClearInstalledStartup;
end;
