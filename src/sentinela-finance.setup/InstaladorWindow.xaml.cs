using System.Diagnostics;
using System.IO;
using System.Windows;
using System.Windows.Input;
using System.Windows.Media.Animation;

namespace sentinela_finance.setup;

public partial class InstaladorWindow : Window
{
    private readonly InstalacaoService _svc = new();
    private readonly Modo _modo;

    public InstaladorWindow(Modo modo = Modo.Instalar)
    {
        InitializeComponent();
        _modo = modo;

        Loaded += (_, _) =>
        {
            if (_modo == Modo.Desinstalar)
                MostrarPanel(PanelConfirmarDesinstalar);
            else
                MostrarPanel(PanelInicial);
        };
    }

    private void TituloBar_MouseLeftButtonDown(object sender, MouseButtonEventArgs e)
    {
        if (e.ButtonState == MouseButtonState.Pressed) DragMove();
    }

    private void FecharJanela(object sender, RoutedEventArgs e) => Close();

    // ── INSTALAÇÃO ──────────────────────────────────────────────────

    private async void BtnInstalar_Click(object sender, RoutedEventArgs e)
    {
        MostrarPanel(PanelInstalando);

        var progress = new Progress<(double Percent, string Mensagem)>(report =>
        {
            AnimarProgresso(ProgressoBar, report.Percent);
            TxtPorcentagem.Text = $"{report.Percent * 100:0}%";
            TxtStatus.Text      = report.Mensagem;
        });

        try
        {
            await _svc.InstalarAsync(progress);
            MostrarPanel(PanelConcluido);
            AnimarCheckmark();
        }
        catch (Exception ex)
        {
            TxtErro.Text = ex.Message;
            MostrarPanel(PanelErro);
        }
    }

    private void AbrirPainel_Click(object sender, RoutedEventArgs e)
    {
        var exe = Path.Combine(InstalacaoService.DirInstalacao, "painel", "sentinela-finance.painel.exe");
        if (File.Exists(exe))
            Process.Start(new ProcessStartInfo(exe) { UseShellExecute = true });
        Close();
    }

    private void TentarNovamente_Click(object sender, RoutedEventArgs e)
        => MostrarPanel(PanelInicial);

    // ── DESINSTALAÇÃO ────────────────────────────────────────────────

    private async void BtnDesinstalar_Click(object sender, RoutedEventArgs e)
    {
        MostrarPanel(PanelDesinstalando);

        var progress = new Progress<(double Percent, string Mensagem)>(report =>
        {
            AnimarProgresso(ProgressoDesinstalar, report.Percent);
            TxtStatusDesinstalar.Text = report.Mensagem;
        });

        try
        {
            await _svc.DesinstalarAsync(progress);
            MessageBox.Show("Sentinela Finance foi removido do computador.",
                "Desinstalação concluída", MessageBoxButton.OK, MessageBoxImage.Information);
            Close();
        }
        catch (Exception ex)
        {
            TxtErro.Text = ex.Message;
            MostrarPanel(PanelErro);
        }
    }

    // ── HELPERS ─────────────────────────────────────────────────────

    private void MostrarPanel(System.Windows.Controls.Panel panel)
    {
        foreach (var p in new System.Windows.Controls.Panel[]
        {
            PanelInicial, PanelInstalando, PanelConcluido, PanelErro,
            PanelDesinstalando, PanelConfirmarDesinstalar
        })
        {
            p.Visibility = p == panel ? Visibility.Visible : Visibility.Collapsed;
        }
    }

    private static void AnimarProgresso(System.Windows.Controls.ProgressBar bar, double para)
    {
        var anim = new DoubleAnimation(bar.Value, para * 100, TimeSpan.FromMilliseconds(700))
        {
            EasingFunction = new CubicEase { EasingMode = EasingMode.EaseOut }
        };
        bar.BeginAnimation(System.Windows.Controls.ProgressBar.ValueProperty, anim);
    }

    private void AnimarCheckmark()
    {
        var sb = new Storyboard();

        var scaleX = new DoubleAnimationUsingKeyFrames();
        scaleX.KeyFrames.Add(new EasingDoubleKeyFrame(0, KeyTime.FromTimeSpan(TimeSpan.Zero)));
        scaleX.KeyFrames.Add(new EasingDoubleKeyFrame(1.3, KeyTime.FromTimeSpan(TimeSpan.FromMilliseconds(300)))
            { EasingFunction = new BackEase { EasingMode = EasingMode.EaseOut, Amplitude = 0.5 } });
        scaleX.KeyFrames.Add(new EasingDoubleKeyFrame(1.0, KeyTime.FromTimeSpan(TimeSpan.FromMilliseconds(450))));
        Storyboard.SetTargetName(scaleX, "CheckScale");
        Storyboard.SetTargetProperty(scaleX, new PropertyPath("ScaleX"));

        var scaleY = scaleX.Clone();
        Storyboard.SetTargetName(scaleY, "CheckScale");
        Storyboard.SetTargetProperty(scaleY, new PropertyPath("ScaleY"));

        sb.Children.Add(scaleX);
        sb.Children.Add(scaleY);
        sb.Begin(TxtCheck);
    }
}

public enum Modo { Instalar, Desinstalar }
