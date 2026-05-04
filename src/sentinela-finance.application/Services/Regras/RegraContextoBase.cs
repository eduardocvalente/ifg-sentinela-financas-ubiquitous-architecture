using Sentinela.Finance.Domain.Entities;
using Sentinela.Finance.Domain.Enums;

namespace Sentinela.Finance.Application.Services.Regras;

public abstract class RegraContextoBase : IRegraContexto
{
    public bool Aplicavel(DadosFinanceiros dados)
    {
        if (dados is null) return false;
        return AvaliarCondicao(dados);
    }

    public SituacaoFinanceira Avaliar(DadosFinanceiros dados)
    {
        var nivel = ObterNivel();
        var msg   = GerarMensagem(dados);

        return nivel switch
        {
            NivelAlerta.Critico => SituacaoFinanceira.Critica(msg, dados.Cnpj),
            NivelAlerta.Alerta  => SituacaoFinanceira.Alerta(msg, dados.Cnpj),
            NivelAlerta.Info    => SituacaoFinanceira.Informativa(msg, dados.Cnpj),
            _                   => SituacaoFinanceira.Normal(dados.Cnpj)
        };
    }

    protected abstract bool AvaliarCondicao(DadosFinanceiros dados);
    protected abstract NivelAlerta ObterNivel();
    protected abstract string GerarMensagem(DadosFinanceiros dados);
}
