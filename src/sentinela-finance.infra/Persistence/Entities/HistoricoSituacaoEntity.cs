using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace Sentinela.Finance.Infra.Persistence.Entities;

[Table("historico_situacoes")]
public class HistoricoSituacaoEntity
{
    [Key]
    [Column("id")]
    public int Id { get; set; }

    [Column("cnpj")]
    [MaxLength(14)]
    public string Cnpj { get; set; } = "";

    [Column("nivel")]
    [MaxLength(20)]
    public string Nivel { get; set; } = "";

    [Column("mensagem")]
    [MaxLength(500)]
    public string Mensagem { get; set; } = "";

    [Column("registrado_em")]
    public DateTime RegistradoEm { get; set; } = DateTime.UtcNow;
}
