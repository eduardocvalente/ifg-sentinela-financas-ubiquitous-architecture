using System.Diagnostics;
using System.IO;
using System.IO.Compression;
using System.Reflection;
using Microsoft.Win32;

namespace sentinela_finance.setup;

public sealed class InstalacaoService
{
    public static readonly string DirInstalacao =
        Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles),
                     "SentinelaFinance");

    private const string ServiceName    = "SentinelaFinance.Worker";
    private const string AppVersion     = "1.0.0";
    private const string UninstallRegKey =
        @"SOFTWARE\Microsoft\Windows\CurrentVersion\Uninstall\SentinelaFinance";

    // ── INSTALAÇÃO ──────────────────────────────────────────────────

    public async Task InstalarAsync(IProgress<(double Percent, string Mensagem)> prog)
    {
        void R(double p, string m) => prog.Report((p, m));

        R(0.02, "Verificando requisitos...");
        VerificarDocker();

        R(0.05, "Encerrando versão anterior (se houver)...");
        await PararServicoEProcessosAsync();

        R(0.08, "Extraindo arquivos...");
        await ExtrairPayloadAsync();

        R(0.20, "Configurando sistema...");
        GravarConfiguracaoPadrao();
        CopiarInstaladorParaDirInstalacao();

        R(0.25, "Removendo containers anteriores (se houver)...");
        await RunAsync("docker", "rm -f sentinela-postgres sentinela-mqtt", throwOnError: false);

        R(0.28, "Iniciando banco de dados e MQTT...");
        await RunAsync("docker", $"compose -f \"{Path.Combine(DirInstalacao, "docker-compose.yml")}\" up -d");

        R(0.44, "Aguardando banco de dados ficar pronto...");
        await AguardarPostgreSQLAsync();

        R(0.58, "Criando estrutura do banco de dados...");
        var workerExe = Path.Combine(DirInstalacao, "worker", "sentinela-finance.worker.exe");
        var workerDir = Path.GetDirectoryName(workerExe)!;
        var connStr   = "Host=localhost;Port=5433;Database=sentinela_finance;Username=postgres;Password=postgres";
        await RunAsync(workerExe, "--migrate-only",
            extras: psi =>
            {
                psi.WorkingDirectory = workerDir;
                // Env vars têm precedência sobre appsettings.json no .NET —
                // garante que a migration encontra o banco mesmo em qualquer ambiente
                psi.EnvironmentVariables["ASPNETCORE_ENVIRONMENT"]    = "Production";
                psi.EnvironmentVariables["ConnectionStrings__Default"] = connStr;
            });

        R(0.72, "Registrando serviço Windows...");
        await RegistrarServicoAsync(workerExe);

        R(0.84, "Iniciando serviço de monitoramento...");
        await RunAsync("sc.exe", $"start \"{ServiceName}\"", throwOnError: false);

        R(0.92, "Criando atalhos...");
        await CriarAtalhosAsync();

        R(0.96, "Registrando em Programas e Recursos...");
        RegistrarProgramasERecursos();

        R(1.00, "Instalação concluída!");
    }

    // ── DESINSTALAÇÃO ────────────────────────────────────────────────

    public async Task DesinstalarAsync(IProgress<(double Percent, string Mensagem)> prog)
    {
        void R(double p, string m) => prog.Report((p, m));

        R(0.10, "Parando serviço Windows...");
        await RunAsync("sc.exe", $"stop \"{ServiceName}\"", throwOnError: false);
        await Task.Delay(2000);

        R(0.25, "Removendo serviço Windows...");
        await RunAsync("sc.exe", $"delete \"{ServiceName}\"", throwOnError: false);

        R(0.42, "Parando containers Docker...");
        var compose = Path.Combine(DirInstalacao, "docker-compose.yml");
        if (File.Exists(compose))
            await RunAsync("docker", $"compose -f \"{compose}\" down", throwOnError: false);

        R(0.58, "Removendo atalhos...");
        RemoverAtalhos();

        R(0.70, "Removendo entrada do registro...");
        Registry.LocalMachine.DeleteSubKey(UninstallRegKey, throwOnMissingSubKey: false);

        R(0.85, "Removendo arquivos...");
        await RemoverArquivosAsync();

        R(1.00, "Desinstalação concluída!");
    }

    // ── IMPLEMENTAÇÃO PRIVADA ────────────────────────────────────────

    private static async Task PararServicoEProcessosAsync()
    {
        // Para o serviço Windows para liberar o lock no .exe
        await RunAsync("sc.exe", $"stop \"{ServiceName}\"", throwOnError: false);
        await Task.Delay(2000);

        // Mata qualquer processo restante pelo nome
        await RunAsync("taskkill", "/f /im sentinela-finance.worker.exe", throwOnError: false);
        await RunAsync("taskkill", "/f /im sentinela-finance.painel.exe",  throwOnError: false);
        await Task.Delay(1000);
    }

    private static void VerificarDocker()
    {
        try
        {
            using var p = Process.Start(new ProcessStartInfo("docker", "--version")
            {
                UseShellExecute = false, CreateNoWindow = true,
                RedirectStandardOutput = true
            })!;
            p.WaitForExit(5000);
            if (p.ExitCode != 0) throw new Exception();
        }
        catch
        {
            throw new InvalidOperationException(
                "Docker Desktop não foi encontrado.\n\n" +
                "Instale o Docker Desktop antes de continuar:\n" +
                "https://www.docker.com/products/docker-desktop");
        }
    }

    private static async Task ExtrairPayloadAsync()
    {
        var assembly = Assembly.GetExecutingAssembly();
        var stream   = assembly.GetManifestResourceStream("payload.zip")
                       ?? throw new InvalidOperationException(
                           "Payload não encontrado no instalador.\n" +
                           "Baixe o instalador oficial em https://github.com/eduardo-valente/sentinela-finance");

        if (Directory.Exists(DirInstalacao))
            Directory.Delete(DirInstalacao, recursive: true);

        Directory.CreateDirectory(DirInstalacao);

        await Task.Run(() =>
        {
            using var zip = new ZipArchive(stream, ZipArchiveMode.Read);
            foreach (var entry in zip.Entries)
            {
                if (string.IsNullOrEmpty(entry.Name)) continue;
                var dest = Path.Combine(DirInstalacao, entry.FullName);
                Directory.CreateDirectory(Path.GetDirectoryName(dest)!);
                entry.ExtractToFile(dest, overwrite: true);
            }
        });
    }

    private static void GravarConfiguracaoPadrao()
    {
        var configPath = Path.Combine(DirInstalacao, "worker", "appsettings.json");
        File.WriteAllText(configPath, """
            {
              "ConnectionStrings": {
                "Default": "Host=localhost;Port=5433;Database=sentinela_finance;Username=postgres;Password=postgres"
              },
              "Mqtt": {
                "Host": "localhost",
                "Port": 1883
              },
              "Monitoramento": {
                "Cnpjs": []
              },
              "Logging": {
                "LogLevel": {
                  "Default": "Information",
                  "Microsoft.EntityFrameworkCore": "Warning"
                }
              }
            }
            """);
    }

    private static void CopiarInstaladorParaDirInstalacao()
    {
        var self = Process.GetCurrentProcess().MainModule?.FileName;
        if (self == null) return;
        var dest = Path.Combine(DirInstalacao, "SentinelaFinance-Instalar.exe");
        try { File.Copy(self, dest, overwrite: true); } catch { }
    }

    private static async Task AguardarPostgreSQLAsync()
    {
        for (int i = 0; i < 30; i++)
        {
            var code = await RunAsync("docker", "exec sentinela-postgres pg_isready -U postgres",
                                      throwOnError: false);
            if (code == 0) return;
            await Task.Delay(2000);
        }
        throw new TimeoutException("Banco de dados não ficou pronto em 60 segundos.\nVerifique se o Docker está em execução.");
    }

    private static async Task RegistrarServicoAsync(string workerExe)
    {
        await RunAsync("sc.exe", $"stop \"{ServiceName}\"",   throwOnError: false);
        await RunAsync("sc.exe", $"delete \"{ServiceName}\"", throwOnError: false);
        await Task.Delay(1000);

        await RunAsync("sc.exe",
            $"create \"{ServiceName}\" " +
            $"binPath= \"{workerExe}\" " +
            $"start= auto " +
            $"DisplayName= \"Sentinela Finance - Monitor Financeiro\"");

        await RunAsync("sc.exe",
            $"description \"{ServiceName}\" " +
            "\"Monitor financeiro em tempo real - processa alertas via MQTT e PostgreSQL\"");

        // Variáveis de ambiente para o serviço Windows (lidas no registro)
        // O Windows Service Manager as injeta no processo antes de iniciá-lo
        using var key = Registry.LocalMachine.CreateSubKey(
            $@"SYSTEM\CurrentControlSet\Services\{ServiceName}\Parameters")!;
        key.SetValue("Environment",
            new[] { "ASPNETCORE_ENVIRONMENT=Production" },
            RegistryValueKind.MultiString);
    }

    private static async Task CriarAtalhosAsync()
    {
        var painelExe  = Path.Combine(DirInstalacao, "painel", "sentinela-finance.painel.exe");
        var uninstExe  = Path.Combine(DirInstalacao, "SentinelaFinance-Instalar.exe");
        var painelDir  = Path.GetDirectoryName(painelExe)!;
        var uninstDir  = Path.GetDirectoryName(uninstExe)!;

        // Área de Trabalho do usuário atual E pública (ambas ficam visíveis no desktop)
        var desktopUser   = Environment.GetFolderPath(Environment.SpecialFolder.DesktopDirectory);
        var desktopPublic = Environment.GetFolderPath(Environment.SpecialFolder.CommonDesktopDirectory);

        // Menu Iniciar
        var startMenu = Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.CommonStartMenu),
            "Programs", "Sentinela Finance");
        Directory.CreateDirectory(startMenu);

        // Script PowerShell em arquivo temp — evita problemas de aspas com caminhos com espaço
        // (strings C# usam $"..." só nas linhas com variáveis; as linhas PS são literais)
        var lnkDesktopUser   = Path.Combine(desktopUser,   "Sentinela Finance.lnk");
        var lnkDesktopPublic = Path.Combine(desktopPublic, "Sentinela Finance.lnk");
        var lnkStartMenu     = Path.Combine(startMenu,     "Sentinela Finance.lnk");
        var lnkUninstall     = Path.Combine(startMenu,     "Desinstalar Sentinela Finance.lnk");

        var script = string.Join(Environment.NewLine,
            "$sh = New-Object -ComObject WScript.Shell",
            "function New-Lnk($p, $t, $w, $a, $ic) {",
            "    $lnk = $sh.CreateShortcut($p)",
            "    $lnk.TargetPath = $t",
            "    $lnk.WorkingDirectory = $w",
            "    $lnk.Description = 'Sentinela Finance - Monitor Financeiro'",
            "    if ($a)  { $lnk.Arguments     = $a }",
            "    if ($ic) { $lnk.IconLocation  = $ic }",
            "    $lnk.Save()",
            "}",
            $"New-Lnk '{lnkDesktopUser}'   '{painelExe}' '{painelDir}' $null '{painelExe},0'",
            $"New-Lnk '{lnkDesktopPublic}' '{painelExe}' '{painelDir}' $null '{painelExe},0'",
            $"New-Lnk '{lnkStartMenu}'     '{painelExe}' '{painelDir}' $null '{painelExe},0'",
            $"New-Lnk '{lnkUninstall}'     '{uninstExe}' '{uninstDir}' '/uninstall' '{uninstExe},0'"
        );

        var tmpScript = Path.Combine(Path.GetTempPath(), "sf_atalhos.ps1");
        await File.WriteAllTextAsync(tmpScript, script);
        await RunAsync("powershell.exe",
            $"-NoProfile -ExecutionPolicy Bypass -File \"{tmpScript}\"");
        File.Delete(tmpScript);
    }

    private static void RegistrarProgramasERecursos()
    {
        var painelExe    = Path.Combine(DirInstalacao, "painel", "sentinela-finance.painel.exe");
        var uninstallStr = $"\"{Path.Combine(DirInstalacao, "SentinelaFinance-Instalar.exe")}\" /uninstall";

        using var key = Registry.LocalMachine.CreateSubKey(UninstallRegKey)!;
        key.SetValue("DisplayName",     "Sentinela Finance");
        key.SetValue("DisplayVersion",  AppVersion);
        key.SetValue("Publisher",       "Eduardo Costa Valente");
        key.SetValue("InstallLocation", DirInstalacao);
        key.SetValue("UninstallString", uninstallStr);
        key.SetValue("DisplayIcon",     painelExe);
        key.SetValue("NoModify",        1, RegistryValueKind.DWord);
        key.SetValue("NoRepair",        1, RegistryValueKind.DWord);
        key.SetValue("EstimatedSize",   300000, RegistryValueKind.DWord); // ~300MB
    }

    private static void RemoverAtalhos()
    {
        var desktop = Environment.GetFolderPath(Environment.SpecialFolder.CommonDesktopDirectory);
        TryDelete(Path.Combine(desktop, "Sentinela Finance.lnk"));

        var startMenu = Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.CommonStartMenu),
            "Programs", "Sentinela Finance");
        if (Directory.Exists(startMenu))
            TryDelete(startMenu, isDir: true);
    }

    private static async Task RemoverArquivosAsync()
    {
        await Task.Run(() =>
        {
            if (!Directory.Exists(DirInstalacao)) return;
            foreach (var f in Directory.GetFiles(DirInstalacao, "*", SearchOption.AllDirectories))
                TryDelete(f);
            TryDelete(DirInstalacao, isDir: true);
        });
    }

    private static void TryDelete(string path, bool isDir = false)
    {
        try
        {
            if (isDir) Directory.Delete(path, recursive: true);
            else       File.Delete(path);
        }
        catch { }
    }

    private static async Task<int> RunAsync(
        string exe, string args,
        bool throwOnError = true,
        Action<ProcessStartInfo>? extras = null)
    {
        var psi = new ProcessStartInfo(exe, args)
        {
            UseShellExecute        = false,
            CreateNoWindow         = true,
            RedirectStandardOutput = true,
            RedirectStandardError  = true
        };
        extras?.Invoke(psi);

        using var proc = Process.Start(psi)
                         ?? throw new Exception($"Não foi possível iniciar: {exe}");
        await proc.WaitForExitAsync();

        if (throwOnError && proc.ExitCode != 0)
        {
            var err = await proc.StandardError.ReadToEndAsync();
            throw new Exception($"Falha ao executar: {exe} {args}\n{err}".Trim());
        }

        return proc.ExitCode;
    }
}
