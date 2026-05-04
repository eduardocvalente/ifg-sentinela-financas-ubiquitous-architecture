param(
    [ValidateSet('Demo', 'Producao', 'Todos')]
    [string]$Alvo = 'Todos',
    [switch]$NaoAbrir
)

$root    = $PSScriptRoot
$dist    = "$root\dist"
$innosc  = 'C:\Program Files (x86)\Inno Setup 6\ISCC.exe'

function Write-Step([string]$msg) {
    Write-Host "  $msg" -ForegroundColor Yellow
}
function Write-OK([string]$msg) {
    Write-Host "  [OK] $msg" -ForegroundColor Green
}
function Write-Title([string]$msg) {
    Write-Host ''
    Write-Host "  === $msg ===" -ForegroundColor Cyan
    Write-Host ''
}

# ─────────────────────────────────────────────────────────
#  Encerra processos que possam travar arquivos em dist/
# ─────────────────────────────────────────────────────────
function Stop-DistProcesses {
    @('sentinela-finance.painel', 'sentinela-finance.worker', 'SentinelaFinance-Instalar') | ForEach-Object {
        Get-Process -Name $_ -ErrorAction SilentlyContinue | Stop-Process -Force -ErrorAction SilentlyContinue
    }
    Start-Sleep -Milliseconds 500
}

# ─────────────────────────────────────────────────────────
#  ETAPA COMPARTILHADA: publicar executaveis
# ─────────────────────────────────────────────────────────
function Publish-Exes {
    Write-Title 'Compilando executaveis self-contained'

    # Gera app.ico em cada projeto antes de compilar (embutido pelo ApplicationIcon no .csproj)
    Write-Step 'Gerando icone da aplicacao (app.ico)...'
    & "$root\criar-icone.ps1"

    $shared = "$dist\_build"
    if (Test-Path $shared) { Remove-Item $shared -Recurse -Force }

    Write-Step 'Worker (sentinela-finance.worker.exe)...'
    dotnet publish "$root\src\sentinela-finance.worker\sentinela-finance.worker.csproj" `
        --configuration Release --runtime win-x64 --self-contained true `
        --output "$shared\worker" `
        -p:PublishSingleFile=true -p:IncludeNativeLibrariesForSelfExtract=true `
        2>&1 | Out-Null
    Get-ChildItem "$shared\worker" -Filter '*.pdb' | Remove-Item -Force
    Write-OK "worker\sentinela-finance.worker.exe ($([math]::Round((Get-Item "$shared\worker\sentinela-finance.worker.exe").Length/1MB,1)) MB)"

    Write-Step 'Painel WPF (sentinela-finance.painel.exe)...'
    dotnet publish "$root\src\sentinela-finance.painel\sentinela-finance.painel.csproj" `
        --configuration Release --runtime win-x64 --self-contained true `
        --output "$shared\painel" `
        -p:PublishSingleFile=true -p:IncludeNativeLibrariesForSelfExtract=true `
        2>&1 | Out-Null
    Get-ChildItem "$shared\painel" -Filter '*.pdb' | Remove-Item -Force
    Write-OK "painel\sentinela-finance.painel.exe ($([math]::Round((Get-Item "$shared\painel\sentinela-finance.painel.exe").Length/1MB,1)) MB)"
}

