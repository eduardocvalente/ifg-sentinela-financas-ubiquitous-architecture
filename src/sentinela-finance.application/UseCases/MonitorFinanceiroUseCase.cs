using Microsoft.Extensions.Logging;
using Sentinela.Finance.Application.Services;
using Sentinela.Finance.Domain.Entities;
using Sentinela.Finance.Domain.Ports.Driven;
using Sentinela.Finance.Domain.Ports.Driving;

namespace Sentinela.Finance.Application.UseCases;

public sealed class MonitorFinanceiroUseCase : IMonitorFinanceiroUseCase
{
    private readonly IFinanceiroRepository _repo;
    private readonly IAlertaPublisher      _publisher;
    private readonly IPushNotificationService _push;
    private readonly MotorRegraContexto    _motor;
    private readonly ILogger<MonitorFinanceiroUseCase> _logger;

    public MonitorFinanceiroUseCase(
        IFinanceiroRepository repo,
        IAlertaPublisher publisher,
        IPushNotificationService push,
        MotorRegraContexto motor,
        ILogger<MonitorFinanceiroUseCase> logger)
    {
        _repo      = repo;
        _publisher = publisher;
        _push      = push;
        _motor     = motor;
        _logger    = logger;
    }

    public async Task ExecutarAsync(string cnpj, CancellationToken ct)
    {
        var resultado = await _repo.ObterDadosAsync(cnpj, ct);

        if (resultado.IsFailure)
        {
            _logger.LogError("Falha ao obter dados financeiros para {Cnpj}: {Erro}", cnpj, resultado.Error);
            await _publisher.PublicarAsync(SituacaoFinanceira.Indisponivel(cnpj), ct);
            return;
        }

        var situacao = _motor.Avaliar(resultado.Value!);

        _logger.LogInformation("CNPJ {Cnpj} — nível: {Nivel} — {Mensagem}",
            cnpj, situacao.Nivel, situacao.Mensagem);

        var salvar = await _repo.SalvarSituacaoAsync(situacao, ct);
        if (salvar.IsFailure)
            _logger.LogWarning("Não foi possível salvar histórico de situação: {Erro}", salvar.Error);

        await _publisher.PublicarAsync(situacao, ct);
    }
}
