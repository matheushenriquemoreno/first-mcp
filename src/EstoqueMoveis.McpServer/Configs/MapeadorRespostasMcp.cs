using EstoqueMoveis.Application.Contratos;

namespace EstoqueMoveis.McpServer.Configs;

/// <summary>Representação de um móvel exposta pela borda MCP.</summary>
public sealed record MovelResposta(
    string Id,
    string Sku,
    string Nome,
    Domain.Enums.CategoriaMovel Categoria,
    Domain.Enums.MaterialMovel Material,
    string Cor,
    decimal Preco,
    int QuantidadeEstoque,
    int EstoqueMinimo,
    bool Ativo,
    string? Descricao,
    DateTime DataCadastro,
    DateTime DataAtualizacao);

/// <summary>Resultado de uma operação de escrita exposto pela borda MCP.</summary>
public sealed record ResultadoMovelResposta(bool Sucesso, string Mensagem, MovelResposta? Movel);

/// <summary>Converte contratos de serviço em respostas que não expõem entidades de domínio.</summary>
internal static class MapeadorRespostasMcp
{
    public static MovelResposta Mapear(MovelDto movel)
        => new(
            movel.Id,
            movel.Sku,
            movel.Nome,
            movel.Categoria,
            movel.Material,
            movel.Cor,
            movel.Preco,
            movel.QuantidadeEstoque,
            movel.EstoqueMinimo,
            movel.Ativo,
            movel.Descricao,
            movel.DataCadastro,
            movel.DataAtualizacao);

    public static ResultadoMovelResposta Mapear(ResultadoMovel resultado)
        => new(
            resultado.Sucesso,
            resultado.Mensagem,
            resultado.Movel is null ? null : Mapear(resultado.Movel));

    public static IReadOnlyList<MovelResposta> MapearLista(IEnumerable<MovelDto> moveis)
        => moveis.Select(Mapear).ToArray();
}
