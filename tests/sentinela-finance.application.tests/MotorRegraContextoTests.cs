using FluentAssertions;
using Sentinela.Finance.Application.Services;
using Sentinela.Finance.Application.Services.Regras;
using Sentinela.Finance.Domain.Entities;
using Sentinela.Finance.Domain.Enums;

namespace Sentinela.Finance.Application.Tests;

public class MotorRegraContextoTests
{
    private const string Cnpj = "12345678000195";

    private static MotorRegraContexto CriarMotor() => new(
    [
        new RegraSaldoInsuficiente(),
        new RegraPagamentoVencendo(),
        new RegraEntradaRelevante()
    ]);

    [Fact]
    public void Avaliar_QuandoSaldoInsuficiente_RetornaCritico()
    {
        var motor = CriarMotor();
        var dados = new DadosFinanceiros
        {
            Cnpj                = Cnpj,
            SaldoConta          = 500m,
            TotalPagamentosHoje = 1000m
        };

        var situacao = motor.Avaliar(dados);

        situacao.Nivel.Should().Be(NivelAlerta.Critico);
    }

    [Fact]
    public void Avaliar_QuandoPagamentoVencendo_RetornaAlerta()
    {
        var motor      = CriarMotor();
        var vencimento = DateOnly.FromDateTime(DateTime.Today.AddDays(1));
        var pagamento  = Pagamento.Criar(1, "Conta", 500m, vencimento, Cnpj, "Pendente").Value!;

        var dados = new DadosFinanceiros
        {
            Cnpj                = Cnpj,
            SaldoConta          = 10_000m,
            TotalPagamentosHoje = 0m,
            Pagamentos          = [pagamento]
        };

        var situacao = motor.Avaliar(dados);

        situacao.Nivel.Should().Be(NivelAlerta.Alerta);
    }

    [Fact]
    public void Avaliar_QuandoSituacaoNormal_RetornaNormal()
    {
        var motor = CriarMotor();
        var dados = new DadosFinanceiros
        {
            Cnpj                = Cnpj,
            SaldoConta          = 10_000m,
            TotalPagamentosHoje = 0m,
            Pagamentos          = []
        };

        var situacao = motor.Avaliar(dados);

        situacao.Nivel.Should().Be(NivelAlerta.Normal);
    }
}
