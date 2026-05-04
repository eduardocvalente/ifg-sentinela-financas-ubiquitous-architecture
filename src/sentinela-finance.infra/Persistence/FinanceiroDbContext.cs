using Microsoft.EntityFrameworkCore;
using Sentinela.Finance.Infra.Persistence.Entities;

namespace Sentinela.Finance.Infra.Persistence;

public class FinanceiroDbContext : DbContext
{
    public FinanceiroDbContext(DbContextOptions<FinanceiroDbContext> options)
        : base(options) { }

    public DbSet<PagamentoEntity>        Pagamentos        { get; set; }
    public DbSet<EmpresaEntity>          Empresas          { get; set; }
    public DbSet<OutboxMensagemEntity>   OutboxMensagens   { get; set; }
    public DbSet<HistoricoSituacaoEntity> HistoricoSituacoes { get; set; }

    protected override void OnModelCreating(ModelBuilder builder)
        => builder.ApplyConfigurationsFromAssembly(typeof(FinanceiroDbContext).Assembly);
}
