using System.IO;
using System.Text.Json;

namespace sentinela_finance.painel.Services;

public sealed class ConfigService
{
    private static readonly JsonSerializerOptions _opts = new() { WriteIndented = true };

    public string ConfigPath { get; }

    public ConfigService()
    {
        ConfigPath = ResolverCaminho();
    }

    private static string ResolverCaminho()
    {
        var exeDir = AppContext.BaseDirectory;

        // Produção: {app}\painel\ → {app}\worker\appsettings.json
        var prodPath = Path.GetFullPath(Path.Combine(exeDir, "..", "worker", "appsettings.json"));
        if (File.Exists(prodPath)) return prodPath;

        // Dev: sobe a árvore procurando src\sentinela-finance.worker\appsettings.json
        var dir = new DirectoryInfo(exeDir);
        while (dir != null)
        {
            var devPath = Path.Combine(dir.FullName, "src", "sentinela-finance.worker", "appsettings.json");
            if (File.Exists(devPath)) return devPath;
            dir = dir.Parent;
        }

        // Fallback: mesmo diretório do painel
        return Path.Combine(exeDir, "appsettings.json");
    }

    public AppConfig Load()
    {
        if (!File.Exists(ConfigPath)) return new AppConfig();
        var json = File.ReadAllText(ConfigPath);
        return JsonSerializer.Deserialize<AppConfig>(json, _opts) ?? new AppConfig();
    }

    public void Save(AppConfig config)
    {
        var json = JsonSerializer.Serialize(config, _opts);
        File.WriteAllText(ConfigPath, json);
    }
}
