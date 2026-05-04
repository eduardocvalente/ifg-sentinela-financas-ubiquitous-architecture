using Sentinela.Finance.Domain.Entities;

namespace Sentinela.Finance.Domain.Ports.Driven;

public interface IAlertaPublisher
{
    Task PublicarAsync(SituacaoFinanceira situacao, CancellationToken ct);
}
