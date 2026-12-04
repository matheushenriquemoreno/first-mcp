using EstoqueMoveis.Domain.Contratos;
using EstoqueMoveis.Application.Servicos;
using EstoqueMoveis.Infrastructure.Configuracao;
using EstoqueMoveis.Application.Contratos;
using EstoqueMoveis.Infrastructure.Persistencia;
using EstoqueMoveis.Infrastructure.Servicos;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using MongoDB.Driver;

namespace EstoqueMoveis.Infrastructure.InjecaoDependencia;

/// <summary>Extensões de registro das dependências da camada de serviços.</summary>
public static class ExtensoesInjecaoDependencia
{
    /// <summary>Registra opções, persistência, serviços e inicializador do estoque.</summary>
    public static IServiceCollection AddEstoqueMoveis(this IServiceCollection services, IConfiguration configuration)
    {
        services.Configure<MongoOpcoes>(configuration.GetSection(MongoOpcoes.Secao));
        services.Configure<EstoqueOpcoes>(configuration.GetSection(EstoqueOpcoes.Secao));

        var (modo, connectionString) = PoliticaArmazenamento.Resolver(configuration);

        if (modo == ModoArmazenamento.Mongo)
        {
            RegistrarMongo(services, connectionString!);
        }
        else
        {
            // Sem MongoDB configurado, o servidor sobe com dados em memória.
            // É o modo usado em hospedagem de teste: simples, porém efêmero.
            services.AddSingleton<IMovelRepositorio, MovelRepositorioMemoria>();
        }

        // O servidor MCP resolve as ferramentas a partir do provider raiz, o que quebra
        // dependências Scoped. Como estes serviços não guardam estado por requisição,
        // singleton é seguro e evita o erro de escopo na resolução das ferramentas.
        services.AddSingleton<IMovelService, MovelService>();
        services.AddSingleton<InicializadorEstoque>();

        return services;
    }

    private static void RegistrarMongo(IServiceCollection services, string connectionString)
    {
        MapeamentosMongo.Registrar();

        services.PostConfigure<MongoOpcoes>(opcoes => opcoes.ConnectionString = connectionString);

        services.AddSingleton<IMongoClient>(sp =>
        {
            var opcoes = sp.GetRequiredService<IOptions<MongoOpcoes>>().Value;
            var configuracoes = MongoClientSettings.FromConnectionString(opcoes.ConnectionString);
            var limite = TimeSpan.FromSeconds(Math.Max(1, opcoes.TempoLimiteSelecaoSegundos));

            // Falha rápida e previsível: sem isso o driver tenta por 30 segundos antes de
            // desistir, atrasando a inicialização do servidor MCP e as respostas de erro.
            configuracoes.ServerSelectionTimeout = limite;
            configuracoes.ConnectTimeout = limite;

            return new MongoClient(configuracoes);
        });

        services.AddSingleton<IMongoDatabase>(sp =>
        {
            var opcoes = sp.GetRequiredService<IOptions<MongoOpcoes>>().Value;
            return sp.GetRequiredService<IMongoClient>().GetDatabase(opcoes.Database);
        });

        services.AddSingleton<IMovelRepositorio, MovelRepositorioMongo>();
    }
}
