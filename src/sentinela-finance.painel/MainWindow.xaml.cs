using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Animation;
using Sentinela.Finance.Domain.Utils;
using Sentinela.Finance.Painel.ViewModels;
using sentinela_finance.painel.Services;

namespace sentinela_finance.painel;

public partial class MainWindow : Window
{
    private readonly PainelViewModel _vm;
    private readonly ConfigService _configSvc = new();

    public MainWindow()
    {
        InitializeComponent();
        _vm = new PainelViewModel();
        ListaAlertas.ItemsSource = _vm.Alertas;

        Loaded += async (_, _) => await InicializarAsync();

        _vm.Alertas.CollectionChanged += (_, _) =>
            TxtUltimaAtualizacao.Text = DateUtils.FormatarParaPainel(DateTime.Now);
    }

    private async Task InicializarAsync()
    {
        var cfg = _configSvc.Load();

        if (!cfg.Configurado)
        {
            AtualizarPanels(configurado: false);
            var janela = new ConfiguracaoWindow { Owner = this };
            janela.ShowDialog();

            if (janela.Salvo)
            {
                AtualizarPanels(configurado: true);
                await ConectarAsync();
            }
            return;
        }

        AtualizarPanels(configurado: true);
        await ConectarAsync();
    }

    private void AtualizarPanels(bool configurado)
    {
        BarraStatus.Visibility     = configurado ? Visibility.Visible  : Visibility.Collapsed;
        ListaAlertas.Visibility    = configurado ? Visibility.Visible  : Visibility.Collapsed;
        PanelBoasVindas.Visibility = configurado ? Visibility.Collapsed : Visibility.Visible;
    }

    private async Task ConectarAsync()
    {
        var cfg = _configSvc.Load();
        try
        {
            await _vm.ConectarAsync(cfg.Mqtt.Host, cfg.Mqtt.Port);
            await _vm.CarregarHistoricoAsync(cfg.ConnectionStrings.Default);
            TxtStatus.Text       = _vm.StatusConexao;
            TxtStatus.Foreground = Brushes.LightGreen;
        }
        catch (Exception ex)
        {
            TxtStatus.Text = $"Erro: {ex.Message}";
        }
    }

    private void BtnLogo_Click(object sender, RoutedEventArgs e)
    {
        var scale = (ScaleTransform)BtnLogo.RenderTransform;
        var bounce = new DoubleAnimationUsingKeyFrames();
        bounce.KeyFrames.Add(new EasingDoubleKeyFrame(1.25, KeyTime.FromTimeSpan(TimeSpan.FromMilliseconds(100)),
            new CubicEase { EasingMode = EasingMode.EaseOut }));
        bounce.KeyFrames.Add(new EasingDoubleKeyFrame(1.0, KeyTime.FromTimeSpan(TimeSpan.FromMilliseconds(220)),
            new CubicEase { EasingMode = EasingMode.EaseIn }));

        scale.BeginAnimation(ScaleTransform.ScaleXProperty, bounce);
        scale.BeginAnimation(ScaleTransform.ScaleYProperty, bounce);
    }

    private async void BtnConfigurarAgora_Click(object sender, RoutedEventArgs e)
    {
        var janela = new ConfiguracaoWindow { Owner = this };
        janela.ShowDialog();

        if (janela.Salvo)
        {
            AtualizarPanels(configurado: true);
            await ConectarAsync();
        }
    }

    private async void BtnConfiguracoes_Click(object sender, RoutedEventArgs e)
    {
        var janela = new ConfiguracaoWindow { Owner = this };
        janela.ShowDialog();

        if (janela.Salvo)
        {
            TxtStatus.Text = "Reconectando...";
            TxtStatus.Foreground = Brushes.Yellow;
            await _vm.DisposeAsync();
            _vm.Reiniciar();
            AtualizarPanels(configurado: true);
            await ConectarAsync();
        }
    }

    protected override async void OnClosed(EventArgs e)
    {
        await _vm.DisposeAsync();
        base.OnClosed(e);
    }
}
