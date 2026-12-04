using System.ComponentModel;
using EstoqueMoveis.Application.Contratos;
using ModelContextProtocol.Server;
using EstoqueMoveis.McpServer.Configs;

namespace EstoqueMoveis.McpServer.Ferramentas;

/// <summary>Tools de consulta do estoque de móveis.</summary>
[McpServerToolType]
public sealed class FerramentasConsulta(IMovelService servico)
{
    /// <summary>
    /// Lista o catálogo por uma tool convencional. Existe porque alguns conectores MCP
    /// (como o ChatGPT) expõem apenas Tools e não oferecem a interface de Resources.
    /// </summary>
    [McpServerTool(Name = "listar_moveis", ReadOnly = true, Idempotent = true, OpenWorld = false)]
    [Description("Lista todos os móveis cadastrados no estoque, com id, SKU, nome, categoria, material, cor, preço, quantidade em estoque, estoque mínimo e status. Use esta ferramenta para consultar o catálogo quando a leitura de Resources não estiver disponível.")]
    public async Task<IReadOnlyList<MovelResposta>> ListarMoveis(CancellationToken ct = default)
        => MapeadorRespostasMcp.MapearLista(
            await TradutorExcecoesMcp.ExecutarAsync(
                () => servico.ListarTodosAsync(ct)));
}
