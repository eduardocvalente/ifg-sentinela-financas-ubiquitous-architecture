namespace Sentinela.Finance.Domain.Ports.Driving;

public interface IMonitorFinanceiroUseCase
{
    Task ExecutarAsync(string cnpj, CancellationToken ct);
}
