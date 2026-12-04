using EstoqueMoveis.Application.Excecoes;
using ModelContextProtocol;
using MongoDB.Driver;

namespace EstoqueMoveis.McpServer.Configs;

/// <summary>Traduz falhas de infraestrutura e de negócio para erros MCP.</summary>
internal static class TradutorExcecoesMcp
{
    private const string MensagemBancoIndisponivel =
        "Não foi possível acessar o banco de dados. Verifique se o MongoDB está em execução.";

    public static async Task<T> ExecutarAsync<T>(
        Func<Task<T>> operacao,
        bool traduzirRegraNegocio = false)
    {
        try
        {
            return await operacao();
        }
        catch (RegraNegocioException ex) when (traduzirRegraNegocio)
        {
            throw new McpException(ex.Message);
        }
        catch (MongoException)
        {
            throw new McpException(MensagemBancoIndisponivel);
        }
        catch (TimeoutException)
        {
            throw new McpException(MensagemBancoIndisponivel);
        }
    }
}
