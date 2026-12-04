namespace EstoqueMoveis.Application.Contratos;

/// <summary>Resultado de uma operação de escrita sobre móveis.</summary>
public sealed record ResultadoMovel(bool Sucesso, string Mensagem, MovelDto? Movel);
