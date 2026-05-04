using Sentinela.Finance.Domain.Entities;
using Sentinela.Finance.Domain.Enums;

namespace Sentinela.Finance.Application.Services.Regras;

public sealed class RegraSaldoInsuficiente : RegraContextoBase
{
    protected override bool AvaliarCondicao(DadosFinanceiros d)
        => d.SaldoConta < d.TotalPagamentosHoje;

    protected override NivelAlerta ObterNivel() => NivelAlerta.Critico;

    protected override string GerarMensagem(DadosFinanceiros d)
        => $"Saldo R$ {d.SaldoConta:N2} insuficiente para pagamentos de R$ {d.TotalPagamentosHoje:N2}";
}
