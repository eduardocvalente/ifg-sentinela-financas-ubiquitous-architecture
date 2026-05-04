namespace Sentinela.Finance.Domain.Errors;

public sealed class IntegracaoBancariaError : DomainError
{
    public IntegracaoBancariaError(string detalhe)
        : base("INT001", $"Falha na integração bancária: {detalhe}") { }
}
