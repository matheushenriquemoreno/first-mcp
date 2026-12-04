using EstoqueMoveis.Domain.Contratos;
using EstoqueMoveis.Application.Contratos;

namespace EstoqueMoveis.Application.Features.ConsultaMoveis;

/// <summary>Consulta o catálogo sem expor detalhes do repositório.</summary>
public sealed class ListarMoveisQuery(IMovelRepositorio repositorio)
{
    public async Task<IReadOnlyList<MovelDto>> ExecutarAsync(CancellationToken ct = default)
        => (await repositorio.ListarTodosAsync(ct))
            .Select(MovelDto.De)
            .ToArray();
}
