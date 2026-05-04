using Microsoft.Extensions.Logging;
using Sentinela.Finance.Domain.Entities;
using Sentinela.Finance.Domain.Enums;
using Sentinela.Finance.Domain.Results;

namespace Sentinela.Finance.Infra.Importers;

public sealed class OFXImporter
{
    private readonly ILogger<OFXImporter> _logger;

    public OFXImporter(ILogger<OFXImporter> logger) => _logger = logger;

    public Result<List<Pagamento>> ImportarArquivo(string caminhoArquivo, string cnpj)
    {
        try
        {
            if (!File.Exists(caminhoArquivo))
                return Result<List<Pagamento>>.Fail(
                    new Domain.Errors.ValidacaoError([$"Arquivo não encontrado: {caminhoArquivo}"]));

            var conteudo = File.ReadAllText(caminhoArquivo);
            var pagamentos = ParsearOFX(conteudo, cnpj);

            _logger.LogInformation("OFX importado: {Qtd} transações de {Arquivo}",
                pagamentos.Count, caminhoArquivo);

            return Result<List<Pagamento>>.Ok(pagamentos);
        }
        catch (Exception ex)
        {
            return Result<List<Pagamento>>.Fail(
                new Domain.Errors.IntegracaoBancariaError($"Falha ao importar OFX: {ex.Message}"));
        }
    }

    private List<Pagamento> ParsearOFX(string conteudo, string cnpj)
    {
        var pagamentos = new List<Pagamento>();
        var linhas     = conteudo.Split('\n', StringSplitOptions.RemoveEmptyEntries);

        string? descricao = null;
        decimal valor     = 0;
        DateOnly vencimento = DateOnly.FromDateTime(DateTime.Today);
        int idSequencial  = 1;

        foreach (var linha in linhas)
        {
            var l = linha.Trim();

            if (l.StartsWith("<MEMO>"))
                descricao = l.Replace("<MEMO>", "").Trim();
            else if (l.StartsWith("<TRNAMT>") &&
                     decimal.TryParse(l.Replace("<TRNAMT>", "").Trim(),
                         System.Globalization.NumberStyles.Any,
                         System.Globalization.CultureInfo.InvariantCulture, out var v))
                valor = Math.Abs(v);
            else if (l.StartsWith("<DTPOSTED>") && l.Length >= 18)
            {
                var rawData = l.Replace("<DTPOSTED>", "").Trim()[..8];
                if (DateOnly.TryParseExact(rawData, "yyyyMMdd", out var d))
                    vencimento = d;
            }
            else if (l == "</STMTTRN>" && descricao is not null && valor > 0)
            {
                var resultado = Pagamento.Criar(idSequencial++, descricao, valor,
                    vencimento, cnpj, StatusPagamento.Pendente.ToString());

                if (resultado.IsSuccess)
                    pagamentos.Add(resultado.Value!);

                descricao = null;
                valor     = 0;
            }
        }

        return pagamentos;
    }
}
