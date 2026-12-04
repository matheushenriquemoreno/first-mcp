using System.Collections.Concurrent;
using EstoqueMoveis.Domain.Contratos;
using EstoqueMoveis.Domain.Entidades;
using MongoDB.Bson;

namespace EstoqueMoveis.Infrastructure.Persistencia;

/// <summary>
/// Repositório em memória usado quando nenhuma conexão com o MongoDB é informada.
/// Os dados existem apenas enquanto o processo estiver vivo e são perdidos no reinício.
/// As operações são serializadas por um cadeado para manter as mesmas garantias de
/// consistência esperadas do repositório MongoDB.
/// </summary>
public sealed class MovelRepositorioMemoria : IMovelRepositorio
{
    private readonly ConcurrentDictionary<string, Movel> _moveis = new(StringComparer.Ordinal);
    private readonly object _cadeado = new();

    public Task<Movel> AdicionarAsync(Movel movel, CancellationToken ct = default)
    {
        ct.ThrowIfCancellationRequested();

        lock (_cadeado)
        {
            if (string.IsNullOrWhiteSpace(movel.Id))
            {
                movel.AtribuirIdentificador(ObjectId.GenerateNewId().ToString());
            }

            if (!_moveis.TryAdd(movel.Id, Clonar(movel)))
            {
                throw new InvalidOperationException($"Já existe um móvel com o id {movel.Id}.");
            }

            return Task.FromResult(movel);
        }
    }

    public Task AdicionarVariosAsync(IEnumerable<Movel> moveis, CancellationToken ct = default)
    {
        ct.ThrowIfCancellationRequested();

        var lista = moveis.ToList();

        lock (_cadeado)
        {
            foreach (var movel in lista)
            {
                if (string.IsNullOrWhiteSpace(movel.Id))
                {
                    movel.AtribuirIdentificador(ObjectId.GenerateNewId().ToString());
                }

                if (_moveis.ContainsKey(movel.Id))
                {
                    throw new InvalidOperationException($"Já existe um móvel com o id {movel.Id}.");
                }
            }

            foreach (var movel in lista)
            {
                _moveis[movel.Id] = Clonar(movel);
            }
        }

        return Task.CompletedTask;
    }

    public Task<bool> AtualizarAsync(Movel movel, CancellationToken ct = default)
    {
        ct.ThrowIfCancellationRequested();

        lock (_cadeado)
        {
            if (!_moveis.ContainsKey(movel.Id))
            {
                return Task.FromResult(false);
            }

            _moveis[movel.Id] = Clonar(movel);
            return Task.FromResult(true);
        }
    }

    public Task<Movel?> ObterPorIdAsync(string id, CancellationToken ct = default)
    {
        ct.ThrowIfCancellationRequested();

        lock (_cadeado)
        {
            return Task.FromResult(_moveis.TryGetValue(id, out var movel) ? Clonar(movel) : null);
        }
    }

    public Task<IReadOnlyList<Movel>> ListarTodosAsync(CancellationToken ct = default)
    {
        ct.ThrowIfCancellationRequested();

        lock (_cadeado)
        {
            IReadOnlyList<Movel> resultado = _moveis.Values
                .Select(Clonar)
                .OrderBy(movel => movel.Nome, StringComparer.Ordinal)
                .ToList();

            return Task.FromResult(resultado);
        }
    }

    public Task<bool> ExisteSkuAsync(string sku, string? ignorarId = null, CancellationToken ct = default)
    {
        ct.ThrowIfCancellationRequested();

        var idIgnorado = string.IsNullOrWhiteSpace(ignorarId) ? null : ignorarId;

        lock (_cadeado)
        {
            var existe = _moveis.Values.Any(movel =>
                string.Equals(movel.Sku, sku, StringComparison.Ordinal)
                && (idIgnorado is null || !string.Equals(movel.Id, idIgnorado, StringComparison.Ordinal)));

            return Task.FromResult(existe);
        }
    }

    public Task<long> ContarAsync(CancellationToken ct = default)
    {
        ct.ThrowIfCancellationRequested();

        lock (_cadeado)
        {
            return Task.FromResult((long)_moveis.Count);
        }
    }

    // Copiar na entrada e na saída evita que o serviço altere o estado armazenado
    // sem passar por AtualizarAsync (o mesmo cuidado que o MongoDB exige).
    private static Movel Clonar(Movel origem)
        => Movel.Reidratar(
            origem.Id,
            origem.Sku,
            origem.Nome,
            origem.Categoria,
            origem.Material,
            origem.Cor,
            origem.Preco,
            origem.QuantidadeEstoque,
            origem.EstoqueMinimo,
            origem.Ativo,
            origem.Descricao,
            origem.DataCadastro,
            origem.DataAtualizacao);
}
