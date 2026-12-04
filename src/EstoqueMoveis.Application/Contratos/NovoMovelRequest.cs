using EstoqueMoveis.Domain.Enums;

namespace EstoqueMoveis.Application.Contratos;

/// <summary>Dados necessários para cadastrar um novo móvel.</summary>
public sealed record NovoMovelRequest(
    string Nome,
    CategoriaMovel Categoria,
    MaterialMovel Material,
    string Cor,
    decimal Preco,
    int QuantidadeEstoque,
    int EstoqueMinimo,
    string? Descricao,
    string? Sku);
