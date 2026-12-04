using Microsoft.Extensions.Configuration;

namespace EstoqueMoveis.Infrastructure.Configuracao;

/// <summary>Armazenamento efetivamente selecionado para a execução atual.</summary>
public enum ModoArmazenamento
{
    Memoria,
    Mongo
}

/// <summary>
/// Decide entre MongoDB e memória a partir da configuração e das variáveis de ambiente.
/// A ausência de connection string significa rodar com o repositório em memória.
/// </summary>
public static class PoliticaArmazenamento
{
    public const string ChaveModo = "Estoque:Persistencia:Modo";

    // Nomes comuns em plataformas de hospedagem. A chave oficial continua sendo
    // Estoque:Mongo:ConnectionString (env: Estoque__Mongo__ConnectionString).
    private static readonly string[] VariaveisDeAmbienteDeConexao =
    [
        "MONGO_CONNECTION_STRING",
        "MONGODB_URI"
    ];

    /// <summary>Resolve o modo efetivo e a connection string (nula quando o modo é memória).</summary>
    public static (ModoArmazenamento Modo, string? ConnectionString) Resolver(IConfiguration configuracao)
    {
        var modoConfigurado = Enum.TryParse<ModoPersistencia>(
            configuracao[ChaveModo],
            ignoreCase: true,
            out var modo)
            ? modo
            : ModoPersistencia.Auto;

        var connectionString = ObterConnectionString(configuracao);

        return modoConfigurado switch
        {
            ModoPersistencia.Memoria => (ModoArmazenamento.Memoria, null),

            ModoPersistencia.Mongo when string.IsNullOrWhiteSpace(connectionString) =>
                throw new InvalidOperationException(
                    "Estoque:Persistencia:Modo está definido como 'Mongo', mas nenhuma connection string foi informada. "
                    + "Defina Estoque__Mongo__ConnectionString, MONGO_CONNECTION_STRING ou MONGODB_URI."),

            ModoPersistencia.Mongo => (ModoArmazenamento.Mongo, connectionString),

            _ => string.IsNullOrWhiteSpace(connectionString)
                ? (ModoArmazenamento.Memoria, null)
                : (ModoArmazenamento.Mongo, connectionString)
        };
    }

    private static string? ObterConnectionString(IConfiguration configuracao)
    {
        var valor = configuracao[$"{MongoOpcoes.Secao}:ConnectionString"];

        if (!string.IsNullOrWhiteSpace(valor))
        {
            return valor.Trim();
        }

        foreach (var variavel in VariaveisDeAmbienteDeConexao)
        {
            valor = configuracao[variavel];

            if (!string.IsNullOrWhiteSpace(valor))
            {
                return valor.Trim();
            }
        }

        return null;
    }
}
