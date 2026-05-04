; ============================================================
;  Sentinela Finance - Inno Setup Script
;  Instalador profissional para ambiente de producao
; ============================================================

#define AppName      "Sentinela Finance"
#define AppVersion   "1.0.0"
#define AppPublisher "Eduardo Costa Valente"
#define ServiceName  "SentinelaFinance.Worker"
#define WorkerExe    "sentinela-finance.worker.exe"
#define PainelExe    "sentinela-finance.painel.exe"

[Setup]
AppId={{A3F7C2D1-8B4E-4F6A-9C3D-1E5B7A2F8D0C}
AppName={#AppName}
AppVersion={#AppVersion}
AppPublisher={#AppPublisher}
AppPublisherURL=https://github.com/eduardo-valente/sentinela-finance
AppSupportURL=https://github.com/eduardo-valente/sentinela-finance
AppUpdatesURL=https://github.com/eduardo-valente/sentinela-finance
DefaultDirName={autopf}\SentinelaFinance
DefaultGroupName={#AppName}
AllowNoIcons=yes
OutputDir=.
OutputBaseFilename=SentinelaFinance-Setup-v{#AppVersion}
Compression=lzma2/ultra64
SolidCompression=yes
WizardStyle=modern
WizardSizePercent=120
PrivilegesRequired=admin
ArchitecturesInstallIn64BitMode=x64compatible
DisableDirPage=no
DisableProgramGroupPage=yes
UninstallDisplayIcon={app}\painel\{#PainelExe}
UninstallDisplayName={#AppName}
MinVersion=10.0.19041

[Languages]
Name: "ptbr"; MessagesFile: "compiler:Languages\BrazilianPortuguese.isl"

[Tasks]
Name: "desktopicon"; Description: "Criar atalho na Area de Trabalho"; GroupDescription: "Atalhos:"; Flags: checked
Name: "startmenu";  Description: "Criar grupo no Menu Iniciar";      GroupDescription: "Atalhos:"; Flags: checked
Name: "autostart";  Description: "Iniciar monitoramento com o Windows (recomendado)"; GroupDescription: "Servico:"; Flags: checked

[Files]
Source: "files\worker\*";        DestDir: "{app}\worker"; Flags: ignoreversion recursesubdirs
Source: "files\painel\*";        DestDir: "{app}\painel"; Flags: ignoreversion recursesubdirs
Source: "files\docker-compose.yml"; DestDir: "{app}";     Flags: ignoreversion
Source: "files\infra\*";         DestDir: "{app}\infra";  Flags: ignoreversion recursesubdirs

[Icons]
Name: "{commondesktop}\{#AppName}";           Filename: "{app}\painel\{#PainelExe}"; Tasks: desktopicon
Name: "{group}\{#AppName} - Painel";          Filename: "{app}\painel\{#PainelExe}"; Tasks: startmenu
Name: "{group}\Desinstalar {#AppName}";       Filename: "{uninstallexe}";             Tasks: startmenu

[Run]
; Parar container antigo se existir
Filename: "docker.exe"; Parameters: "stop sentinela-postgres sentinela-mqtt"; Flags: runhidden waituntilterminated skipifdoesntexist; StatusMsg: "Parando servicos anteriores..."

; Subir infraestrutura Docker
Filename: "docker.exe"; Parameters: "compose -f ""{app}\docker-compose.yml"" up -d"; WorkingDir: "{app}"; Flags: runhidden waituntilterminated; StatusMsg: "Iniciando banco de dados e MQTT..."

; Aguardar PostgreSQL (tentativas via loop nao sao possiveis no Inno; usamos delay fixo)
Filename: "{sys}\timeout.exe"; Parameters: "/t 8 /nobreak"; Flags: runhidden waituntilterminated; StatusMsg: "Aguardando banco de dados ficar pronto..."

; Aplicar migrations
Filename: "{app}\worker\{#WorkerExe}"; Parameters: "--migrate-only"; Flags: runhidden waituntilterminated; StatusMsg: "Criando estrutura do banco de dados..."

; Instalar Worker como Windows Service
Filename: "{sys}\sc.exe"; Parameters: "create ""{#ServiceName}"" binPath= ""{app}\worker\{#WorkerExe}"" start= auto DisplayName= ""Sentinela Finance - Monitor Financeiro"""; Flags: runhidden waituntilterminated; StatusMsg: "Registrando servico do Windows..."

; Configurar descricao do servico
Filename: "{sys}\sc.exe"; Parameters: "description ""{#ServiceName}"" ""Monitor financeiro em tempo real - processa alertas via MQTT e PostgreSQL"""; Flags: runhidden waituntilterminated

; Iniciar servico se a task autostart estiver marcada
Filename: "{sys}\sc.exe"; Parameters: "start ""{#ServiceName}"""; Flags: runhidden waituntilterminated; Tasks: autostart; StatusMsg: "Iniciando servico de monitoramento..."

; Abrir painel ao final (opcional, nao obrigatorio)
Filename: "{app}\painel\{#PainelExe}"; Description: "Abrir o Painel de Monitoramento agora"; Flags: nowait postinstall skipifsilent

[UninstallRun]
Filename: "{sys}\sc.exe"; Parameters: "stop ""{#ServiceName}""";   Flags: runhidden waituntilterminated; RunOnceId: "StopSvc"
Filename: "{sys}\sc.exe"; Parameters: "delete ""{#ServiceName}"""; Flags: runhidden waituntilterminated; RunOnceId: "DelSvc"
Filename: "docker.exe";   Parameters: "compose -f ""{app}\docker-compose.yml"" down"; WorkingDir: "{app}"; Flags: runhidden waituntilterminated; RunOnceId: "DockerDown"

[Code]
// -------------------------------------------------------
//  Variaveis das paginas de configuracao
// -------------------------------------------------------
var
  PageDB:   TInputQueryWizardPage;
  PageMQTT: TInputQueryWizardPage;
  PageCNPJ: TInputQueryWizardPage;

// -------------------------------------------------------
//  Cria as paginas de configuracao customizadas
// -------------------------------------------------------
procedure InitializeWizard;
begin
  // Pagina de configuracao do banco de dados
  PageDB := CreateInputQueryPage(wpSelectDir,
    'Configuracao do Banco de Dados',
    'Informe os dados de conexao com o PostgreSQL',
    'O sistema utiliza PostgreSQL via Docker. Se voce ja possui uma instancia local, informe os dados abaixo:');
  PageDB.Add('Host:', False);
  PageDB.Add('Porta:', False);
  PageDB.Add('Nome do banco:', False);
  PageDB.Add('Usuario:', False);
  PageDB.Add('Senha:', True);
  PageDB.Values[0] := 'localhost';
  PageDB.Values[1] := '5433';
  PageDB.Values[2] := 'sentinela_finance';
  PageDB.Values[3] := 'postgres';
  PageDB.Values[4] := 'postgres';

  // Pagina de configuracao do MQTT
  PageMQTT := CreateInputQueryPage(PageDB.ID,
    'Configuracao do Broker MQTT',
    'Informe os dados do broker Mosquitto',
    'O broker MQTT e iniciado automaticamente via Docker. Altere apenas se possuir um broker externo:');
  PageMQTT.Add('Host:', False);
  PageMQTT.Add('Porta:', False);
  PageMQTT.Values[0] := 'localhost';
  PageMQTT.Values[1] := '1883';

  // Pagina de CNPJs
  PageCNPJ := CreateInputQueryPage(PageMQTT.ID,
    'CNPJs para Monitoramento',
    'Informe os CNPJs das empresas a serem monitoradas',
    'Informe os CNPJs (apenas numeros, 14 digitos) separados por virgula.' + #13#10 +
    'Exemplo: 12345678000195,98765432000100');
  PageCNPJ.Add('CNPJs:', False);
  PageCNPJ.Values[0] := '';
end;

// -------------------------------------------------------
//  Validacao das paginas antes de avancar
// -------------------------------------------------------
function NextButtonClick(CurPageID: Integer): Boolean;
var
  Porta: Integer;
begin
  Result := True;

  if CurPageID = PageDB.ID then
  begin
    if Trim(PageDB.Values[0]) = '' then begin
      MsgBox('Por favor, informe o host do banco de dados.', mbError, MB_OK);
      Result := False; Exit;
    end;
    if not TryStrToInt(PageDB.Values[1], Porta) or (Porta <= 0) or (Porta > 65535) then begin
      MsgBox('Porta do banco de dados invalida. Use um numero entre 1 e 65535.', mbError, MB_OK);
      Result := False; Exit;
    end;
    if Trim(PageDB.Values[2]) = '' then begin
      MsgBox('Por favor, informe o nome do banco de dados.', mbError, MB_OK);
      Result := False; Exit;
    end;
  end;

  if CurPageID = PageMQTT.ID then
  begin
    if Trim(PageMQTT.Values[0]) = '' then begin
      MsgBox('Por favor, informe o host do broker MQTT.', mbError, MB_OK);
      Result := False; Exit;
    end;
    if not TryStrToInt(PageMQTT.Values[1], Porta) or (Porta <= 0) or (Porta > 65535) then begin
      MsgBox('Porta do MQTT invalida. Use um numero entre 1 e 65535.', mbError, MB_OK);
      Result := False; Exit;
    end;
  end;

  if CurPageID = PageCNPJ.ID then
  begin
    if Trim(PageCNPJ.Values[0]) = '' then begin
      if MsgBox('Nenhum CNPJ informado. O sistema ira monitorar sem CNPJs configurados.' + #13#10 +
                'Voce podera adiciona-los depois editando o arquivo appsettings.json.' + #13#10 + #13#10 +
                'Deseja continuar assim mesmo?', mbConfirmation, MB_YESNO) = IDNO then begin
        Result := False; Exit;
      end;
    end;
  end;
end;

// -------------------------------------------------------
//  Verificar se o Docker esta instalado
// -------------------------------------------------------
function InitializeSetup(): Boolean;
var
  ResultCode: Integer;
begin
  Result := True;
  if not Exec('docker.exe', '--version', '', SW_HIDE, ewWaitUntilTerminated, ResultCode) then
  begin
    if MsgBox('Docker Desktop nao foi encontrado no sistema.' + #13#10 + #13#10 +
              'O Sentinela Finance utiliza Docker para o banco de dados e o broker MQTT.' + #13#10 +
              'Baixe e instale o Docker Desktop em:' + #13#10 +
              'https://www.docker.com/products/docker-desktop' + #13#10 + #13#10 +
              'Deseja continuar a instalacao mesmo assim?',
              mbConfirmation, MB_YESNO) = IDNO then
      Result := False;
  end;
end;

// -------------------------------------------------------
//  Construir array JSON de CNPJs a partir da string
// -------------------------------------------------------
function BuildCnpjArray(Raw: string): string;
var
  Parts: TStringList;
  I: Integer;
  Cnpj: string;
  Items: string;
begin
  Parts := TStringList.Create;
  try
    Parts.Delimiter := ',';
    Parts.StrictDelimiter := True;
    Parts.DelimitedText := Raw;
    Items := '';
    for I := 0 to Parts.Count - 1 do
    begin
      Cnpj := Trim(Parts[I]);
      if Length(Cnpj) = 14 then
      begin
        if Items <> '' then Items := Items + ',' + #13#10 + '      ';
        Items := Items + '"' + Cnpj + '"';
      end;
    end;
  finally
    Parts.Free;
  end;
  if Items = '' then
    Result := '[]'
  else
    Result := '[' + #13#10 + '      ' + Items + #13#10 + '    ]';
end;

// -------------------------------------------------------
//  Gravar appsettings.json com os dados do usuario
// -------------------------------------------------------
procedure WriteAppSettings;
var
  ConnStr, Json, CnpjArray: string;
begin
  ConnStr := 'Host='      + PageDB.Values[0] +
             ';Port='     + PageDB.Values[1] +
             ';Database=' + PageDB.Values[2] +
             ';Username=' + PageDB.Values[3] +
             ';Password=' + PageDB.Values[4];

  CnpjArray := BuildCnpjArray(PageCNPJ.Values[0]);

  Json :=
    '{' + #13#10 +
    '  "ConnectionStrings": {' + #13#10 +
    '    "Default": "' + ConnStr + '"' + #13#10 +
    '  },' + #13#10 +
    '  "Mqtt": {' + #13#10 +
    '    "Host": "' + PageMQTT.Values[0] + '",' + #13#10 +
    '    "Port": '  + PageMQTT.Values[1] + #13#10 +
    '  },' + #13#10 +
    '  "Monitoramento": {' + #13#10 +
    '    "Cnpjs": ' + CnpjArray + #13#10 +
    '  },' + #13#10 +
    '  "Logging": {' + #13#10 +
    '    "LogLevel": {' + #13#10 +
    '      "Default": "Information",' + #13#10 +
    '      "Microsoft.EntityFrameworkCore": "Warning"' + #13#10 +
    '    }' + #13#10 +
    '  }' + #13#10 +
    '}';

  SaveStringToFile(ExpandConstant('{app}\worker\appsettings.json'), Json, False);

  // Definir ASPNETCORE_ENVIRONMENT como Production para o servico
  RegWriteStringValue(HKEY_LOCAL_MACHINE,
    'SYSTEM\CurrentControlSet\Services\' + '{#ServiceName}' + '\Parameters',
    'Environment', 'ASPNETCORE_ENVIRONMENT=Production');
end;

// -------------------------------------------------------
//  Executar apos instalacao dos arquivos
// -------------------------------------------------------
procedure CurStepChanged(CurStep: TSetupStep);
begin
  if CurStep = ssPostInstall then
    WriteAppSettings;
end;
