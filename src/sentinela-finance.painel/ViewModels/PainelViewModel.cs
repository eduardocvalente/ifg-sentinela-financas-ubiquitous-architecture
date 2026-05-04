using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Runtime.CompilerServices;
using System.Text.Json;
using MQTTnet;
using MQTTnet.Client;
using Sentinela.Finance.Domain.Enums;

namespace Sentinela.Finance.Painel.ViewModels;

public sealed class AlertaItem
{
    public string    Cnpj      { get; init; } = "";
    public string    Nivel     { get; init; } = "";
    public string    Mensagem  { get; init; } = "";
    public string    Momento   { get; init; } = "";
    public string    CorFundo  => Nivel switch
    {
        "Critico" => "#FFCCCC",
        "Alerta"  => "#FFE5CC",
        "Info"    => "#CCE5FF",
        _         => "#E8F5E9"
    };
}

public sealed class PainelViewModel : INotifyPropertyChanged, IAsyncDisposable
{
    private IMqttClient _mqttClient;
    private string _statusConexao = "Desconectado";

    public ObservableCollection<AlertaItem> Alertas { get; } = [];

    public string StatusConexao
    {
        get => _statusConexao;
        private set { _statusConexao = value; OnPropertyChanged(); }
    }

    public PainelViewModel() => _mqttClient = CriarCliente();

    public void Reiniciar()
    {
        Alertas.Clear();
        StatusConexao = "Desconectado";
        _mqttClient = CriarCliente();
    }

    public async Task ConectarAsync(string host, int porta)
    {
        var options = new MqttClientOptionsBuilder()
            .WithTcpServer(host, porta)
            .WithClientId($"sentinela-painel-{Environment.MachineName}")
            .Build();

        _mqttClient.ApplicationMessageReceivedAsync += OnMensagemRecebidaAsync;

        await _mqttClient.ConnectAsync(options);
        await _mqttClient.SubscribeAsync("financeiro/alerta/#");

        StatusConexao = $"Conectado a {host}:{porta}";
    }

    private static IMqttClient CriarCliente() => new MqttFactory().CreateMqttClient();

    private Task OnMensagemRecebidaAsync(MqttApplicationMessageReceivedEventArgs e)
    {
        try
        {
            var json = System.Text.Encoding.UTF8.GetString(e.ApplicationMessage.PayloadSegment);
            var doc  = JsonDocument.Parse(json);

            var alerta = new AlertaItem
            {
                Cnpj     = doc.RootElement.GetProperty("Cnpj").GetString() ?? "",
                Nivel    = doc.RootElement.GetProperty("Nivel").GetString() ?? "",
                Mensagem = doc.RootElement.GetProperty("Mensagem").GetString() ?? "",
                Momento  = Domain.Utils.DateUtils.FormatarParaPainel(
                    doc.RootElement.GetProperty("Momento").GetDateTime())
            };

            System.Windows.Application.Current.Dispatcher.Invoke(() =>
            {
                Alertas.Insert(0, alerta);
                if (Alertas.Count > 100)
                    Alertas.RemoveAt(Alertas.Count - 1);
            });
        }
        catch { }

        return Task.CompletedTask;
    }

    public async Task CarregarHistoricoAsync(string connectionString)
    {
        try
        {
            await using var conn = new Npgsql.NpgsqlConnection(connectionString);
            await conn.OpenAsync();

            const string sql = """
                SELECT DISTINCT ON (cnpj) cnpj, nivel, mensagem, registrado_em
                FROM historico_situacoes
                ORDER BY cnpj, registrado_em DESC
                """;

            await using var cmd    = new Npgsql.NpgsqlCommand(sql, conn);
            await using var reader = await cmd.ExecuteReaderAsync();

            var items = new List<AlertaItem>();
            while (await reader.ReadAsync())
                items.Add(new AlertaItem
                {
                    Cnpj     = reader.GetString(0),
                    Nivel    = reader.GetString(1),
                    Mensagem = reader.GetString(2),
                    Momento  = Domain.Utils.DateUtils.FormatarParaPainel(reader.GetDateTime(3))
                });

            System.Windows.Application.Current.Dispatcher.Invoke(() =>
            {
                foreach (var item in items)
                    Alertas.Add(item);
            });
        }
        catch { }
    }

    public event PropertyChangedEventHandler? PropertyChanged;
    private void OnPropertyChanged([CallerMemberName] string? name = null)
        => PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(name));

    public async ValueTask DisposeAsync()
    {
        if (_mqttClient.IsConnected)
            await _mqttClient.DisconnectAsync();
        _mqttClient.Dispose();
    }
}
