using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using ModelContextProtocol.Server;

namespace EstoqueMoveis.McpServer.Configs;

/// <summary>Registro do servidor MCP e descoberta de tools, resources e prompts deste assembly.</summary>
public static class RegistroMcp
{
    /// <summary>Adiciona o servidor MCP com todos os tipos atribuídos deste assembly.</summary>
    public static IMcpServerBuilder AddEstoqueMcp(this IServiceCollection servicos)
    {
        var construtor = servicos.AddMcpServer()
            .WithToolsFromAssembly(typeof(RegistroMcp).Assembly)
            .WithResourcesFromAssembly(typeof(RegistroMcp).Assembly)
            .WithPromptsFromAssembly(typeof(RegistroMcp).Assembly);

        // PostConfigure roda depois que o assembly scanning preencheu ToolCollection,
        // então todos os schemas já existem quando são reescritos.
        servicos.AddOptions<McpServerOptions>()
            .PostConfigure(NormalizadorEsquemasMcp.Normalizar);

        return construtor;
    }
}
