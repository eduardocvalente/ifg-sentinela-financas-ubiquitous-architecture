using Sentinela.Finance.Domain.Entities;
using Sentinela.Finance.Domain.Enums;

namespace Sentinela.Finance.Application.Services.Regras;

public sealed class RegraPagamentoVencendo : RegraContextoBase
{
    private const int DiasAntecedencia = 2;

    protected override bool AvaliarCondicao(DadosFinanceiros d)
        => d.Pagamentos.Any(p => p.EstaVencendo(DiasAntecedencia));

    protected override NivelAlerta ObterNivel() => NivelAlerta.Alerta;

    protected override string GerarMensagem(DadosFinanceiros d)
    {
        var qtd = d.Pagamentos.Count(p => p.EstaVencendo(DiasAntecedencia));
        return $"{qtd} pagamento(s) vencendo nos próximos {DiasAntecedencia} dias úteis";
    }
}
