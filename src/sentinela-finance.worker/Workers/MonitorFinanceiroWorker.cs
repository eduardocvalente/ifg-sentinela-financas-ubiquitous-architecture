using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Sentinela.Finance.Domain.Ports.Driving;

namespace Sentinela.Finance.Worker.Workers;

public sealed class MonitorFinanceiroWorker : MonitorBaseWorker
{
    private readonly IServiceScopeFactory _scopeFactory;
    private readonly ILogger<MonitorFinanceiroWorker> _log;
    private readonly string[] _cnpjs;

    protected override TimeSpan Intervalo => TimeSpan.FromMinutes(15);

    public MonitorFinanceiroWorker(
        IServiceScopeFactory scopeFactory,
        ILogger<MonitorFinanceiroWorker> logger,
        Microsoft.Extensions.Configuration.IConfiguration configuration)
        : base(logger)
    {
        _scopeFactory = scopeFactory;
        _log          = logger;
        _cnpjs        = configuration.GetSection("Monitoramento:Cnpjs").Get<string[]>() ?? [];
    }

    protected override async Task ExecutarCicloAsync(CancellationToken ct)
    {
        _log.LogInformation("Iniciando ciclo de monitoramento para {Qtd} CNPJ(s)", _cnpjs.Length);

        foreach (var cnpj in _cnpjs)
        {
            using var scope   = _scopeFactory.CreateScope();
            var useCase = scope.ServiceProvider.GetRequiredService<IMonitorFinanceiroUseCase>();
            await useCase.ExecutarAsync(cnpj, ct);
        }
    }
}
