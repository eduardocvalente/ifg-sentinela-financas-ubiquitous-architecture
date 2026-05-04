using System.Text.Json;
using System.Text.Json.Serialization;

namespace sentinela_finance.painel.Services;

public sealed class AppConfig
{
    [JsonPropertyName("ConnectionStrings")]
    public ConnectionStringsConfig ConnectionStrings { get; set; } = new();

    [JsonPropertyName("Mqtt")]
    public MqttConfig Mqtt { get; set; } = new();

    [JsonPropertyName("Monitoramento")]
    public MonitoramentoConfig Monitoramento { get; set; } = new();

    // Indica que o usuário configurou explicitamente o sistema pelo menos uma vez
    [JsonPropertyName("Configurado")]
    public bool Configurado { get; set; } = false;

    [JsonExtensionData]
    public Dictionary<string, JsonElement>? Extra { get; set; }
}

public sealed class ConnectionStringsConfig
{
    [JsonPropertyName("Default")]
    public string Default { get; set; } =
        "Host=localhost;Port=5432;Database=sentinela_finance;Username=postgres;Password=postgres";

    public string Host     => Get("Host",     "localhost");
    public string Port     => Get("Port",     "5432");
    public string Database => Get("Database", "sentinela_finance");
    public string Username => Get("Username", "postgres");
    public string Password => Get("Password", "postgres");

    private string Get(string key, string fallback)
    {
        foreach (var part in Default.Split(';'))
        {
            var i = part.IndexOf('=');
            if (i > 0 && part[..i].Trim().Equals(key, StringComparison.OrdinalIgnoreCase))
                return part[(i + 1)..].Trim();
        }
        return fallback;
    }

    public static string Build(string host, string port, string db, string user, string pass)
        => $"Host={host};Port={port};Database={db};Username={user};Password={pass}";
}

public sealed class MqttConfig
{
    [JsonPropertyName("Host")]
    public string Host { get; set; } = "localhost";

    [JsonPropertyName("Port")]
    public int Port { get; set; } = 1883;
}

public sealed class MonitoramentoConfig
{
    [JsonPropertyName("Cnpjs")]
    public List<string> Cnpjs { get; set; } = [];
}
