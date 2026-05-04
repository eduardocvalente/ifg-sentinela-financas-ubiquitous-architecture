using Sentinela.Finance.Domain.Entities;

namespace Sentinela.Finance.Domain.Ports.Driven;

public interface IPushNotificationService
{
    Task EnviarAsync(SituacaoFinanceira situacao, string deviceToken, CancellationToken ct);
}
