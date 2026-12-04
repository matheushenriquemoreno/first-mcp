using System.Reflection;
using System.Text.Json;
using EstoqueMoveis.Domain.Entidades;
using EstoqueMoveis.Domain.Enums;
using EstoqueMoveis.Application.Contratos;
using Xunit;
using EstoqueMoveis.McpServer.Configs;

namespace EstoqueMoveis.McpServer.Tests;

public sealed class ContratoMcpTests
{
    [Fact]
    public void MovelResposta_serializa_propriedades_em_camelCase()
    {
        var resposta = CriarResposta();
        var json = JsonSerializer.Serialize(resposta, new JsonSerializerOptions(JsonSerializerDefaults.Web));
        using var documento = JsonDocument.Parse(json);

        AssertPropriedades(documento.RootElement,
            "id",
            "sku",
            "nome",
            "categoria",
            "material",
            "cor",
            "preco",
            "quantidadeEstoque",
            "estoqueMinimo",
            "ativo",
            "descricao",
            "dataCadastro",
            "dataAtualizacao");
    }

    [Fact]
    public void ResultadoMovelResposta_serializa_propriedades_em_camelCase()
    {
        var resposta = new ResultadoMovelResposta(true, "Sucesso", CriarResposta());
        var json = JsonSerializer.Serialize(resposta, new JsonSerializerOptions(JsonSerializerDefaults.Web));
        using var documento = JsonDocument.Parse(json);

        AssertPropriedades(documento.RootElement, "sucesso", "mensagem", "movel");
        Assert.True(documento.RootElement.GetProperty("movel").TryGetProperty("dataCadastro", out _));
        Assert.False(documento.RootElement.TryGetProperty("Sucesso", out _));
        Assert.False(documento.RootElement.TryGetProperty("Movel", out _));
    }

    [Fact]
    public void MapeadorRespostasMcp_mapeia_movel_para_resposta_sem_expor_entidade()
    {
        var movel = CriarMovel();
        var dto = MovelDto.De(movel);
        var resposta = MapearMovel(dto);

        Assert.NotSame(movel, resposta);
        Assert.NotSame(dto, resposta);
        Assert.IsNotType<Movel>(resposta);
        Assert.IsType<MovelResposta>(resposta);
        Assert.Equal(movel.Id, resposta.Id);
        Assert.Equal(movel.Sku, resposta.Sku);
    }

    [Fact]
    public void MapeadorRespostasMcp_mapeia_resultado_sem_reutilizar_entidade_de_dominio()
    {
        var movel = CriarMovel();
        var dto = MovelDto.De(movel);
        var resultado = new ResultadoMovel(true, "Sucesso", dto);
        var resposta = MapearResultado(resultado);

        Assert.NotSame(movel, resposta.Movel);
        Assert.NotSame(dto, resposta.Movel);
        Assert.IsType<MovelResposta>(resposta.Movel);
        Assert.IsNotType<Movel>(resposta.Movel);
        Assert.Equal(resultado.Sucesso, resposta.Sucesso);
        Assert.Equal(resultado.Mensagem, resposta.Mensagem);
    }

    [Fact]
    public void Assembly_Domain_nao_referencia_dependencias_de_infraestrutura()
    {
        var referencias = typeof(Movel).Assembly
            .GetReferencedAssemblies()
            .Select(assembly => assembly.Name)
            .Where(nome => nome is not null)
            .Select(nome => nome!)
            .ToArray();

        Assert.DoesNotContain(referencias, nome => nome.Equals("MongoDB.Driver", StringComparison.Ordinal));
        Assert.DoesNotContain(referencias, nome => nome.StartsWith("ModelContextProtocol", StringComparison.Ordinal));
        Assert.DoesNotContain(referencias, nome => nome.StartsWith("Microsoft.AspNetCore", StringComparison.Ordinal));
    }

    [Fact]
    public void Todos_os_records_de_src_sao_dtos_ou_contracts_de_entrada_saida()
    {
        var assemblies = new[]
        {
            typeof(Movel).Assembly,
            typeof(NovoMovelRequest).Assembly,
            typeof(MovelResposta).Assembly
        };

        var records = assemblies
            .SelectMany(assembly => assembly.GetTypes())
            .Where(EhRecord)
            .ToArray();

        Assert.Contains(records, tipo => tipo == typeof(NovoMovelRequest));
        Assert.Contains(records, tipo => tipo == typeof(AtualizarMovelRequest));
        Assert.Contains(records, tipo => tipo == typeof(MovelDto));
        Assert.Contains(records, tipo => tipo == typeof(ResultadoMovel));
        Assert.Contains(records, tipo => tipo == typeof(MovelResposta));
        Assert.Contains(records, tipo => tipo == typeof(ResultadoMovelResposta));

        Assert.All(records, tipo =>
        {
            var ehContratoDeEntradaSaida =
                tipo.Namespace == "EstoqueMoveis.Application.Contratos"
                || tipo.Namespace == "EstoqueMoveis.McpServer.Configs"
                    && tipo.Name.EndsWith("Resposta", StringComparison.Ordinal);

            Assert.True(ehContratoDeEntradaSaida, $"{tipo.FullName} não é DTO/contract de entrada ou saída.");
        });
    }

    private static MovelResposta CriarResposta()
        => new(
            "id-1",
            "SKU-001",
            "Mesa lateral",
            CategoriaMovel.Mesa,
            MaterialMovel.Madeira,
            "Natural",
            199.90m,
            5,
            1,
            true,
            "Descrição",
            DateTime.UnixEpoch,
            DateTime.UnixEpoch.AddHours(1));

    private static Movel CriarMovel()
    {
        var movel = Movel.Criar(
            "SKU-001",
            "Mesa lateral",
            CategoriaMovel.Mesa,
            MaterialMovel.Madeira,
            "Natural",
            199.90m,
            5,
            1,
            "Descrição",
            DateTime.UnixEpoch);

        movel.AtribuirIdentificador("id-1");
        return movel;
    }

    private static MovelResposta MapearMovel(MovelDto movel)
        => (MovelResposta)InvocarMapeamento(typeof(MovelDto), movel);

    private static ResultadoMovelResposta MapearResultado(ResultadoMovel resultado)
        => (ResultadoMovelResposta)InvocarMapeamento(typeof(ResultadoMovel), resultado);

    private static object InvocarMapeamento(Type tipoEntrada, object entrada)
    {
        var tipoRespostas = typeof(MovelResposta).Assembly.GetType(
            "EstoqueMoveis.McpServer.Configs.MapeadorRespostasMcp",
            throwOnError: true)!;
        var metodo = tipoRespostas
            .GetMethods(BindingFlags.Static | BindingFlags.NonPublic | BindingFlags.Public)
            .Single(metodo =>
                metodo.Name == "Mapear"
                && metodo.GetParameters() is [{ ParameterType: var parametro }]
                && parametro == tipoEntrada);

        return metodo.Invoke(null, new[] { entrada })!;
    }

    private static bool EhRecord(Type tipo)
        => tipo.GetMethod(
            "<Clone>$",
            BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public) is not null;

    private static void AssertPropriedades(JsonElement elemento, params string[] propriedades)
    {
        foreach (var propriedade in propriedades)
        {
            Assert.True(
                elemento.TryGetProperty(propriedade, out _),
                $"A propriedade JSON '{propriedade}' não foi encontrada.");
        }

        Assert.DoesNotContain(
            elemento.EnumerateObject().Select(propriedade => propriedade.Name),
            propriedade => propriedade is "Sucesso" or "Mensagem" or "Movel");
    }
}
