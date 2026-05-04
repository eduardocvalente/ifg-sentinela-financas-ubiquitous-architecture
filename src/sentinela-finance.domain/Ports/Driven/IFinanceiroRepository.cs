using Sentinela.Finance.Domain.Entities;
using Sentinela.Finance.Domain.Results;

namespace Sentinela.Finance.Domain.Ports.Driven;

public interface IFinanceiroRepository
{
    Task<Result<DadosFinanceiros>> ObterDadosAsync(string cnpj, CancellationToken ct);
    Task<Result<List<Pagamento>>> ObterPagamentosVencendoAsync(string cnpj, int dias, CancellationToken ct);
    Task<Result<decimal>> ObterSaldoAsync(string cnpj, CancellationToken ct);
    Task<Result> AdicionarPagamentoAsync(Pagamento pagamento, CancellationToken ct);
    Task<Result> SalvarSituacaoAsync(SituacaoFinanceira situacao, CancellationToken ct);
}
