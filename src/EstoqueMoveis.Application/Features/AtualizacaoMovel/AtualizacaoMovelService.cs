using EstoqueMoveis.Domain.Contratos;
using EstoqueMoveis.Domain.Excecoes;
using EstoqueMoveis.Application.Contratos;
using EstoqueMoveis.Application.Excecoes;

namespace EstoqueMoveis.Application.Features.AtualizacaoMovel;

/// <summary>Executa a atualização parcial de um móvel existente.</summary>
public sealed class AtualizacaoMovelService(IMovelRepositorio repositorio)
{
    public async Task<ResultadoMovel> ExecutarAsync(
        string id,
        AtualizarMovelRequest requisicao,
        CancellationToken ct = default)
    {
        var movel = await repositorio.ObterPorIdAsync(id, ct)
            ?? throw new RegraNegocioException("Móvel não encontrado para o id informado.");

        var sku = NormalizarSkuOpcional(requisicao.Sku);

        if (sku is not null
            && !string.Equals(sku, movel.Sku, StringComparison.Ordinal)
            && await repositorio.ExisteSkuAsync(sku, movel.Id, ct))
        {
            throw new RegraNegocioException("Já existe um móvel com o SKU informado.");
        }

        try
        {
            movel.Atualizar(
                requisicao.Nome,
                requisicao.Categoria,
                requisicao.Material,
                requisicao.Cor,
                requisicao.Preco,
                requisicao.QuantidadeEstoque,
                requisicao.EstoqueMinimo,
                requisicao.Ativo,
                requisicao.Descricao,
                sku,
                DateTime.UtcNow);
        }
        catch (ExcecaoDominio ex)
        {
            throw new RegraNegocioException(ex.Message);
        }

        if (!await repositorio.AtualizarAsync(movel, ct))
        {
            throw new RegraNegocioException("Móvel não encontrado para o id informado.");
        }

        return new ResultadoMovel(true, "Móvel atualizado com sucesso.", MovelDto.De(movel));
    }

    private static string? NormalizarSkuOpcional(string? sku)
    {
        if (string.IsNullOrWhiteSpace(sku))
        {
            return null;
        }

        try
        {
            return EstoqueMoveis.Domain.Entidades.Movel.Criar(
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
}
