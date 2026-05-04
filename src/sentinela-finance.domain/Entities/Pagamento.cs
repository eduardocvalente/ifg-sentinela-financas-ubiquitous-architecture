using Sentinela.Finance.Domain.Enums;
using Sentinela.Finance.Domain.Errors;
using Sentinela.Finance.Domain.Results;
using Sentinela.Finance.Domain.Utils;

namespace Sentinela.Finance.Domain.Entities;

public sealed class Pagamento
{
    public int            Id         { get; }
    public string         Descricao  { get; }
    public decimal        Valor      { get; }
    public DateOnly       Vencimento { get; }
    public string         Cnpj       { get; }
    public StatusPagamento Status    { get; }

    private Pagamento(int id, string descricao, decimal valor,
                      DateOnly vencimento, string cnpj, StatusPagamento status)
    {
        Id         = id;
        Descricao  = descricao;
        Valor      = valor;
        Vencimento = vencimento;
        Cnpj       = cnpj;
        Status     = status;
    }

    public static Result<Pagamento> Criar(int id, string descricao, decimal valor,
                                          DateOnly vencimento, string cnpj, string statusRaw)
    {
        var erros = new List<string>();

        if (string.IsNullOrWhiteSpace(descricao))
            erros.Add("Descrição é obrigatória");

        if (valor <= 0)
            erros.Add("Valor deve ser positivo");

        if (string.IsNullOrWhiteSpace(cnpj) || cnpj.Length != 14)
            erros.Add("CNPJ deve ter 14 dígitos");

        if (!Enum.TryParse<StatusPagamento>(statusRaw, ignoreCase: true, out var status))
            erros.Add($"Status inválido: {statusRaw}");

        if (erros.Count > 0)
            return Result<Pagamento>.Fail(new ValidacaoError(erros));

        return Result<Pagamento>.Ok(new Pagamento(id, descricao, valor, vencimento, cnpj, status));
    }

    public bool EstaVencendo(int diasAntecedencia = 2)
        => DateUtils.VenceEm(Vencimento, diasAntecedencia);

    public bool EstaVencido()
        => Status == StatusPagamento.Pendente && Vencimento < DateUtils.Hoje();
}
