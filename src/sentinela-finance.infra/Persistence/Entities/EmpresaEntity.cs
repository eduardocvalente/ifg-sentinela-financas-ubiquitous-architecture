using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace Sentinela.Finance.Infra.Persistence.Entities;

[Table("empresas")]
public class EmpresaEntity
{
    [Key]
    [Column("id")]
    public int Id { get; set; }

    [Column("cnpj")]
    [MaxLength(14)]
    public string Cnpj { get; set; } = "";

    [Column("razao_social")]
    [MaxLength(200)]
    public string RazaoSocial { get; set; } = "";

    [Column("saldo_conta", TypeName = "numeric(18,2)")]
    public decimal SaldoConta { get; set; }

    [Column("saldo_comprometido", TypeName = "numeric(18,2)")]
    public decimal SaldoComprometido { get; set; }

    [Column("device_token_fcm")]
    [MaxLength(500)]
    public string? DeviceTokenFcm { get; set; }

    public ICollection<PagamentoEntity> Pagamentos { get; set; } = [];
}
