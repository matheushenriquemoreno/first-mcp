using EstoqueMoveis.Domain.Excecoes;

namespace EstoqueMoveis.Application.Excecoes;

/// <summary>Indica violação de uma regra de negócio do estoque de móveis.</summary>
public sealed class RegraNegocioException(string mensagem) : ExcecaoDominio(mensagem);
