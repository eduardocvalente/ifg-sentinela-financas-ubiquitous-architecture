param([switch]$StopAll)

$root = $PSScriptRoot
$psql = 'C:\Program Files\PostgreSQL\17\bin\psql.exe'

if ($StopAll) {
    Write-Host 'Parando containers...' -ForegroundColor Yellow
    docker compose -f "$root\docker-compose.yml" down
    Write-Host 'Containers parados.' -ForegroundColor Green
    exit 0
}

Write-Host ''
Write-Host '=== Sentinela Finance - Dev Setup ===' -ForegroundColor Cyan
Write-Host ''

Write-Host '[1/3] Subindo PostgreSQL (porta 5433) e Mosquitto MQTT (porta 1883)...' -ForegroundColor Yellow
docker compose -f "$root\docker-compose.yml" up -d
if ($LASTEXITCODE -ne 0) {
    Write-Host 'ERRO ao subir containers.' -ForegroundColor Red
    exit 1
}

Write-Host '[2/3] Aguardando PostgreSQL...' -ForegroundColor Yellow
$tentativas = 0
do {
    Start-Sleep -Seconds 2
    $tentativas++
    docker exec sentinela-postgres pg_isready -U postgres 2>$null | Out-Null
} while ($LASTEXITCODE -ne 0 -and $tentativas -lt 20)
Write-Host '      PostgreSQL pronto!' -ForegroundColor Green

Write-Host '[3/3] Aplicando migrations...' -ForegroundColor Yellow
$env:ASPNETCORE_ENVIRONMENT = 'Development'
dotnet ef database update `
    --project "$root\src\sentinela-finance.infra\sentinela-finance.infra.csproj" `
    --startup-project "$root\src\sentinela-finance.worker\sentinela-finance.worker.csproj" `
    2>&1 | Out-Null
Write-Host '      Migrations OK!' -ForegroundColor Green

$seed = Read-Host 'Inserir dados de exemplo? (s/N)'
if ($seed -eq 's' -or $seed -eq 'S') {
    $env:PGPASSWORD = 'postgres'
    $sql = Get-Content "$root\infra\sql\seed.sql" -Raw
    & $psql -U postgres -h localhost -p 5433 -d sentinela_finance_dev -c $sql 2>&1 | Out-Null
    Write-Host '      Dados de exemplo inseridos!' -ForegroundColor Green
}

Write-Host ''
Write-Host '======================================' -ForegroundColor Cyan
Write-Host ' AMBIENTE PRONTO!' -ForegroundColor Green
Write-Host '======================================' -ForegroundColor Cyan
Write-Host ''
Write-Host ' Infraestrutura:' -ForegroundColor White
Write-Host '   PostgreSQL : localhost:5433  (postgres/postgres)' -ForegroundColor DarkGray
Write-Host '   MQTT Broker: localhost:1883' -ForegroundColor DarkGray
Write-Host ''
Write-Host ' Para iniciar o Worker:' -ForegroundColor White
Write-Host '   $env:ASPNETCORE_ENVIRONMENT="Development"' -ForegroundColor Green
Write-Host '   dotnet run --project src\sentinela-finance.worker' -ForegroundColor Green
Write-Host ''
Write-Host ' Para iniciar o Painel WPF:' -ForegroundColor White
Write-Host '   dotnet run --project src\sentinela-finance.painel' -ForegroundColor Green
Write-Host ''
Write-Host ' Para rodar os testes:' -ForegroundColor White
Write-Host '   dotnet test sentinela-finance.slnx' -ForegroundColor Green
Write-Host ''
Write-Host ' Para parar tudo:' -ForegroundColor White
Write-Host '   .\start-dev.ps1 -StopAll' -ForegroundColor Green
Write-Host ''
