using System.Collections.ObjectModel;
using System.Windows;
using System.Windows.Input;
using System.Windows.Media;
using MQTTnet;
using MQTTnet.Client;
using sentinela_finance.painel.Services;

namespace sentinela_finance.painel;

public partial class ConfiguracaoWindow : Window
{
    private readonly ConfigService _svc = new();
    private readonly ObservableCollection<string> _cnpjs = [];

    public bool Salvo { get; private set; }

    public ConfiguracaoWindow()
    {
        InitializeComponent();
        ListaCnpjs.ItemsSource = _cnpjs;
        Carregar();
    }

    private void Carregar()
    {
        var cfg = _svc.Load();

        TxtDbHost.Text       = cfg.ConnectionStrings.Host;
        TxtDbPort.Text       = cfg.ConnectionStrings.Port;
        TxtDbNome.Text       = cfg.ConnectionStrings.Database;
        TxtDbUser.Text       = cfg.ConnectionStrings.Username;
        TxtDbSenha.Password  = cfg.ConnectionStrings.Password;
        TxtMqttHost.Text     = cfg.Mqtt.Host;
        TxtMqttPort.Text     = cfg.Mqtt.Port.ToString();

        _cnpjs.Clear();
        foreach (var cnpj in cfg.Monitoramento.Cnpjs)
            _cnpjs.Add(cnpj);
    }

    private void AdicionarCnpj_Click(object sender, RoutedEventArgs e) => TentarAdicionar();

    private void TxtNovoCnpj_KeyDown(object sender, KeyEventArgs e)
    {
        if (e.Key == Key.Enter) TentarAdicionar();
    }

    private void TentarAdicionar()
    {
        var cnpj = TxtNovoCnpj.Text.Trim().Replace(".", "").Replace("/", "").Replace("-", "");

        if (cnpj.Length != 14 || !cnpj.All(char.IsDigit))
        {
            TxtErroCnpj.Text = "CNPJ inválido — informe 14 dígitos numéricos.";
            TxtErroCnpj.Visibility = Visibility.Visible;
            return;
        }

        if (_cnpjs.Contains(cnpj))
        {
            TxtErroCnpj.Text = "Este CNPJ já está na lista.";
            TxtErroCnpj.Visibility = Visibility.Visible;
            return;
        }

        TxtErroCnpj.Visibility = Visibility.Collapsed;
        _cnpjs.Add(cnpj);
        TxtNovoCnpj.Clear();
        TxtNovoCnpj.Focus();
    }

    private void RemoverCnpj_Click(object sender, RoutedEventArgs e)
    {
        if (sender is System.Windows.Controls.Button { Tag: string cnpj })
            _cnpjs.Remove(cnpj);
    }

    private async void TestarDb_Click(object sender, RoutedEventArgs e)
    {
        BtnTestarDb.IsEnabled = false;
        BtnTestarDb.Content = "Testando...";
        TxtResultadoDb.Visibility = Visibility.Collapsed;

        try
        {
            var connStr = ConnectionStringsConfig.Build(
                TxtDbHost.Text.Trim(),
                TxtDbPort.Text.Trim(),
                TxtDbNome.Text.Trim(),
                TxtDbUser.Text.Trim(),
                TxtDbSenha.Password);

            using var cts = new CancellationTokenSource(TimeSpan.FromSeconds(6));
            await using var conn = new Npgsql.NpgsqlConnection(connStr);
            await conn.OpenAsync(cts.Token);

            ExibirResultado(TxtResultadoDb, "✓  Banco conectado com sucesso", sucesso: true);
        }
        catch (OperationCanceledException)
        {
            ExibirResultado(TxtResultadoDb, "✗  Tempo esgotado — verifique host e porta", sucesso: false);
        }
        catch (Exception ex)
        {
            ExibirResultado(TxtResultadoDb, $"✗  {PrimeiraLinha(ex.Message)}", sucesso: false);
        }
        finally
        {
            BtnTestarDb.IsEnabled = true;
            BtnTestarDb.Content = "⚡ Testar conexão";
        }
    }

    private async void TestarMqtt_Click(object sender, RoutedEventArgs e)
    {
        BtnTestarMqtt.IsEnabled = false;
        BtnTestarMqtt.Content = "Testando...";
        TxtResultadoMqtt.Visibility = Visibility.Collapsed;

        IMqttClient? client = null;
        try
        {
            if (!int.TryParse(TxtMqttPort.Text.Trim(), out var porta))
                throw new FormatException("Porta MQTT inválida — use apenas números.");

            client = new MqttFactory().CreateMqttClient();
            var opts = new MqttClientOptionsBuilder()
                .WithTcpServer(TxtMqttHost.Text.Trim(), porta)
                .WithClientId($"sentinela-teste-{Guid.NewGuid().ToString("N")[..8]}")
                .Build();

            using var cts = new CancellationTokenSource(TimeSpan.FromSeconds(6));
            await client.ConnectAsync(opts, cts.Token);

            ExibirResultado(TxtResultadoMqtt, "✓  Broker MQTT acessível", sucesso: true);
        }
        catch (OperationCanceledException)
        {
            ExibirResultado(TxtResultadoMqtt, "✗  Tempo esgotado — verifique host e porta", sucesso: false);
        }
        catch (Exception ex)
        {
            ExibirResultado(TxtResultadoMqtt, $"✗  {PrimeiraLinha(ex.Message)}", sucesso: false);
        }
        finally
        {
            BtnTestarMqtt.IsEnabled = true;
            BtnTestarMqtt.Content = "⚡ Testar conexão";

            if (client != null)
            {
                try { if (client.IsConnected) await client.DisconnectAsync(); } catch { }
                client.Dispose();
            }
        }
    }

    private static void ExibirResultado(System.Windows.Controls.TextBlock txt, string mensagem, bool sucesso)
    {
        txt.Text = mensagem;
        txt.Foreground = sucesso
            ? new SolidColorBrush(Color.FromRgb(0xA6, 0xE3, 0xA1))
            : new SolidColorBrush(Color.FromRgb(0xF3, 0x8B, 0xA8));
        txt.Visibility = Visibility.Visible;
    }

    private static string PrimeiraLinha(string msg) =>
        msg.Split(['\n', '\r'], StringSplitOptions.RemoveEmptyEntries)[0];

    private void Salvar_Click(object sender, RoutedEventArgs e)
    {
        if (!int.TryParse(TxtDbPort.Text.Trim(), out _) ||
            !int.TryParse(TxtMqttPort.Text.Trim(), out var mqttPort))
        {
            MessageBox.Show("Porta inválida. Use apenas números.", "Erro de validação",
                MessageBoxButton.OK, MessageBoxImage.Warning);
            return;
        }

        var cfg = _svc.Load();

        cfg.ConnectionStrings.Default = ConnectionStringsConfig.Build(
            TxtDbHost.Text.Trim(),
            TxtDbPort.Text.Trim(),
            TxtDbNome.Text.Trim(),
            TxtDbUser.Text.Trim(),
            TxtDbSenha.Password);

        cfg.Mqtt.Host  = TxtMqttHost.Text.Trim();
        cfg.Mqtt.Port  = mqttPort;
        cfg.Monitoramento.Cnpjs = [.. _cnpjs];
        cfg.Configurado = true;

        _svc.Save(cfg);

        Salvo = true;
        MessageBox.Show(
            "Configurações salvas com sucesso!",
            "Configurações salvas", MessageBoxButton.OK, MessageBoxImage.Information);

        Close();
    }

    private void Cancelar_Click(object sender, RoutedEventArgs e) => Close();
}
