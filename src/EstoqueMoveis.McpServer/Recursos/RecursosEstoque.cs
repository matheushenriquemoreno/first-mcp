using System.ComponentModel;
using System.Text.Json;
using System.Text.Json.Serialization;
using EstoqueMoveis.Application.Contratos;
using ModelContextProtocol.Protocol;
using ModelContextProtocol.Server;
using EstoqueMoveis.McpServer.Configs;

namespace EstoqueMoveis.McpServer.Recursos;

/// <summary>Resources de leitura do estoque de móveis.</summary>
[McpServerResourceType]
public sealed class RecursosEstoque(IMovelService servico)
{
    private static readonly JsonSerializerOptions OpcoesJson = new(JsonSerializerDefaults.Web)
    {
        WriteIndented = true,
        Converters = { new JsonStringEnumConverter() }
    };

    /// <summary>Lista todo o catálogo em JSON.</summary>
    [McpServerResource(UriTemplate = "estoque://moveis", Name = "listar_moveis", MimeType = "application/json")]
    [Description("Lista todos os móveis cadastrados no estoque, com id, SKU, categoria, material, cor, preço, quantidade, estoque mínimo e status.")]
    public async Task<TextResourceContents> ListarMoveis(CancellationToken ct)
    {
        var moveis = await TradutorExcecoesMcp.ExecutarAsync(
            () => servico.ListarTodosAsync(ct));
        var json = JsonSerializer.Serialize(MapeadorRespostasMcp.MapearLista(moveis), OpcoesJson);

        return new TextResourceContents
        {
            Uri = "estoque://moveis",
            MimeType = "application/json",
            Text = json
        };
    }
}
