using Sentinela.Finance.Application.Services.Regras;
using Sentinela.Finance.Domain.Entities;

namespace Sentinela.Finance.Application.Services;

public sealed class MotorRegraContexto
{
    private readonly IEnumerable<IRegraContexto> _regras;

    public MotorRegraContexto(IEnumerable<IRegraContexto> regras)
        => _regras = regras;

    public SituacaoFinanceira Avaliar(DadosFinanceiros dados)
        => _regras.FirstOrDefault(r => r.Aplicavel(dados))
                  ?.Avaliar(dados)
           ?? SituacaoFinanceira.Normal(dados.Cnpj);
}