# ─────────────────────────────────────────────────────────
#  DEMO
# ─────────────────────────────────────────────────────────
function Build-Demo {
    Write-Title 'Gerando pacote DEMO'

    Stop-DistProcesses
    Start-Sleep -Seconds 2

    $demo = "$dist\demo"
    New-Item -ItemType Directory -Force -Path $demo | Out-Null
    # Apagar subpastas individualmente (o executavel ja foi morto acima)
    foreach ($sub in @('worker','painel','infra')) {
        if (Test-Path "$demo\$sub") { Remove-Item "$demo\$sub" -Recurse -Force -ErrorAction SilentlyContinue }
    }

    $shared = "$dist\_build"
    Copy-Item "$shared\worker" "$demo\worker" -Recurse
    Copy-Item "$shared\painel" "$demo\painel" -Recurse
    Copy-Item "$root\docker-compose.yml" "$demo\"
    Copy-Item "$root\infra" "$demo\infra" -Recurse
    Copy-Item "$root\src\sentinela-finance.worker\appsettings.Development.json" "$demo\worker\"

    # Config especifico do demo: porta 5433 (docker-compose publica 5433->5432),
    # banco sentinela_finance_dev e Configurado=true para nao exibir o wizard de setup
    $demoAppSettings = @'
{
  "ConnectionStrings": {
    "Default": "Host=localhost;Port=5433;Database=sentinela_finance_dev;Username=postgres;Password=postgres"
  },
  "Mqtt": {
    "Host": "localhost",
    "Port": 1883
  },
  "Monitoramento": {
    "Cnpjs": [
      "12345678000195",
      "98765432000100",
      "11222333000181"
    ]
  },
  "Configurado": true,
  "Logging": {
    "LogLevel": {
      "Default": "Information",
      "Microsoft.Hosting.Lifetime": "Information"
    }
  }
}
'@
    [System.IO.File]::WriteAllText("$demo\worker\appsettings.json", $demoAppSettings, [System.Text.Encoding]::UTF8)

    $bat = @'
@echo off
chcp 65001 >nul
title Sentinela Finance - Demonstracao

cls
echo.
echo  +----------------------------------------------------------+
echo  ^|                                                          ^|
echo  ^|          SENTINELA FINANCE  -  DEMONSTRACAO             ^|
echo  ^|                                                          ^|
echo  ^|   Sistema Ubiquo de Monitoramento Financeiro            ^|
echo  ^|   .NET 8  /  PostgreSQL  /  MQTT  /  WPF                ^|
echo  ^|                                                          ^|
echo  +----------------------------------------------------------+
echo.

docker --version >nul 2>&1
if %errorlevel% neq 0 (
    echo  [ERRO] Docker Desktop nao encontrado.
    echo         Instale em: https://www.docker.com/products/docker-desktop
    pause
    exit /b 1
)

echo  [1/5] Preparando ambiente Docker...
docker stop sentinela-postgres sentinela-mqtt >nul 2>&1
docker rm   sentinela-postgres sentinela-mqtt >nul 2>&1
docker compose up -d
if %errorlevel% neq 0 (
    echo  [ERRO] Falha ao subir Docker. Verifique se o Docker Desktop esta aberto.
    pause
    exit /b 1
)

echo  [2/5] Aguardando banco de dados...
:aguardar
timeout /t 2 /nobreak >nul
docker exec sentinela-postgres pg_isready -U postgres >nul 2>&1
if %errorlevel% neq 0 goto aguardar
echo        Banco pronto!

echo  [3/5] Criando estrutura do banco...
set ASPNETCORE_ENVIRONMENT=Development
powershell -NoProfile -WindowStyle Hidden -Command "Start-Process '.\worker\sentinela-finance.worker.exe' -ArgumentList '--migrate-only' -Wait -WindowStyle Hidden"

echo  [4/5] Carregando dados de demonstracao...
docker cp infra\sql\seed.sql sentinela-postgres:/tmp/seed.sql >nul 2>&1
docker exec sentinela-postgres psql -U postgres -d sentinela_finance_dev -f /tmp/seed.sql >nul 2>&1
echo        Dados carregados!

echo  [5/5] Iniciando monitoramento em segundo plano...
powershell -NoProfile -WindowStyle Hidden -Command "Start-Process '.\worker\sentinela-finance.worker.exe' -WorkingDirectory '.\worker' -WindowStyle Hidden"
echo        Aguardando worker inicializar e publicar alertas...
timeout /t 20 /nobreak >nul

echo.
echo  +----------------------------------------------------------+
echo  ^|  Abrindo painel de monitoramento...                     ^|
echo  ^|                                                          ^|
echo  ^|  CNPJs monitorados:                                      ^|
echo  ^|    12345678000195  -  Empresa Alpha  (ALERTA)            ^|
echo  ^|    98765432000100  -  Beta Comercio  (CRITICO)           ^|
echo  ^|    11222333000181  -  Gamma Servicos (NORMAL)            ^|
echo  ^|                                                          ^|
echo  ^|  Feche o painel para encerrar a demonstracao.            ^|
echo  +----------------------------------------------------------+
echo.

".\painel\sentinela-finance.painel.exe"

echo  Encerrando demonstracao...
taskkill /f /im sentinela-finance.worker.exe >nul 2>&1
docker compose down >nul 2>&1
echo  Ambiente encerrado. Obrigado!
timeout /t 3 /nobreak >nul
'@

    [System.IO.File]::WriteAllText("$demo\DEMO.bat", $bat, [System.Text.Encoding]::ASCII)

    $zipDemo = "$root\SentinelaFinance-Demo.zip"
    if (Test-Path $zipDemo) { Remove-Item $zipDemo -Force }
    Compress-Archive -Path "$demo\*" -DestinationPath $zipDemo

    Write-OK "dist\demo\ gerado"
    Write-OK "SentinelaFinance-Demo.zip ($([math]::Round((Get-Item $zipDemo).Length/1MB,0)) MB)"
}

