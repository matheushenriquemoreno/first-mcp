using EstoqueMoveis.Domain.Enums;

namespace EstoqueMoveis.Application.Contratos;

/// <summary>
/// Dados para atualização parcial de um móvel.
/// Campos nulos são ignorados; apenas os informados são aplicados.
/// </summary>
public sealed record AtualizarMovelRequest(
    string? Nome,
    CategoriaMovel? Categoria,
    MaterialMovel? Material,
    string? Cor,
    decimal? Preco,
    int? QuantidadeEstoque,
    int? EstoqueMinimo,
    bool? Ativo,
    string? Descricao,
    string? Sku);
