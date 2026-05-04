namespace Sentinela.Finance.Domain;

public abstract class DomainError
{
    public string Codigo   { get; }
    public string Mensagem { get; }

    protected DomainError(string codigo, string mensagem)
    {
        Codigo   = codigo;
        Mensagem = mensagem;
    }

    public override string ToString() => $"[{Codigo}] {Mensagem}";
}
