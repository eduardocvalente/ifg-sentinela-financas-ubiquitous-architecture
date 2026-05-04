namespace Sentinela.Finance.Domain.Errors;

public sealed class ValidacaoError : DomainError
{
    public IReadOnlyList<string> Campos { get; }

    public ValidacaoError(IEnumerable<string> campos)
        : base("VAL001", "Dados inválidos")
    {
        Campos = campos.ToList();
    }
}
