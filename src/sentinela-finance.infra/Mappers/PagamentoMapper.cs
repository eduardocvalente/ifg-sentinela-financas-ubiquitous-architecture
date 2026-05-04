using Sentinela.Finance.Domain.Entities;
using Sentinela.Finance.Domain.Results;
using Sentinela.Finance.Infra.Persistence.Entities;

namespace Sentinela.Finance.Infra.Mappers;

public static class PagamentoMapper
{
    public static Result<Pagamento> ToDomain(PagamentoEntity entity)
        => Pagamento.Criar(entity.Id, entity.Descricao, entity.Valor,
                           entity.Vencimento, entity.Cnpj, entity.Status);

    public static IReadOnlyList<Pagamento> ToDomain(IEnumerable<PagamentoEntity> entities)
        => entities
            .Select(ToDomain)
            .Where(r => r.IsSuccess)
            .Select(r => r.Value!)
            .ToList();

    public static PagamentoEntity ToEntity(Pagamento domain)
        => new()
        {
            Id         = domain.Id,
            Descricao  = domain.Descricao,
            Valor      = domain.Valor,
            Vencimento = domain.Vencimento,
            Cnpj       = domain.Cnpj,
            Status     = domain.Status.ToString()
        };
}
