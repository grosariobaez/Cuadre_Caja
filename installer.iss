; Inno Setup script para PUNTOAPARTE — CUADRE DE CAJA
; Compilar con: iscc "installer.iss"

#define MyAppName "PuntoAparte Cuadre de Caja"
#define MyAppPublisher "PuntoAparte"
#define MyAppURL "https://puntoaparte.local"
#define MyAppExeName "Cuadre.Wpf.exe"
#define MyAppVersion "1.0.0"

[Setup]
AppId={{A1B2C3D4-E5F6-7890-ABCD-EF1234567890}
AppName={#MyAppName}
AppPublisher={#MyAppPublisher}
AppPublisherURL={#MyAppURL}
AppSupportURL={#MyAppURL}
AppUpdatesURL={#MyAppURL}
AppVersion={#MyAppVersion}
LicenseFile=LICENSE.txt
InfoBeforeFile=InfoBefore.txt
DefaultDirName={autopf}\PuntoAparte\Cuadre de Caja
DefaultGroupName=PuntoAparte
AllowNoIcons=yes
OutputDir=installer_output
OutputBaseFilename=CuadreSetup
Compression=lzma
SolidCompression=yes
WizardStyle=modern
PrivilegesRequired=admin

[Languages]
Name: "spanish"; MessagesFile: "compiler:Languages\Spanish.isl"
Name: "english"; MessagesFile: "compiler:Default.isl"

[Code]
var
  ConnectionPage: TInputQueryWizardPage;

procedure InitializeWizard;
begin
  ConnectionPage := CreateInputQueryPage(wpSelectDir,
    'Conexión a EasyPOS (SQL Server)',
    'Ingrese los datos de conexión al servidor SQL Server de EasyPOS.',
    'Estos datos se guardarán en appsettings.json y se usarán para conectarse a la base de datos.');
  ConnectionPage.Add('Servidor SQL Server:', False);
  ConnectionPage.Add('Base de datos:', False);
  ConnectionPage.Add('Usuario:', False);
  ConnectionPage.Add('Contraseña:', True);

  ConnectionPage.Values[0] := 'localhost';
  ConnectionPage.Values[1] := 'EasyPOS';
  ConnectionPage.Values[2] := 'sa';
  ConnectionPage.Values[3] := '';
end;

function NextButtonClick(CurPageID: Integer): Boolean;
begin
  Result := True;
  if CurPageID = ConnectionPage.ID then
  begin
    if (ConnectionPage.Values[0] = '') or (ConnectionPage.Values[1] = '') or (ConnectionPage.Values[2] = '') then
    begin
      MsgBox('Debe completar servidor, base de datos y usuario.', mbError, MB_OK);
      Result := False;
    end;
  end;
end;

function JsonEscape(const S: String): String;
var
  I: Integer;
  C: Char;
begin
  Result := '';
  for I := 1 to Length(S) do
  begin
    C := S[I];
    if C = '\' then
      Result := Result + '\\'
    else if C = '"' then
      Result := Result + '\"'
    else if Ord(C) = 9 then
      Result := Result + '\t'
    else if Ord(C) = 10 then
      Result := Result + '\n'
    else if Ord(C) = 13 then
      Result := Result + '\r'
    else
      Result := Result + C;
  end;
end;

procedure CurStepChanged(CurStep: TSetupStep);
var
  ConnString: String;
  ConfigFile: String;
  Json: String;
begin
  if CurStep = ssPostInstall then
  begin
    ConnString := 'Server=' + ConnectionPage.Values[0] +
      ';Database=' + ConnectionPage.Values[1] +
      ';User Id=' + ConnectionPage.Values[2] +
      ';Password=' + ConnectionPage.Values[3] +
      ';TrustServerCertificate=True;';

    Json := '{' + #13#10 +
      '  "EasyPos": {' + #13#10 +
      '    "ConnectionString": "' + JsonEscape(ConnString) + '"' + #13#10 +
      '  },' + #13#10 +
      '  "Cuadre": {' + #13#10 +
      '    "ConnectionString": "' + JsonEscape(ConnString) + '"' + #13#10 +
      '  }' + #13#10 +
      '}';

    ConfigFile := ExpandConstant('{app}') + '\appsettings.json';
    SaveStringToFile(ConfigFile, Json, False);
  end;
end;

[Files]
Source: "publish\*"; DestDir: "{app}"; Excludes: "appsettings.json"; Flags: ignoreversion recursesubdirs createallsubdirs

[Icons]
Name: "{group}\{#MyAppName}"; Filename: "{app}\{#MyAppExeName}"; WorkingDir: "{app}"
Name: "{group}\Desinstalar {#MyAppName}"; Filename: "{uninstallexe}"

[Run]
Filename: "{app}\{#MyAppExeName}"; Description: "{cm:LaunchProgram,{#StringChange(MyAppName, '&', '&&')}}"; Flags: nowait postinstall skipifsilent

[UninstallDelete]
Type: filesandordirs; Name: "{app}\appsettings.json"
