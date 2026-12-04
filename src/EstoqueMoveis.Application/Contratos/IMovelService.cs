namespace EstoqueMoveis.Application.Contratos;

/// <summary>Contrato de regras de negócio para móveis.</summary>
public interface IMovelService
{
    Task<NovoMovelRequest> ValidarNovoMovelAsync(NovoMovelRequest requisicao, CancellationToken ct = default);

    Task<ResultadoMovel> AdicionarAsync(NovoMovelRequest requisicao, CancellationToken ct = default);

    Task<ResultadoMovel> AtualizarAsync(string id, AtualizarMovelRequest requisicao, CancellationToken ct = default);

    Task<IReadOnlyList<MovelDto>> ListarTodosAsync(CancellationToken ct = default);
}
