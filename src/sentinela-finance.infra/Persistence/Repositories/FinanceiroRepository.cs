using Microsoft.EntityFrameworkCore;
using Npgsql;
using Sentinela.Finance.Domain.Entities;
using Sentinela.Finance.Domain.Errors;
using Sentinela.Finance.Domain.Ports.Driven;
using Sentinela.Finance.Domain.Results;
using Sentinela.Finance.Domain.Utils;
using Sentinela.Finance.Infra.Mappers;
using Sentinela.Finance.Infra.Persistence.Entities;
using System.Text.Json;

namespace Sentinela.Finance.Infra.Persistence.Repositories;

public sealed class FinanceiroRepository : IFinanceiroRepository
{
    private readonly FinanceiroDbContext _db;

    public FinanceiroRepository(FinanceiroDbContext db) => _db = db;

    public async Task<Result<DadosFinanceiros>> ObterDadosAsync(string cnpj, CancellationToken ct)
    {
        try
        {
            var empresa = await _db.Empresas
                .FirstOrDefaultAsync(e => e.Cnpj == cnpj, ct);

            if (empresa is null)
                return Result<DadosFinanceiros>.Fail(new PagamentoNaoEncontradoError(0));

            var pagamentos = await _db.Pagamentos
                .Where(p => p.Cnpj == cnpj)
                .ToListAsync(ct);

            var domainPagamentos = PagamentoMapper.ToDomain(pagamentos);
            var hoje = DateUtils.Hoje();

            var dados = new DadosFinanceiros
            {
                Cnpj                 = cnpj,
                SaldoConta           = empresa.SaldoConta,
                TotalPagamentosHoje  = domainPagamentos
                    .Where(p => p.Vencimento == hoje &&
                                p.Status == Domain.Enums.StatusPagamento.Pendente)
                    .Sum(p => p.Valor),
                TotalPagamentos7Dias = domainPagamentos
                    .Where(p => p.Vencimento >= hoje &&
                                p.Vencimento <= hoje.AddDays(7) &&
                                p.Status == Domain.Enums.StatusPagamento.Pendente)
                    .Sum(p => p.Valor),
                Pagamentos = domainPagamentos
            };

            return Result<DadosFinanceiros>.Ok(dados);
        }
        catch (Exception ex)
        {
            return Result<DadosFinanceiros>.Fail(new IntegracaoBancariaError(ex.Message));
        }
    }

    public async Task<Result<List<Pagamento>>> ObterPagamentosVencendoAsync(
        string cnpj, int dias, CancellationToken ct)
    {
        try
        {
            var limite = DateUtils.Hoje().AddDays(dias);

            var entities = await _db.Pagamentos
                .Where(p => p.Cnpj == cnpj &&
                            p.Status == "Pendente" &&
                            p.Vencimento <= limite)
                .ToListAsync(ct);

            var pagamentos = PagamentoMapper.ToDomain(entities).ToList();
            return Result<List<Pagamento>>.Ok(pagamentos);
        }
        catch (Exception ex)
        {
            return Result<List<Pagamento>>.Fail(new IntegracaoBancariaError(ex.Message));
        }
    }

    public async Task<Result<decimal>> ObterSaldoAsync(string cnpj, CancellationToken ct)
    {
        try
        {
            var empresa = await _db.Empresas
                .FirstOrDefaultAsync(e => e.Cnpj == cnpj, ct);

            return empresa is null
                ? Result<decimal>.Fail(new PagamentoNaoEncontradoError(0))
                : Result<decimal>.Ok(empresa.SaldoConta);
        }
        catch (Exception ex)
        {
            return Result<decimal>.Fail(new IntegracaoBancariaError(ex.Message));
        }
    }

    public async Task<Result> AdicionarPagamentoAsync(Pagamento pagamento, CancellationToken ct)
    {
        try
        {
            _db.Pagamentos.Add(PagamentoMapper.ToEntity(pagamento));
            await _db.SaveChangesAsync(ct);
            return Result.Ok();
        }
        catch (DbUpdateException ex) when (IsUniqueViolation(ex))
        {
            return Result.Fail(new ValidacaoError(["Pagamento já cadastrado"]));
        }
        catch (DbUpdateException ex)
        {
            return Result.Fail(new IntegracaoBancariaError(ex.InnerException?.Message ?? ex.Message));
        }
    }

    public async Task<Result> SalvarSituacaoAsync(SituacaoFinanceira situacao, CancellationToken ct)
    {
        var strategy = _db.Database.CreateExecutionStrategy();

        return await strategy.ExecuteAsync(async () =>
        {
            await using var transaction = await _db.Database.BeginTransactionAsync(ct);
            try
            {
                _db.HistoricoSituacoes.Add(new HistoricoSituacaoEntity
                {
                    Cnpj         = situacao.Cnpj,
                    Nivel        = situacao.Nivel.ToString(),
                    Mensagem     = situacao.Mensagem,
                    RegistradoEm = situacao.Momento
                });

                _db.OutboxMensagens.Add(new OutboxMensagemEntity
                {
                    Topico  = $"financeiro/alerta/{situacao.Cnpj}",
                    Payload = JsonSerializer.Serialize(new
                    {
                        situacao.Cnpj,
                        Nivel    = situacao.Nivel.ToString(),
                        situacao.Mensagem,
                        Momento  = situacao.Momento.ToString("o")
                    })
                });

                await _db.SaveChangesAsync(ct);
                await transaction.CommitAsync(ct);
                return Result.Ok();
            }
            catch (Exception ex)
            {
                await transaction.RollbackAsync(ct);
                return Result.Fail(new IntegracaoBancariaError(ex.Message));
            }
        });
    }

    private static bool IsUniqueViolation(DbUpdateException ex)
        => ex.InnerException is PostgresException pg && pg.SqlState == "23505";
}
