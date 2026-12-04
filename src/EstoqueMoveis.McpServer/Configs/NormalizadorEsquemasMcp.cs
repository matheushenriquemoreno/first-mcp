using System.Text.Json;
using System.Text.Json.Nodes;
using ModelContextProtocol.Server;

namespace EstoqueMoveis.McpServer.Configs;

/// <summary>
/// Reescreve uniões de tipo com <c>null</c> (<c>type: ["string", "null"]</c>) para
/// <c>anyOf</c> com um único <c>type</c> por ramo. O formato original é JSON Schema
/// válido, mas alguns clientes MCP (e dialetos de function calling) recusam uniões
/// no campo <c>type</c>. A transformação preserva o contrato: o campo continua
/// anulável, apenas em uma forma mais portátil.
/// </summary>
internal static class NormalizadorEsquemasMcp
{
    /// <summary>Ajusta os esquemas de entrada e saída de todas as tools registradas.</summary>
    public static void Normalizar(McpServerOptions opcoes)
    {
        if (opcoes.ToolCollection is null)
        {
            return;
        }

        foreach (var ferramenta in opcoes.ToolCollection)
        {
            var protocoloTool = ferramenta.ProtocolTool;
            protocoloTool.InputSchema = Transformar(protocoloTool.InputSchema);

            if (protocoloTool.OutputSchema is { } esquemaSaida)
            {
                protocoloTool.OutputSchema = Transformar(esquemaSaida);
            }
        }
    }

    private static JsonElement Transformar(JsonElement esquema)
    {
        var no = JsonNode.Parse(esquema.GetRawText());

        TransformarNo(no);

        return JsonSerializer.SerializeToElement(no);
    }

    private static void TransformarNo(JsonNode? no)
    {
        switch (no)
        {
            case JsonObject objeto:
                TransformarObjeto(objeto);

                // A cópia evita modificar a coleção enquanto ela é percorrida.
                foreach (var valor in objeto.Select(par => par.Value).ToArray())
                {
                    TransformarNo(valor);
                }

                break;

            case JsonArray array:
                foreach (var item in array)
                {
                    TransformarNo(item);
                }

                break;
        }
    }

    private static void TransformarObjeto(JsonObject objeto)
    {
        if (objeto["type"] is not JsonArray tipos)
        {
            return;
        }

        var nomes = tipos
            .Select(tipo => tipo is null ? null : tipo.GetValue<string>())
            .Where(nome => nome is not null)
            .OfType<string>()
            .ToList();

        if (!nomes.Contains("null") || nomes.Count < 2)
        {
            return;
        }

        var naoNulos = nomes.Where(nome => nome != "null").ToList();
        var enumOriginal = objeto["enum"] as JsonArray;
        var ramificacoes = new JsonArray();

        foreach (var tipo in naoNulos)
        {
            var ramo = new JsonObject { ["type"] = tipo };

            if (enumOriginal is not null)
            {
                var valores = new JsonArray();

                foreach (var valor in enumOriginal)
                {
                    if (valor is not null && valor.GetValueKind() != JsonValueKind.Null)
                    {
                        valores.Add(valor.DeepClone());
                    }
                }

                if (valores.Count > 0)
                {
                    ramo["enum"] = valores;
                }
            }

            ramificacoes.Add(ramo);
        }

        ramificacoes.Add(new JsonObject { ["type"] = "null" });

        objeto.Remove("type");
        objeto.Remove("enum");
        objeto["anyOf"] = ramificacoes;
    }
}
