namespace EstoqueMoveis.Infrastructure.Configuracao;

/// <summary>Configurações de conexão e nomes usados no MongoDB.</summary>
public sealed class MongoOpcoes
{
    public const string Secao = "Estoque:Mongo";

    /// <summary>
    /// Conexão com o MongoDB. Vazia por padrão: sem connection string o servidor
    /// usa o repositório em memória (modo de teste/hospedagem).
    /// </summary>
    public string ConnectionString { get; set; } = string.Empty;

    public string Database { get; set; } = "estoque_moveis";

    public string Collection { get; set; } = "moveis";

    /// <summary>
    /// Tempo máximo, em segundos, para o driver encontrar um servidor disponível.
    /// Mantém a falha rápida e evita travar a inicialização do servidor MCP quando o Mongo está fora.
    /// </summary>
    public int TempoLimiteSelecaoSegundos { get; set; } = 5;
}
