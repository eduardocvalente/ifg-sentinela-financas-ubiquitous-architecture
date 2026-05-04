using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Sentinela.Finance.Infra.Persistence.Entities;

namespace Sentinela.Finance.Infra.Persistence.Configurations;

public class PagamentoConfiguration : IEntityTypeConfiguration<PagamentoEntity>
{
    public void Configure(EntityTypeBuilder<PagamentoEntity> builder)
    {
        builder.ToTable("pagamentos");
        builder.HasKey(p => p.Id);

        builder.Property(p => p.Descricao).HasMaxLength(200).IsRequired();
        builder.Property(p => p.Valor).HasPrecision(18, 2).IsRequired();
        builder.Property(p => p.Cnpj).HasMaxLength(14).IsFixedLength().IsRequired();
        builder.Property(p => p.Status).HasMaxLength(20).IsRequired();

        builder.ToTable(t =>
        {
            t.HasCheckConstraint("ck_pagamento_valor_positivo", "valor > 0");
            t.HasCheckConstraint("ck_pagamento_status_valido",
                "status IN ('Pendente', 'Pago', 'Vencido', 'Cancelado')");
        });

        builder.HasIndex(p => new { p.Cnpj, p.Vencimento })
               .HasDatabaseName("ix_pagamentos_cnpj_vencimento");

        builder.HasIndex(p => p.Status)
               .HasDatabaseName("ix_pagamentos_status");

        builder.HasOne(p => p.Empresa)
               .WithMany(e => e.Pagamentos)
               .HasForeignKey(p => p.Cnpj)
               .HasPrincipalKey(e => e.Cnpj);
    }
}
