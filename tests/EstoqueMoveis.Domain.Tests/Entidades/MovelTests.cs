using EstoqueMoveis.Domain.Entidades;
using EstoqueMoveis.Domain.Enums;
using EstoqueMoveis.Domain.Excecoes;
using Xunit;

namespace EstoqueMoveis.Domain.Tests.Entidades;

public sealed class MovelTests
{
    [Theory]
    [InlineData("")]
    [InlineData("  ")]
    [InlineData("AB")]
    public void Criar_rejeita_nome_invalido(string nome)
    {
        var acao = () => CriarMovel(nome: nome);

        Assert.Throws<ExcecaoDominio>(acao);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-0.01)]
    public void Criar_rejeita_preco_invalido(decimal preco)
    {
        var acao = () => CriarMovel(preco: preco);

        Assert.Throws<ExcecaoDominio>(acao);
    }

    [Theory]
    [InlineData(-1)]
    [InlineData(-100)]
    public void Criar_rejeita_quantidade_invalida(int quantidade)
    {
        var acao = () => CriarMovel(quantidadeEstoque: quantidade);

        Assert.Throws<ExcecaoDominio>(acao);
    }

    [Theory]
    [InlineData("AB")]
    [InlineData("SKU inválido")]
    [InlineData("SKU_01")]
    public void Criar_rejeita_sku_invalido(string sku)
    {
        var acao = () => CriarMovel(sku: sku);

        Assert.Throws<ExcecaoDominio>(acao);
    }

    [Fact]
    public void Criar_normaliza_sku_e_campos_textuais()
    {
        var movel = CriarMovel(
            sku: " sku-001 ",
            nome: "  Mesa lateral  ",
            cor: "  Carvalho  ",
            descricao: "  Móvel auxiliar  ");

        Assert.Equal("SKU-001", movel.Sku);
        Assert.Equal("Mesa lateral", movel.Nome);
        Assert.Equal("Carvalho", movel.Cor);
        Assert.Equal("Móvel auxiliar", movel.Descricao);
    }

    [Fact]
    public void Atualizar_aplica_patch_e_atualiza_data()
    {
        var dataCadastro = new DateTime(2026, 12, 1, 10, 0, 0, DateTimeKind.Utc);
        var dataAtualizacao = new DateTime(2026, 12, 4, 15, 30, 0, DateTimeKind.Utc);
        var movel = CriarMovel(agora: dataCadastro);

        movel.Atualizar(
            nome: "  Estante atualizada ",
            categoria: CategoriaMovel.Estante,
            material: MaterialMovel.Metal,
            cor: "  Preta ",
            preco: 899.90m,
            quantidadeEstoque: 12,
            estoqueMinimo: 3,
            ativo: false,
            descricao: "  Nova descrição ",
            sku: " est-002 ",
            agora: dataAtualizacao);

        Assert.Equal("Estante atualizada", movel.Nome);
        Assert.Equal(CategoriaMovel.Estante, movel.Categoria);
        Assert.Equal(MaterialMovel.Metal, movel.Material);
        Assert.Equal("Preta", movel.Cor);
        Assert.Equal(899.90m, movel.Preco);
        Assert.Equal(12, movel.QuantidadeEstoque);
        Assert.Equal(3, movel.EstoqueMinimo);
        Assert.False(movel.Ativo);
        Assert.Equal("Nova descrição", movel.Descricao);
        Assert.Equal("EST-002", movel.Sku);
        Assert.Equal(dataCadastro, movel.DataCadastro);
        Assert.Equal(dataAtualizacao, movel.DataAtualizacao);
    }

    private static Movel CriarMovel(
        string sku = "SKU-001",
        string nome = "Mesa lateral",
        CategoriaMovel categoria = CategoriaMovel.Mesa,
        MaterialMovel material = MaterialMovel.Madeira,
        string cor = "Natural",
        decimal preco = 199.90m,
        int quantidadeEstoque = 5,
        int estoqueMinimo = 1,
        string? descricao = null,
        DateTime? agora = null)
        => Movel.Criar(
            sku,
            nome,
            categoria,
            material,
            cor,
            preco,
            quantidadeEstoque,
            estoqueMinimo,
            descricao,
            agora ?? new DateTime(2026, 12, 1, 10, 0, 0, DateTimeKind.Utc));
}
