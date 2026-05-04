using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;

namespace Sentinela.Finance.Worker.Workers;

public abstract class MonitorBaseWorker : BackgroundService
{
    private readonly ILogger _logger;
    protected abstract TimeSpan Intervalo { get; }

    protected MonitorBaseWorker(ILogger logger) => _logger = logger;

    protected override async Task ExecuteAsync(CancellationToken ct)
    {
        while (!ct.IsCancellationRequested)
        {
            try
            {
                await AntesDaExecucaoAsync(ct);
                await ExecutarCicloAsync(ct);
                await DepoisDaExecucaoAsync(ct);
            }
            catch (OperationCanceledException)
            {
                break;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Erro no ciclo de {Worker}", GetType().Name);
                await TratarErroAsync(ex, ct);
            }

            await Task.Delay(Intervalo, ct);
        }
    }

    protected abstract Task ExecutarCicloAsync(CancellationToken ct);
    protected virtual Task AntesDaExecucaoAsync(CancellationToken ct)  => Task.CompletedTask;
    protected virtual Task DepoisDaExecucaoAsync(CancellationToken ct) => Task.CompletedTask;
    protected virtual Task TratarErroAsync(Exception ex, CancellationToken ct) => Task.CompletedTask;
}
