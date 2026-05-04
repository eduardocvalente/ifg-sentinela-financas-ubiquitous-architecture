using Sentinela.Finance.Domain.Enums;

namespace Sentinela.Finance.Domain.Entities;

public sealed class SituacaoFinanceira
{
    public NivelAlerta Nivel    { get; }
    public string      Mensagem { get; }
    public string      Cnpj    { get; }
    public DateTime    Momento  { get; }

    private SituacaoFinanceira(NivelAlerta nivel, string mensagem, string cnpj = "")
    {
        Nivel    = nivel;
        Mensagem = mensagem;
        Cnpj     = cnpj;
        Momento  = DateTime.UtcNow;
    }

    public static SituacaoFinanceira Critica(string msg, string cnpj = "")
        => new(NivelAlerta.Critico, msg, cnpj);

    public static SituacaoFinanceira Alerta(string msg, string cnpj = "")
        => new(NivelAlerta.Alerta, msg, cnpj);

    public static SituacaoFinanceira Informativa(string msg, string cnpj = "")
        => new(NivelAlerta.Info, msg, cnpj);

    public static SituacaoFinanceira Normal(string cnpj = "")
        => new(NivelAlerta.Normal, "Situação estável", cnpj);

    public static SituacaoFinanceira Indisponivel(string cnpj = "")
        => new(NivelAlerta.Alerta, "Sistema indisponível", cnpj);
}
