using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Sentinela.Finance.Domain.Ports.Driven;
using Sentinela.Finance.Infra.Persistence;

namespace Sentinela.Finance.Worker.Workers;

public sealed class OutboxPublisherWorker : MonitorBaseWorker
{
    private readonly IServiceScopeFactory _scopeFactory;

    protected override TimeSpan Intervalo => TimeSpan.FromSeconds(10);

    public OutboxPublisherWorker(IServiceScopeFactory scopeFactory,
                                 ILogger<OutboxPublisherWorker> logger)
        : base(logger)
    {
        _scopeFactory = scopeFactory;
    }

    protected override async Task ExecutarCicloAsync(CancellationToken ct)
    {
        using var scope    = _scopeFactory.CreateScope();
        var db             = scope.ServiceProvider.GetRequiredService<FinanceiroDbContext>();
        var mqttPublisher  = scope.ServiceProvider.GetRequiredService<IAlertaPublisher>();

        var pendentes = await db.OutboxMensagens
            .Where(m => m.PublicadoEm == null)
            .OrderBy(m => m.CriadoEm)
            .Take(50)
            .ToListAsync(ct);

        if (pendentes.Count == 0) return;

        foreach (var msg in pendentes)
        {
            await mqttPublisher.PublicarAsync(DesserializarSituacao(msg.Payload), ct);
            msg.PublicadoEm = DateTime.UtcNow;
        }

        await db.SaveChangesAsync(ct);
    }

    private static Domain.Entities.SituacaoFinanceira DesserializarSituacao(string payload)
    {
        using var doc = System.Text.Json.JsonDocument.Parse(payload);
        var root      = doc.RootElement;
        var cnpj      = root.TryGetProperty("Cnpj",     out var c) ? c.GetString() ?? "" : "";
        var nivel     = root.TryGetProperty("Nivel",    out var n) ? n.GetString() ?? "" : "";
        var mensagem  = root.TryGetProperty("Mensagem", out var m) ? m.GetString() ?? "" : payload;

        return nivel switch
        {
            "Critico" => Domain.Entities.SituacaoFinanceira.Critica(mensagem, cnpj),
            "Alerta"  => Domain.Entities.SituacaoFinanceira.Alerta(mensagem, cnpj),
            "Info"    => Domain.Entities.SituacaoFinanceira.Informativa(mensagem, cnpj),
            _         => Domain.Entities.SituacaoFinanceira.Normal(cnpj)
        };
    }
}
