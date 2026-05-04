using Sentinela.Finance.Domain.Entities;
using Sentinela.Finance.Domain.Enums;

namespace Sentinela.Finance.Application.Services.Regras;

public sealed class RegraEntradaRelevante : RegraContextoBase
{
    private const decimal LimiteEntradaRelevante = 5_000m;

    protected override bool AvaliarCondicao(DadosFinanceiros d)
        => d.EntradaUltimas24h >= LimiteEntradaRelevante;

    protected override NivelAlerta ObterNivel() => NivelAlerta.Info;

    protected override string GerarMensagem(DadosFinanceiros d)
        => $"Entrada relevante detectada: R$ {d.EntradaUltimas24h:N2} nas últimas 24h";
}
