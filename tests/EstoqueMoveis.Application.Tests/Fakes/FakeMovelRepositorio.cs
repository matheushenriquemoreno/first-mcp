using EstoqueMoveis.Domain.Contratos;
using EstoqueMoveis.Domain.Entidades;

namespace EstoqueMoveis.Application.Tests.Fakes;

internal sealed class FakeMovelRepositorio : IMovelRepositorio
{
    private readonly Dictionary<string, Movel> _moveis = new(StringComparer.Ordinal);

    public IReadOnlyCollection<Movel> Moveis => _moveis.Values;

    public Task<Movel> AdicionarAsync(Movel movel, CancellationToken ct = default)
    {
        ct.ThrowIfCancellationRequested();

        if (string.IsNullOrWhiteSpace(movel.Id))
        {
            movel.AtribuirIdentificador($"fake-{_moveis.Count + 1}");
        }

        _moveis.Add(movel.Id, movel);
        return Task.FromResult(movel);
    }

    public Task<bool> AtualizarAsync(Movel movel, CancellationToken ct = default)
    {
        ct.ThrowIfCancellationRequested();

        if (!_moveis.ContainsKey(movel.Id))
        {
            return Task.FromResult(false);
        }

        _moveis[movel.Id] = movel;
        return Task.FromResult(true);
    }

    public Task<Movel?> ObterPorIdAsync(string id, CancellationToken ct = default)
    {
        ct.ThrowIfCancellationRequested();
        _moveis.TryGetValue(id, out var movel);
        return Task.FromResult(movel);
    }

    public Task<IReadOnlyList<Movel>> ListarTodosAsync(CancellationToken ct = default)
    {
        ct.ThrowIfCancellationRequested();
        IReadOnlyList<Movel> resultado = _moveis.Values.ToList();
        return Task.FromResult(resultado);
    }

    public Task<bool> ExisteSkuAsync(
        string sku,
        string? ignorarId = null,
        CancellationToken ct = default)
    {
        ct.ThrowIfCancellationRequested();

        var existe = _moveis.Values.Any(movel =>
            string.Equals(movel.Sku, sku, StringComparison.Ordinal)
            && !string.Equals(movel.Id, ignorarId, StringComparison.Ordinal));

        return Task.FromResult(existe);
    }

    public Task<long> ContarAsync(CancellationToken ct = default)
    {
        ct.ThrowIfCancellationRequested();
        return Task.FromResult((long)_moveis.Count);
    }

    public Task AdicionarVariosAsync(
        IEnumerable<Movel> moveis,
        CancellationToken ct = default)
    {
        ct.ThrowIfCancellationRequested();

        foreach (var movel in moveis)
        {
            AdicionarAsync(movel, ct).GetAwaiter().GetResult();
        }

        return Task.CompletedTask;
    }
}
