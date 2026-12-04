namespace EstoqueMoveis.Domain.Excecoes;

/// <summary>Indica que uma operação violou uma regra do domínio.</summary>
public class ExcecaoDominio(string mensagem) : Exception(mensagem);
