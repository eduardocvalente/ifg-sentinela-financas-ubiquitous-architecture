using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Sentinela.Finance.Infra.Persistence.Entities;

namespace Sentinela.Finance.Infra.Persistence.Configurations;

public class EmpresaConfiguration : IEntityTypeConfiguration<EmpresaEntity>
{
    public void Configure(EntityTypeBuilder<EmpresaEntity> builder)
    {
        builder.ToTable("empresas");
        builder.HasKey(e => e.Id);

        builder.HasIndex(e => e.Cnpj)
               .IsUnique()
               .HasDatabaseName("ix_empresas_cnpj");

        builder.Property(e => e.Cnpj).HasMaxLength(14).IsFixedLength().IsRequired();
        builder.Property(e => e.RazaoSocial).HasMaxLength(200).IsRequired();
        builder.Property(e => e.SaldoConta).HasPrecision(18, 2).IsRequired();
        builder.Property(e => e.SaldoComprometido).HasPrecision(18, 2).IsRequired();
        builder.Property(e => e.DeviceTokenFcm).HasMaxLength(500);
    }
}
