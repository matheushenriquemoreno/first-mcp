using EstoqueMoveis.Domain.Contratos;
using EstoqueMoveis.Domain.Entidades;
using EstoqueMoveis.Domain.Excecoes;
using EstoqueMoveis.Application.Contratos;
using EstoqueMoveis.Application.Excecoes;

namespace EstoqueMoveis.Application.Features.CadastroMovel;

/// <summary>Executa a preparação e o cadastro de um móvel.</summary>
public sealed class CadastroMovelService(IMovelRepositorio repositorio)
{
    public async Task<NovoMovelRequest> ValidarAsync(
        NovoMovelRequest requisicao,
        CancellationToken ct = default)
    {
        var sku = NormalizarSkuOpcional(requisicao.Sku);
        var movel = CriarRascunho(requisicao, sku ?? "TMP");

        if (sku is not null && await repositorio.ExisteSkuAsync(sku, null, ct))
        {
            throw new RegraNegocioException("Já existe um móvel com o SKU informado.");
        }

        return new NovoMovelRequest(
            movel.Nome,
            movel.Categoria,
            movel.Material,
            movel.Cor,
            movel.Preco,
            movel.QuantidadeEstoque,
            movel.EstoqueMinimo,
            movel.Descricao,
            sku);
    }

    public async Task<ResultadoMovel> ExecutarAsync(
        NovoMovelRequest requisicao,
        CancellationToken ct = default)
    {
        var validada = await ValidarAsync(requisicao, ct);
        var sku = validada.Sku ?? await GerarSkuAsync(ct);

        try
        {
            var movel = Movel.Criar(
                sku,
                validada.Nome,
                validada.Categoria,
                validada.Material,
                validada.Cor,
                validada.Preco,
                validada.QuantidadeEstoque,
                validada.EstoqueMinimo,
                validada.Descricao,
                DateTime.UtcNow);

            await repositorio.AdicionarAsync(movel, ct);

            return new ResultadoMovel(true, "Móvel cadastrado com sucesso.", MovelDto.De(movel));
        }
        catch (ExcecaoDominio ex)
        {
            throw new RegraNegocioException(ex.Message);
        }
    }

    private static Movel CriarRascunho(NovoMovelRequest requisicao, string sku)
    {
        try
        {
            return Movel.Criar(
                sku,
                requisicao.Nome,
                requisicao.Categoria,
                requisicao.Material,
                requisicao.Cor,
                requisicao.Preco,
                requisicao.QuantidadeEstoque,
                requisicao.EstoqueMinimo,
                requisicao.Descricao,
                DateTime.UtcNow);
        }
        catch (ExcecaoDominio ex)
        {
            throw new RegraNegocioException(ex.Message);
        }
    }

    private static string? NormalizarSkuOpcional(string? sku)
    {
        if (string.IsNullOrWhiteSpace(sku))
        {
            return null;
        }

        try
        {
            return Movel.Criar(
                    sku,
                    "Móvel temporário",
                    default,
                    default,
                    "N/A",
                    1,
                    0,
                    0,
                    null,
                    DateTime.UtcNow)
                .Sku;
        }
        catch (ExcecaoDominio ex)
        {
            throw new RegraNegocioException(ex.Message);
        }
    }

    private async Task<string> GerarSkuAsync(CancellationToken ct)
    {
        var ano = DateTime.UtcNow.Year;
        var sequencial = (int)(await repositorio.ContarAsync(ct)) + 1;

        for (var tentativa = 0; tentativa < 20; tentativa++, sequencial++)
        {
            var candidato = $"MOV-{ano}-{sequencial:D4}";

            if (!await repositorio.ExisteSkuAsync(candidato, null, ct))
            {
                return candidato;
            }
        }

        return $"MOV-{ano}-{Guid.NewGuid().ToString("N")[..6].ToUpperInvariant()}";
    }
}
