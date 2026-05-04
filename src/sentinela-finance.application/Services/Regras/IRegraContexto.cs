using Sentinela.Finance.Domain.Entities;

namespace Sentinela.Finance.Application.Services.Regras;

public interface IRegraContexto
{
    bool Aplicavel(DadosFinanceiros dados);
    SituacaoFinanceira Avaliar(DadosFinanceiros dados);
}
