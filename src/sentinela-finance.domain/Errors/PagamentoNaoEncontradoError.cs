namespace Sentinela.Finance.Domain.Errors;

public sealed class PagamentoNaoEncontradoError : DomainError
{
    public PagamentoNaoEncontradoError(int id)
        : base("FIN002", $"Pagamento {id} não encontrado") { }
}
