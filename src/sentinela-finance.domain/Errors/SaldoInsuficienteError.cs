namespace Sentinela.Finance.Domain.Errors;

public sealed class SaldoInsuficienteError : DomainError
{
    public SaldoInsuficienteError(decimal saldo, decimal necessario)
        : base("FIN001", $"Saldo {saldo:N2} insuficiente. Necessário: {necessario:N2}") { }
}
