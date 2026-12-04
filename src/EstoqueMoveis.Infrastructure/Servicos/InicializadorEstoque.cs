using EstoqueMoveis.Domain.Contratos;
using EstoqueMoveis.Infrastructure.Configuracao;
using EstoqueMoveis.Application.Contratos;
using EstoqueMoveis.Infrastructure.Semente;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace EstoqueMoveis.Infrastructure.Servicos;

/// <summary>
/// Popula a coleção com um catálogo inicial de móveis quando o estoque está vazio.
/// </summary>
public sealed class InicializadorEstoque(
    IMovelService servico,
    IMovelRepositorio repositorio,
    IOptions<EstoqueOpcoes> opcoes,
    ILogger<InicializadorEstoque> logger)
{
    /// <summary>Inicializa os dados respeitando a configuração de carga automática.</summary>
    public async Task InicializarAsync(CancellationToken ct = default)
    {
        if (!opcoes.Value.SementeAutomatica)
        {
            logger.LogDebug("Inicialização automática desativada pela configuração.");
            return;
        }

        var totalAtual = await repositorio.ContarAsync(ct);
        if (totalAtual > 0)
        {
            logger.LogInformation("Estoque já possui {Quantidade} móveis cadastrados; catálogo inicial ignorado.", totalAtual);
            return;
        }

        var catalogo = CatalogoInicial.ObterItens();

        var inseridos = 0;
        string? idRack = null;

        foreach (var item in catalogo)
        {
            var resultado = await servico.AdicionarAsync(item, ct);
            inseridos++;

            if (item.Nome.StartsWith("Rack de TV", StringComparison.Ordinal))
            {
                idRack = resultado.Movel?.Id;
            }
        }

        // Deixa um item inativo para exercitar filtros e cenários de catálogo.
        if (!string.IsNullOrEmpty(idRack))
        {
            await servico.AtualizarAsync(
                idRack,
                new AtualizarMovelRequest(null, null, null, null, null, null, null, false, null, null),
                ct);
        }

        logger.LogInformation("Inicialização do estoque concluída: {Quantidade} móveis cadastrados.", inseridos);
    }
}
