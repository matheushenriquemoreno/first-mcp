using EstoqueMoveis.Domain.Entidades;
using EstoqueMoveis.Domain.Enums;
using EstoqueMoveis.Application.Contratos;
using EstoqueMoveis.Application.Excecoes;
using EstoqueMoveis.Application.Servicos;
using EstoqueMoveis.Application.Tests.Fakes;
using Xunit;

namespace EstoqueMoveis.Application.Tests.Servicos;

public sealed class MovelServiceTests
{
    [Fact]
    public async Task Cadastro_normaliza_dados_antes_de_persistir()
    {
        var repositorio = new FakeMovelRepositorio();
        var servico = new MovelService(repositorio);
        var requisicao = new NovoMovelRequest(
            "  Mesa de jantar  ",
            CategoriaMovel.Mesa,
            MaterialMovel.Madeira,
            "  Carvalho  ",
            1299.90m,
            4,
            1,
            "  Mesa para seis lugares  ",
            " mesa-001 ");

        var resultado = await servico.AdicionarAsync(requisicao);

        Assert.True(resultado.Sucesso);
        Assert.NotNull(resultado.Movel);
        Assert.Equal("MESA-001", resultado.Movel.Sku);
        Assert.Equal("Mesa de jantar", resultado.Movel.Nome);
        Assert.Equal("Carvalho", resultado.Movel.Cor);
        Assert.Equal("Mesa para seis lugares", resultado.Movel.Descricao);
        Assert.Single(repositorio.Moveis);
    }

    [Fact]
    public async Task Cadastro_rejeita_sku_duplicado_no_repositorio_fake()
    {
        var repositorio = new FakeMovelRepositorio();
        await repositorio.AdicionarAsync(CriarMovel("SKU-EXISTENTE"));
        var servico = new MovelService(repositorio);
        var requisicao = new NovoMovelRequest(
            "Novo móvel",
            CategoriaMovel.Mesa,
            MaterialMovel.Madeira,
            "Natural",
            100,
            1,
            0,
            null,
            " sku-existente ");

        var acao = () => servico.AdicionarAsync(requisicao);

        var excecao = await Assert.ThrowsAsync<RegraNegocioException>(acao);
        Assert.Contains("SKU informado", excecao.Message);
        Assert.Single(repositorio.Moveis);
    }

    [Fact]
    public async Task Atualizacao_parcial_preserva_campos_omitidos()
    {
        var repositorio = new FakeMovelRepositorio();
        var original = CriarMovel("SKU-ORIGINAL");
        await repositorio.AdicionarAsync(original);
        var dataCadastro = original.DataCadastro;
        var servico = new MovelService(repositorio);
        var requisicao = new AtualizarMovelRequest(
            Nome: "Nome alterado",
            Categoria: null,
            Material: null,
            Cor: null,
            Preco: 349.90m,
            QuantidadeEstoque: null,
            EstoqueMinimo: null,
            Ativo: null,
            Descricao: null,
            Sku: null);

        var resultado = await servico.AtualizarAsync(original.Id, requisicao);

        Assert.True(resultado.Sucesso);
        Assert.NotNull(resultado.Movel);
        Assert.Equal("Nome alterado", resultado.Movel.Nome);
        Assert.Equal(349.90m, resultado.Movel.Preco);
        Assert.Equal("SKU-ORIGINAL", resultado.Movel.Sku);
        Assert.Equal(CategoriaMovel.Mesa, resultado.Movel.Categoria);
        Assert.Equal(MaterialMovel.Madeira, resultado.Movel.Material);
        Assert.Equal("Natural", resultado.Movel.Cor);
        Assert.Equal(5, resultado.Movel.QuantidadeEstoque);
        Assert.Equal(1, resultado.Movel.EstoqueMinimo);
        Assert.True(resultado.Movel.Ativo);
        Assert.Equal("Descrição original", resultado.Movel.Descricao);
        Assert.Equal(dataCadastro, resultado.Movel.DataCadastro);
        Assert.True(resultado.Movel.DataAtualizacao > dataCadastro);
    }

    private static Movel CriarMovel(string sku)
    {
        var movel = Movel.Criar(
            sku,
            "Móvel original",
            CategoriaMovel.Mesa,
            MaterialMovel.Madeira,
            "Natural",
            199.90m,
            5,
            1,
            "Descrição original",
            DateTime.UtcNow.AddMinutes(-1));

        return movel;
    }
}
