using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace Sentinela.Finance.Infra.Persistence.Entities;

[Table("pagamentos")]
public class PagamentoEntity
{
    [Key]
    [Column("id")]
    public int Id { get; set; }

    [Column("descricao")]
    [MaxLength(200)]
    public string Descricao { get; set; } = "";

    [Column("valor", TypeName = "numeric(18,2)")]
    public decimal Valor { get; set; }

    [Column("vencimento")]
    public DateOnly Vencimento { get; set; }

    [Column("cnpj")]
    [MaxLength(14)]
    public string Cnpj { get; set; } = "";

    [Column("status")]
    [MaxLength(20)]
    public string Status { get; set; } = "Pendente";

    public EmpresaEntity Empresa { get; set; } = null!;
}
