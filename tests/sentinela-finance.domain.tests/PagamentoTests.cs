using FluentAssertions;
using Sentinela.Finance.Domain.Entities;
using Sentinela.Finance.Domain.Enums;
using Sentinela.Finance.Domain.Errors;

namespace Sentinela.Finance.Domain.Tests;

public class PagamentoTests
{
    private static readonly string CnpjValido = "12345678000195";
    private static readonly DateOnly VencimentoFuturo =
        DateOnly.FromDateTime(DateTime.Today.AddDays(10));

    [Fact]
    public void Criar_ComDadosValidos_RetornaSucesso()
    {
        var result = Pagamento.Criar(1, "Fornecedor X", 1500m, VencimentoFuturo, CnpjValido, "Pendente");

        result.IsSuccess.Should().BeTrue();
        result.Value!.Descricao.Should().Be("Fornecedor X");
        result.Value.Valor.Should().Be(1500m);
        result.Value.Status.Should().Be(StatusPagamento.Pendente);
    }

    [Fact]
    public void Criar_ComValorNegativo_RetornaErro()
    {
        var result = Pagamento.Criar(1, "Fornecedor X", -100m, VencimentoFuturo, CnpjValido, "Pendente");

        result.IsFailure.Should().BeTrue();
        result.Error.Should().BeOfType<ValidacaoError>();
    }

    [Fact]
    public void Criar_ComDescricaoVazia_RetornaErro()
    {
        var result = Pagamento.Criar(1, "", 500m, VencimentoFuturo, CnpjValido, "Pendente");

        result.IsFailure.Should().BeTrue();
        var erro = result.Error as ValidacaoError;
        erro!.Campos.Should().Contain(c => c.Contains("Descrição"));
    }

    [Fact]
    public void Criar_ComStatusInvalido_RetornaErro()
    {
        var result = Pagamento.Criar(1, "Teste", 100m, VencimentoFuturo, CnpjValido, "INVALIDO");

        result.IsFailure.Should().BeTrue();
    }

    [Fact]
    public void EstaVencido_QuandoVencimentoPassado_RetornaTrue()
    {
        var vencimentoPassado = DateOnly.FromDateTime(DateTime.Today.AddDays(-1));
        var result = Pagamento.Criar(1, "Teste", 100m, vencimentoPassado, CnpjValido, "Pendente");

        result.Value!.EstaVencido().Should().BeTrue();
    }

    [Fact]
    public void EstaVencendo_QuandoVenceDentroDoisDias_RetornaTrue()
    {
        var vencimento = DateOnly.FromDateTime(DateTime.Today.AddDays(1));
        var result = Pagamento.Criar(1, "Urgente", 300m, vencimento, CnpjValido, "Pendente");

        result.Value!.EstaVencendo(2).Should().BeTrue();
    }

    [Fact]
    public void SituacaoFinanceira_Critica_TemNivelCorreto()
    {
        var s = SituacaoFinanceira.Critica("Saldo insuficiente", CnpjValido);

        s.Nivel.Should().Be(NivelAlerta.Critico);
        s.Cnpj.Should().Be(CnpjValido);
        s.Mensagem.Should().Be("Saldo insuficiente");
    }
}
