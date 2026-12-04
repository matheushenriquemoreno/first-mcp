using EstoqueMoveis.Domain.Contratos;
using EstoqueMoveis.Application.Contratos;
using EstoqueMoveis.Application.Features.AtualizacaoMovel;
using EstoqueMoveis.Application.Features.CadastroMovel;
using EstoqueMoveis.Application.Features.ConsultaMoveis;

namespace EstoqueMoveis.Application.Servicos;

/// <summary>
/// Fachada de compatibilidade para os consumidores atuais do módulo de estoque.
/// A implementação dos casos de uso fica organizada em Features.
/// </summary>
public sealed class MovelService(IMovelRepositorio repositorio) : IMovelService
{
    private readonly CadastroMovelService _cadastro = new(repositorio);
    private readonly AtualizacaoMovelService _atualizacao = new(repositorio);
    private readonly ListarMoveisQuery _consulta = new(repositorio);

    public Task<NovoMovelRequest> ValidarNovoMovelAsync(
        NovoMovelRequest requisicao,
        CancellationToken ct = default)
        => _cadastro.ValidarAsync(requisicao, ct);

    public Task<ResultadoMovel> AdicionarAsync(
        NovoMovelRequest requisicao,
        CancellationToken ct = default)
        => _cadastro.ExecutarAsync(requisicao, ct);

    public Task<ResultadoMovel> AtualizarAsync(
        string id,
        AtualizarMovelRequest requisicao,
        CancellationToken ct = default)
        => _atualizacao.ExecutarAsync(id, requisicao, ct);

    public Task<IReadOnlyList<MovelDto>> ListarTodosAsync(CancellationToken ct = default)
        => _consulta.ExecutarAsync(ct);
}
