using System.Windows;

namespace sentinela_finance.setup;

public partial class App : Application
{
    protected override void OnStartup(StartupEventArgs e)
    {
        base.OnStartup(e);
        var modo = e.Args.Contains("/uninstall") ? Modo.Desinstalar : Modo.Instalar;
        new InstaladorWindow(modo).Show();
    }
}
