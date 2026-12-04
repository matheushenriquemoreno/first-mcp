using EstoqueMoveis.Infrastructure.Configuracao;
using EstoqueMoveis.Infrastructure.InjecaoDependencia;
using EstoqueMoveis.Infrastructure.Servicos;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using ModelContextProtocol.AspNetCore;

namespace EstoqueMoveis.McpServer.Configs;

/// <summary>Modos de execução do executável: stdio (padrão) e HTTP.</summary>
internal static class ExecucaoServidorMcp
{
    /// <summary>Executa o servidor MCP sobre stdio, reservando stdout para o protocolo.</summary>
    public static async Task ExecutarStdioAsync(string[] argumentos)
    {
        var construtor = Host.CreateApplicationBuilder(new HostApplicationBuilderSettings
        {
            Args = argumentos,
            ContentRootPath = AppContext.BaseDirectory
        });

        // stdout é reservado às mensagens JSON-RPC do MCP. Todo log precisa ir para stderr,
        // caso contrário o cliente recebe lixo no meio do protocolo e desconecta.
        construtor.Logging.ClearProviders();
        construtor.Logging.AddConsole(opcoes => opcoes.LogToStandardErrorThreshold = LogLevel.Trace);

        construtor.Services.AddEstoqueMoveis(construtor.Configuration);
        construtor.Services.AddEstoqueMcp().WithStdioServerTransport();

        using var host = construtor.Build();

        var logger = host.Services.GetRequiredService<ILoggerFactory>()
            .CreateLogger("EstoqueMoveis.McpServer");

        RegistrarArmazenamento(construtor.Configuration, logger);

        await ExecutarInicializacaoAsync(host.Services, logger);

        await host.RunAsync();
    }

    /// <summary>Executa o servidor MCP sobre HTTP com o modo de sessão configurado.</summary>
    public static async Task ExecutarHttpAsync(string[] argumentos)
    {
        var construtor = WebApplication.CreateBuilder(new WebApplicationOptions
        {
            Args = argumentos,
            ContentRootPath = AppContext.BaseDirectory
        });

        construtor.Services.AddEstoqueMoveis(construtor.Configuration);

        // O modo híbrido mantém o padrão 2026-07-28 (stateless + MRTR) e ainda entrega
        // uma sessão completa para clientes antigos que usam o handshake initialize.
        // Nesses clientes o SDK consegue traduzir o InputRequiredException em
        // elicitation/create. Forçar Stateless (como antes) inutilizava esse caminho.
        var modoSessao = ResolverModoSessao(construtor.Configuration);
        construtor.Services.AddEstoqueMcp().WithHttpTransport(opcoes => opcoes.SessionMode = modoSessao);

        // O MCP Inspector (UI web) chama o servidor direto do navegador, de outra origem
        // (http://localhost:6274). Sem CORS o preflight OPTIONS falha e a UI mostra
        // "Failed to fetch". Liberamos apenas origens de loopback (localhost/127.0.0.1/::1),
        // que é o suficiente para o uso local. Em produção, troque por origens exatas.
        construtor.Services.AddCors(opcoes =>
        {
            opcoes.AddDefaultPolicy(politica =>
                politica
                    .SetIsOriginAllowed(origem =>
                        Uri.TryCreate(origem, UriKind.Absolute, out var uri) && uri.IsLoopback)
                    .AllowAnyHeader()
                    .AllowAnyMethod()
                    .WithExposedHeaders("Mcp-Session-Id"));
        });

        await using var aplicacao = construtor.Build();

        var (modoArmazenamento, _) = PoliticaArmazenamento.Resolver(aplicacao.Configuration);

        // Plataformas de hospedagem costumam definir PORT e esperar que o processo
        // escute em 0.0.0.0. A configuração Mcp:HttpUrl continua valendo no uso local.
        var url = aplicacao.Configuration["Mcp:HttpUrl"] ?? "http://localhost:6278";
        var portaPublicada = Environment.GetEnvironmentVariable("PORT");

        if (int.TryParse(portaPublicada, out var numeroPorta) && numeroPorta > 0)
        {
            url = $"http://0.0.0.0:{numeroPorta}";
        }

        aplicacao.Urls.Add(url);

        aplicacao.UseCors();
        aplicacao.MapMcp();

        // Endpoint simples para health check da hospedagem (não faz parte do protocolo MCP).
        aplicacao.MapGet("/health", () => Results.Ok(new
        {
            status = "ok",
            armazenamento = modoArmazenamento == ModoArmazenamento.Mongo ? "mongodb" : "memoria"
        }));

        RegistrarArmazenamento(aplicacao.Configuration, aplicacao.Logger);

        await ExecutarInicializacaoAsync(aplicacao.Services, aplicacao.Logger);

        aplicacao.Logger.LogInformation(
            "Servidor MCP HTTP escutando em {Url} (sessões: {ModoSessao})",
            url,
            modoSessao);

        await aplicacao.RunAsync();
    }

    private static async Task ExecutarInicializacaoAsync(IServiceProvider servicos, ILogger logger)
    {
        try
        {
            await servicos.GetRequiredService<InicializadorEstoque>().InicializarAsync();
        }
        catch (Exception ex)
        {
            // Mongo fora do ar não pode impedir o servidor MCP de subir: as tools responderão
            // com erro amigável e o cliente continua conectado.
            logger.LogError(
                ex,
                "Falha ao inicializar o estoque. O servidor continuará em execução sem dados iniciais.");
        }
    }

    private static void RegistrarArmazenamento(IConfiguration configuracao, ILogger logger)
    {
        var (modo, _) = PoliticaArmazenamento.Resolver(configuracao);

        if (modo == ModoArmazenamento.Mongo)
        {
            logger.LogInformation("Armazenamento configurado: MongoDB.");
            return;
        }

        logger.LogWarning(
            "Armazenamento configurado: memória (dados temporários, perdidos ao reiniciar). "
            + "Defina Estoque__Mongo__ConnectionString para usar o MongoDB.");
    }

    private static HttpServerSessionMode ResolverModoSessao(IConfiguration configuracao)
    {
        var valor = configuracao["Mcp:HttpSessionMode"];

        if (string.IsNullOrWhiteSpace(valor))
        {
            return HttpServerSessionMode.StatefulForInitializeClients;
        }

        if (Enum.TryParse<HttpServerSessionMode>(valor, ignoreCase: true, out var modo)
            && Enum.IsDefined(modo))
        {
            return modo;
        }

        throw new InvalidOperationException(
            $"Valor inválido para Mcp:HttpSessionMode: '{valor}'. "
            + "Use Stateless, Stateful ou StatefulForInitializeClients.");
    }

}
