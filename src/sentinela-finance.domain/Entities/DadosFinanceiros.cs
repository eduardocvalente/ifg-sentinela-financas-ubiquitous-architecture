namespace Sentinela.Finance.Domain.Entities;

public sealed class DadosFinanceiros
{
    public string           Cnpj                  { get; init; } = "";
    public decimal          SaldoConta            { get; init; }
    public decimal          TotalPagamentosHoje   { get; init; }
    public decimal          TotalPagamentos7Dias  { get; init; }
    public IReadOnlyList<Pagamento> Pagamentos    { get; init; } = [];
    public DateTime         ColetadoEm            { get; init; } = DateTime.UtcNow;

    public decimal EntradaUltimas24h
        => Pagamentos
            .Where(p => p.Status == Enums.StatusPagamento.Pago &&
                        p.Vencimento >= Utils.DateUtils.Hoje().AddDays(-1))
            .Sum(p => p.Valor);
}
