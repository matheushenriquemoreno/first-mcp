using EstoqueMoveis.Domain.Contratos;
using EstoqueMoveis.Domain.Entidades;
using EstoqueMoveis.Infrastructure.Configuracao;
using Microsoft.Extensions.Options;
using MongoDB.Bson;
using MongoDB.Driver;

namespace EstoqueMoveis.Infrastructure.Persistencia;

/// <summary>Implementação do repositório de móveis sobre o MongoDB.</summary>
public sealed class MovelRepositorioMongo(IMongoDatabase database, IOptions<MongoOpcoes> opcoes) : IMovelRepositorio
{
    private readonly IMongoCollection<Movel> _colecao = database.GetCollection<Movel>(opcoes.Value.Collection);

    public async Task<Movel> AdicionarAsync(Movel movel, CancellationToken ct = default)
    {
        if (string.IsNullOrWhiteSpace(movel.Id))
        {
            movel.AtribuirIdentificador(ObjectId.GenerateNewId().ToString());
        }

        await _colecao.InsertOneAsync(movel, cancellationToken: ct);
        return movel;
    }

    public async Task AdicionarVariosAsync(IEnumerable<Movel> moveis, CancellationToken ct = default)
    {
        var lista = moveis.ToList();
        foreach (var movel in lista.Where(m => string.IsNullOrWhiteSpace(m.Id)))
        {
            movel.AtribuirIdentificador(ObjectId.GenerateNewId().ToString());
        }

        if (lista.Count == 0)
        {
            return;
        }

        await _colecao.InsertManyAsync(lista, cancellationToken: ct);
    }

    public async Task<bool> AtualizarAsync(Movel movel, CancellationToken ct = default)
    {
        if (!ObjectId.TryParse(movel.Id, out _))
        {
            return false;
        }

        var resultado = await _colecao.ReplaceOneAsync(
            m => m.Id == movel.Id,
            movel,
            cancellationToken: ct);

        return resultado.MatchedCount > 0;
    }

    public async Task<Movel?> ObterPorIdAsync(string id, CancellationToken ct = default)
    {
        if (!ObjectId.TryParse(id, out _))
        {
            return null;
        }

        return await _colecao
            .Find(m => m.Id == id)
            .FirstOrDefaultAsync(ct);
    }

    public async Task<IReadOnlyList<Movel>> ListarTodosAsync(CancellationToken ct = default)
    {
        return await _colecao
            .Find(FilterDefinition<Movel>.Empty)
            .Sort(Builders<Movel>.Sort.Ascending(m => m.Nome))
            .ToListAsync(ct);
    }

    public async Task<bool> ExisteSkuAsync(string sku, string? ignorarId = null, CancellationToken ct = default)
    {
        var filtro = Builders<Movel>.Filter.Eq(m => m.Sku, sku);

        if (!string.IsNullOrWhiteSpace(ignorarId) && ObjectId.TryParse(ignorarId, out _))
        {
            filtro &= Builders<Movel>.Filter.Ne(m => m.Id, ignorarId);
        }

        return await _colecao.Find(filtro).AnyAsync(ct);
    }

    public async Task<long> ContarAsync(CancellationToken ct = default)
    {
        return await _colecao.CountDocumentsAsync(FilterDefinition<Movel>.Empty, cancellationToken: ct);
    }
}
