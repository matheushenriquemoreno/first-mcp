using EstoqueMoveis.Domain.Entidades;

namespace EstoqueMoveis.Domain.Contratos;

/// <summary>Contrato de persistência de móveis.</summary>
public interface IMovelRepositorio
{
    Task<Movel> AdicionarAsync(Movel movel, CancellationToken ct = default);

    Task<bool> AtualizarAsync(Movel movel, CancellationToken ct = default);

    Task<Movel?> ObterPorIdAsync(string id, CancellationToken ct = default);

    Task<IReadOnlyList<Movel>> ListarTodosAsync(CancellationToken ct = default);

    Task<bool> ExisteSkuAsync(string sku, string? ignorarId = null, CancellationToken ct = default);

    Task<long> ContarAsync(CancellationToken ct = default);

    Task AdicionarVariosAsync(IEnumerable<Movel> moveis, CancellationToken ct = default);
}
