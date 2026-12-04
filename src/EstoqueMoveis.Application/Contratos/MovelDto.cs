using EstoqueMoveis.Domain.Entidades;
using EstoqueMoveis.Domain.Enums;

namespace EstoqueMoveis.Application.Contratos;

/// <summary>Dados públicos de um móvel, sem expor a entidade de domínio.</summary>
public sealed record MovelDto(
    string Id,
    string Sku,
    string Nome,
    CategoriaMovel Categoria,
    MaterialMovel Material,
    string Cor,
    decimal Preco,
    int QuantidadeEstoque,
    int EstoqueMinimo,
    bool Ativo,
    string? Descricao,
    DateTime DataCadastro,
    DateTime DataAtualizacao)
{
    public static MovelDto De(Movel movel)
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
}
