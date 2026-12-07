// Compile against a clean, extracted Windows release ZIP. See installer/README.md.
#ifndef PayloadDir
  #error Define PayloadDir as the absolute path to the extracted Windows x64 release.
#endif
#define AppExe "Snipping Tool+.exe"
#define ProjectURL "https://github.com/Ethan-H147/Snipping-Tool-Plus"
#define ProductVersion GetStringFileInfo(AddBackslash(PayloadDir) + AppExe, "ProductVersion")
#define ReleaseVersion Copy(ProductVersion, 1, Pos("+", ProductVersion + "+") - 1)
#define ProductID "Ethan-H147.SnippingToolPlus"

[Setup]
AppId={#ProductID}
AppName=Snipping Tool+
AppVersion={#ReleaseVersion}
AppPublisher=Ethan-H147
AppPublisherURL={#ProjectURL}
AppSupportURL={#ProjectURL}/issues
AppUpdatesURL={#ProjectURL}/releases
DefaultDirName={localappdata}\Programs\Snipping Tool+
DisableDirPage=yes
PrivilegesRequired=lowest
ArchitecturesAllowed=x64compatible
ArchitecturesInstallIn64BitMode=x64compatible
MinVersion=10.0.19041
UninstallDisplayIcon={app}\{#AppExe}
SetupIconFile=..\SnippingToolPlus-investigation\SnippingToolPlus\app.ico
OutputBaseFilename=Snipping-Tool-Plus-Setup-win-x64
VersionInfoVersion={#GetVersionNumbersString(AddBackslash(PayloadDir) + AppExe)}
WizardStyle=modern
Compression=lzma2/fast
SolidCompression=yes
RestartApplications=no

[Files]
Source: "{#PayloadDir}\*"; DestDir: "{app}"; Excludes: "settings.json,regions.json"; Flags: ignoreversion recursesubdirs

[Icons]
Name: "{userprograms}\Snipping Tool+"; Filename: "{app}\{#AppExe}"; WorkingDir: "{app}"

[Tasks]
Name: "startup"; Description: "Start Snipping Tool+ when I sign in to Windows"; Flags: unchecked; Check: FirstInstall

[Registry]
Root: HKCU; Subkey: "Software\Microsoft\Windows\CurrentVersion\Run"; ValueType: string; ValueName: "Snipping Tool+"; ValueData: """{app}\{#AppExe}"" --background"; Tasks: startup; Check: FirstInstall

[Run]
Filename: "{app}\{#AppExe}"; WorkingDir: "{app}"; Description: "Launch Snipping Tool+"; Flags: nowait postinstall skipifsilent

[Code]
const
  RunKey = 'Software\Microsoft\Windows\CurrentVersion\Run';
var
  IsFirstInstall: Boolean;

function FirstInstall: Boolean;
begin
  Result := IsFirstInstall;
end;

function InitializeSetup: Boolean;
begin
  IsFirstInstall := not RegKeyExists(HKCU64,
    'Software\Microsoft\Windows\CurrentVersion\Uninstall\{#ProductID}_is1');
  Result := True;
end;

function RegisterAppMessage(const Name: String): Cardinal;
  external 'RegisterWindowMessageW@user32.dll stdcall';
function PostAppMessage(Window: HWND; Msg: Cardinal; WParam, LParam: Longint): Boolean;
  external 'PostMessageW@user32.dll stdcall';

// Program.cs scopes its mutex and quit message to the executable's folder.
// Closing that instance leaves portable copies running in other directories.
function CloseInstalledApp: Boolean;
var
  Id, Mutex: String;
  Msg: Cardinal;
  Attempt: Integer;
begin
  Id := Uppercase(Copy(GetSHA256OfString(Utf8Encode(Uppercase(
    AddBackslash(ExpandConstant('{app}'))))), 1, 16));
  Mutex := 'Local\QuietSnip.' + Id;
  Result := not CheckForMutexes(Mutex);
  if Result then Exit;
  Msg := RegisterAppMessage('QuietSnip.ShowSettings.' + Id);
  if Msg = 0 then Exit;
  for Attempt := 1 to 100 do begin
    if (Attempt mod 10) = 1 then
      PostAppMessage($FFFF, Msg, 1, 0);
    Sleep(100);
    Result := not CheckForMutexes(Mutex);
    if Result then Exit;
  end;
end;

function PrepareToInstall(var NeedsRestart: Boolean): String;
begin
  if not CloseInstalledApp then
    Result := 'Quit Snipping Tool+ from the system tray, then try again.';
end;

procedure CurUninstallStepChanged(Step: TUninstallStep);
var
  Current, InstalledCommand: String;
begin
  if Step <> usUninstall then Exit;
  if not CloseInstalledApp then
    RaiseException('Quit Snipping Tool+ from the system tray, then try uninstalling again.');
  InstalledCommand := '"' + ExpandConstant('{app}\{#AppExe}') + '" --background';
  if RegQueryStringValue(HKCU64, RunKey, 'Snipping Tool+', Current) then begin
    if CompareText(Current, InstalledCommand) = 0 then begin
      if RegDeleteValue(HKCU64, RunKey, 'Snipping Tool+') then
        Log('Removed the sign-in entry for this installation.');
    end;
  end;
end;
