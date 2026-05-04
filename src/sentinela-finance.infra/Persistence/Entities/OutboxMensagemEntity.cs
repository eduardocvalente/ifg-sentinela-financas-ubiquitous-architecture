using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace Sentinela.Finance.Infra.Persistence.Entities;

[Table("outbox_mensagens")]
public class OutboxMensagemEntity
{
    [Key]
    [Column("id")]
    public Guid Id { get; set; } = Guid.NewGuid();

    [Column("topico")]
    [MaxLength(200)]
    public string Topico { get; set; } = "";

    [Column("payload", TypeName = "text")]
    public string Payload { get; set; } = "";

    [Column("criado_em")]
    public DateTime CriadoEm { get; set; } = DateTime.UtcNow;

    [Column("publicado_em")]
    public DateTime? PublicadoEm { get; set; }
}
