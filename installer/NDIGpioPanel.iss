#define MyAppName "NDI GPIO Panel"
#define MyAppVersion "1.3.2"
#define MyAppExeName "NDIGpioPanel.exe"
#define MyOutputBase "NDIGpioPanelSetup_1.3.2"
#define MyAppRoot ".."
#define MyBuildDir MyAppRoot + "\bin\x64\Release\net8.0-windows"
#define MyDotNetRuntimeInstaller "Dependencies\windowsdesktop-runtime-8.0.0-win-x64.exe"
#define MyDotNetMinVersion "8.0.0"
#define MyResourcesDir MyAppRoot + "\Resources"
#define MyLicenseFile MyAppRoot + "\LICENSE"
#define MyDisclaimerFile MyAppRoot + "\INSTALLER-NOTICE.txt"

[Setup]
AppId={{BBD500C8-8FB4-41BB-9E4D-EDE9C7AC9D4A}}
AppName={#MyAppName}
AppVersion={#MyAppVersion}
AppVerName={#MyAppName} {#MyAppVersion}
DefaultDirName={commonpf64}\NDI\NDI GPIO
DefaultGroupName={#MyAppName}
LicenseFile={#MyLicenseFile}
OutputDir=.
OutputBaseFilename={#MyOutputBase}
SetupIconFile={#MyResourcesDir}\ndi-gpio-256x256.ico
UninstallDisplayIcon={app}\ndi-gpio-256x256.ico
Compression=lzma2/max
SolidCompression=yes
ArchitecturesAllowed=x64
ArchitecturesInstallIn64BitMode=x64
PrivilegesRequired=admin
WizardStyle=modern
VersionInfoVersion=1.3.2.0
CloseApplications=yes
RestartIfNeededByRun=true

[Languages]
Name: "english"; MessagesFile: "compiler:Default.isl"
Name: "italian"; MessagesFile: "compiler:Languages\Italian.isl"

[Tasks]
Name: "desktopicon"; Description: "{cm:CreateDesktopIcon}"; GroupDescription: "{cm:AdditionalIcons}"; Flags: unchecked

[Files]
Source: "{#MyDisclaimerFile}"; DestName: "INSTALLER-NOTICE.txt"; Flags: dontcopy
Source: "{#MyBuildDir}\{#MyAppExeName}"; DestDir: "{app}"; Flags: ignoreversion
Source: "{#MyBuildDir}\NDIGpioPanel.dll"; DestDir: "{app}"; Flags: ignoreversion
Source: "{#MyBuildDir}\NDIGpioPanel.runtimeconfig.json"; DestDir: "{app}"; Flags: ignoreversion
Source: "{#MyBuildDir}\NDIGpioPanel.deps.json"; DestDir: "{app}"; Flags: ignoreversion
Source: "{#MyBuildDir}\Processing.NDI.Lib.x64.dll"; DestDir: "{app}"; Flags: ignoreversion
Source: "{#MyResourcesDir}\ndi-gpio-256x256.ico"; DestDir: "{app}"; Flags: ignoreversion
Source: "{#MyDisclaimerFile}"; DestDir: "{app}"; Flags: ignoreversion
Source: "{#MyAppRoot}\THIRD-PARTY-LICENSES.txt"; DestDir: "{app}"; Flags: ignoreversion
Source: "{#MyAppRoot}\Processing.NDI.Lib.Licenses.txt"; DestDir: "{app}"; Flags: ignoreversion
Source: "{#MyLicenseFile}"; DestDir: "{app}\Licenses"; DestName: "LICENSE"; Flags: ignoreversion
Source: "{#MyDisclaimerFile}"; DestDir: "{app}\Licenses"; DestName: "INSTALLER-NOTICE.txt"; Flags: ignoreversion
Source: "{#MyAppRoot}\THIRD-PARTY-LICENSES.txt"; DestDir: "{app}\Licenses"; DestName: "THIRD-PARTY-LICENSES.txt"; Flags: ignoreversion
Source: "{#MyAppRoot}\Processing.NDI.Lib.Licenses.txt"; DestDir: "{app}\Licenses"; DestName: "Processing.NDI.Lib.Licenses.txt"; Flags: ignoreversion
Source: "{#MyDotNetRuntimeInstaller}"; DestDir: "{tmp}"; Flags: deleteafterinstall; Check: not IsDotNetDesktopRuntimeInstalled

[Icons]
Name: "{group}\NDI GPIO Panel"; Filename: "{app}\{#MyAppExeName}"; IconFilename: "{app}\ndi-gpio-256x256.ico"
Name: "{commondesktop}\NDI GPIO Panel"; Filename: "{app}\{#MyAppExeName}"; Tasks: desktopicon; IconFilename: "{app}\ndi-gpio-256x256.ico"

[Run]
Filename: "{tmp}\windowsdesktop-runtime-8.0.0-win-x64.exe"; Parameters: "/install /quiet /norestart"; StatusMsg: "Installing .NET 8 Desktop Runtime..."; Check: not IsDotNetDesktopRuntimeInstalled

[Code]
var
  DisclaimerPage: TWizardPage;
  DisclaimerMemo: TNewMemo;
  DisclaimerAcceptCheck: TNewCheckBox;

function LoadDisclaimerText(): String;
var
  Filename: String;
  AnsiText: AnsiString;
begin
  Filename := ExpandConstant('{tmp}\INSTALLER-NOTICE.txt');
  if not LoadStringFromFile(Filename, AnsiText) then
    Result := ''
  else
    Result := String(AnsiText);
end;

procedure DisclaimerAcceptClick(Sender: TObject);
begin
  WizardForm.NextButton.Enabled := DisclaimerAcceptCheck.Checked;
end;

procedure InitializeWizard;
var
  CheckTop: Integer;
begin
  DisclaimerPage := CreateCustomPage(
    wpWelcome,
    'Installer Notice',
    'Read and accept this notice to continue. The MIT license agreement is on the next page.');

  ExtractTemporaryFile('INSTALLER-NOTICE.txt');

  { Checkbox fixed at the bottom — must not be covered by the notice text }
  CheckTop := DisclaimerPage.SurfaceHeight - ScaleY(26);

  DisclaimerAcceptCheck := TNewCheckBox.Create(DisclaimerPage);
  DisclaimerAcceptCheck.Parent := DisclaimerPage.Surface;
  DisclaimerAcceptCheck.Caption := 'I have read and accept this notice';
  DisclaimerAcceptCheck.Left := 0;
  DisclaimerAcceptCheck.Top := CheckTop;
  DisclaimerAcceptCheck.Width := DisclaimerPage.SurfaceWidth;
  DisclaimerAcceptCheck.Height := ScaleY(17);
  DisclaimerAcceptCheck.Anchors := [akLeft, akRight, akBottom];
  DisclaimerAcceptCheck.Checked := False;
  DisclaimerAcceptCheck.OnClick := @DisclaimerAcceptClick;

  DisclaimerMemo := TNewMemo.Create(DisclaimerPage);
  DisclaimerMemo.Parent := DisclaimerPage.Surface;
  DisclaimerMemo.Left := 0;
  DisclaimerMemo.Top := 0;
  DisclaimerMemo.Width := DisclaimerPage.SurfaceWidth;
  DisclaimerMemo.Height := CheckTop - ScaleY(10);
  DisclaimerMemo.Anchors := [akLeft, akTop, akRight];
  DisclaimerMemo.ReadOnly := True;
  DisclaimerMemo.ScrollBars := ssVertical;
  DisclaimerMemo.Text := LoadDisclaimerText();
end;

procedure CurPageChanged(CurPageID: Integer);
begin
  if CurPageID = DisclaimerPage.ID then
    WizardForm.NextButton.Enabled := DisclaimerAcceptCheck.Checked;
end;

function CompareVersionStrings(const V1, V2: string): Integer;
var
  I1, I2: Integer;
  T1, T2: string;
  N1, N2: Integer;
begin
  Result := 0;
  I1 := 1;
  I2 := 1;
  while (I1 <= Length(V1)) or (I2 <= Length(V2)) do
  begin
    T1 := '';
    while (I1 <= Length(V1)) and (V1[I1] <> '.') do
    begin
      T1 := T1 + V1[I1];
      Inc(I1);
    end;
    if (I1 <= Length(V1)) and (V1[I1] = '.') then
      Inc(I1);

    T2 := '';
    while (I2 <= Length(V2)) and (V2[I2] <> '.') do
    begin
      T2 := T2 + V2[I2];
      Inc(I2);
    end;
    if (I2 <= Length(V2)) and (V2[I2] = '.') then
      Inc(I2);

    N1 := StrToIntDef(T1, 0);
    N2 := StrToIntDef(T2, 0);

    if N1 > N2 then
    begin
      Result := 1;
      Exit;
    end
    else if N1 < N2 then
    begin
      Result := -1;
      Exit;
    end;
  end;
end;

function IsDotNetDesktopRuntimeInstalled: Boolean;
var
  Version: string;
begin
  Result := False;
  if RegQueryStringValue(HKLM, 'SOFTWARE\dotnet\Setup\InstalledVersions\x64\sharedWPF\Microsoft.WindowsDesktop.App', 'Version', Version) then
  begin
    Log(Format('Found Windows Desktop Runtime: %s', [Version]));
    if CompareVersionStrings(Version, '{#MyDotNetMinVersion}') >= 0 then
      Result := True;
  end;
end;
