using FluentAssertions;
using Microsoft.Extensions.Logging.Abstractions;
using Moq;
using Sentinela.Finance.Application.Services;
using Sentinela.Finance.Application.Services.Regras;
using Sentinela.Finance.Application.UseCases;
using Sentinela.Finance.Domain.Entities;
using Sentinela.Finance.Domain.Enums;
using Sentinela.Finance.Domain.Errors;
using Sentinela.Finance.Domain.Ports.Driven;
using Sentinela.Finance.Domain.Results;

namespace Sentinela.Finance.Application.Tests;

public class MonitorFinanceiroUseCaseTests
{
    private const string Cnpj = "12345678000195";

    private static MonitorFinanceiroUseCase CriarUseCase(
        IFinanceiroRepository repo,
        IAlertaPublisher publisher,
        IPushNotificationService push)
    {
        var motor = new MotorRegraContexto(
        [
            new RegraSaldoInsuficiente(),
            new RegraPagamentoVencendo(),
            new RegraEntradaRelevante()
        ]);

        return new MonitorFinanceiroUseCase(
            repo, publisher, push, motor,
            NullLogger<MonitorFinanceiroUseCase>.Instance);
    }

    [Fact]
    public async Task ExecutarAsync_QuandoRepositorioFalha_PublicaIndisponivel()
    {
        var repo      = new Mock<IFinanceiroRepository>();
        var publisher = new Mock<IAlertaPublisher>();
        var push      = new Mock<IPushNotificationService>();

        repo.Setup(r => r.ObterDadosAsync(Cnpj, It.IsAny<CancellationToken>()))
            .ReturnsAsync(Result<DadosFinanceiros>.Fail(new IntegracaoBancariaError("timeout")));

        var useCase = CriarUseCase(repo.Object, publisher.Object, push.Object);
        await useCase.ExecutarAsync(Cnpj, CancellationToken.None);

        publisher.Verify(p => p.PublicarAsync(
            It.Is<SituacaoFinanceira>(s => s.Nivel == NivelAlerta.Alerta),
            It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task ExecutarAsync_QuandoDadosOk_PublicaSituacaoAvaliada()
    {
        var repo      = new Mock<IFinanceiroRepository>();
        var publisher = new Mock<IAlertaPublisher>();
        var push      = new Mock<IPushNotificationService>();

        var dados = new DadosFinanceiros
        {
            Cnpj                = Cnpj,
            SaldoConta          = 100m,
            TotalPagamentosHoje = 5000m
        };

        repo.Setup(r => r.ObterDadosAsync(Cnpj, It.IsAny<CancellationToken>()))
            .ReturnsAsync(Result<DadosFinanceiros>.Ok(dados));

        repo.Setup(r => r.SalvarSituacaoAsync(It.IsAny<SituacaoFinanceira>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(Result.Ok());

        var useCase = CriarUseCase(repo.Object, publisher.Object, push.Object);
        await useCase.ExecutarAsync(Cnpj, CancellationToken.None);

        publisher.Verify(p => p.PublicarAsync(
            It.Is<SituacaoFinanceira>(s => s.Nivel == NivelAlerta.Critico),
            It.IsAny<CancellationToken>()), Times.Once);
    }
}