# ─────────────────────────────────────────────────────────
#  PRODUCAO — Instalador WPF profissional
# ─────────────────────────────────────────────────────────
function Build-Producao {
    Write-Title 'Gerando instalador profissional (WPF)'

    $prod   = "$dist\producao"
    $shared = "$dist\_build"
    $setup  = "$root\src\sentinela-finance.setup"

    New-Item -ItemType Directory -Force -Path $prod | Out-Null

    # Matar processo antes de sobrescrever o exe (sem tentar deletar a pasta)
    Stop-DistProcesses

    # 1. Montar pasta temporaria com o payload completo
    Write-Step 'Empacotando payload (worker + painel + infra)...'
    $tempPayload = "$dist\_payload"
    if (Test-Path $tempPayload) { Remove-Item $tempPayload -Recurse -Force }
    New-Item -ItemType Directory -Force -Path $tempPayload | Out-Null

    Copy-Item "$shared\worker" "$tempPayload\worker" -Recurse
    Copy-Item "$shared\painel" "$tempPayload\painel" -Recurse
    Copy-Item "$root\docker-compose.yml" "$tempPayload\"
    Copy-Item "$root\infra"              "$tempPayload\infra" -Recurse

    # 2. Compactar payload em ZIP e injetar no projeto do instalador
    $payloadZip = "$setup\payload.zip"
    if (Test-Path $payloadZip) { Remove-Item $payloadZip -Force }
    Compress-Archive -Path "$tempPayload\*" -DestinationPath $payloadZip
    Remove-Item $tempPayload -Recurse -Force

    $payloadMB = [math]::Round((Get-Item $payloadZip).Length / 1MB, 0)
    Write-OK "payload.zip criado ($payloadMB MB)"

    # 3. Compilar o instalador WPF (embute o payload.zip como recurso)
    Write-Step 'Compilando SentinelaFinance-Instalar.exe...'
    dotnet publish "$setup\sentinela-finance.setup.csproj" `
        --configuration Release --runtime win-x64 --self-contained true `
        --output $prod `
        -p:PublishSingleFile=true -p:IncludeNativeLibrariesForSelfExtract=true `
        2>&1 | Out-Null

    # 4. Limpar payload.zip do fonte (nao deve ficar versionado)
    Remove-Item $payloadZip -Force -ErrorAction SilentlyContinue

    $exePath = "$prod\SentinelaFinance-Instalar.exe"
    if (Test-Path $exePath) {
        $sizeMB = [math]::Round((Get-Item $exePath).Length / 1MB, 0)
        Write-OK "SentinelaFinance-Instalar.exe ($sizeMB MB) - pronto para distribuicao!"
    } else {
        Write-Host '  [ERRO] Instalador nao foi gerado. Verifique erros acima.' -ForegroundColor Red
    }
}

# ─────────────────────────────────────────────────────────
#  MAIN
# ─────────────────────────────────────────────────────────
Write-Host ''
Write-Host '+----------------------------------------------------------+' -ForegroundColor Cyan
Write-Host '|         Sentinela Finance - Sistema de Publicacao        |' -ForegroundColor Cyan
Write-Host '+----------------------------------------------------------+' -ForegroundColor Cyan
Write-Host "  Alvo: $Alvo" -ForegroundColor White
Write-Host ''

if (-not (Test-Path $dist)) { New-Item -ItemType Directory -Force -Path $dist | Out-Null }

Stop-DistProcesses
Publish-Exes

if ($Alvo -eq 'Demo'     -or $Alvo -eq 'Todos') { Build-Demo }
if ($Alvo -eq 'Producao' -or $Alvo -eq 'Todos') { Build-Producao }

# Limpar pasta de build intermediaria
Remove-Item "$dist\_build" -Recurse -Force -ErrorAction SilentlyContinue

Write-Host ''
Write-Host '+----------------------------------------------------------+' -ForegroundColor Cyan
Write-Host '|                     CONCLUIDO!                          |' -ForegroundColor Cyan
Write-Host '+----------------------------------------------------------+' -ForegroundColor Cyan
Write-Host ''

if ($Alvo -eq 'Demo' -or $Alvo -eq 'Todos') {
    Write-Host '  DEMO:' -ForegroundColor White
    Write-Host '    SentinelaFinance-Demo.zip  ->  extrair e rodar DEMO.bat' -ForegroundColor DarkGray
}
if ($Alvo -eq 'Producao' -or $Alvo -eq 'Todos') {
    Write-Host '  PRODUCAO:' -ForegroundColor White
    Write-Host '    dist\producao\SentinelaFinance-Instalar.exe  ->  um clique para instalar' -ForegroundColor DarkGray
}
Write-Host ''

if (-not $NaoAbrir) { explorer $dist }
