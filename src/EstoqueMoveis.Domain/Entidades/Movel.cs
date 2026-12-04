using System.Text.RegularExpressions;
using EstoqueMoveis.Domain.Enums;
using EstoqueMoveis.Domain.Excecoes;

namespace EstoqueMoveis.Domain.Entidades;

/// <summary>
/// Representa um móvel no estoque.
/// POCO puro: nenhum atributo ou tipo de persistência pertence ao Domain.
/// </summary>
public sealed class Movel
{
    /// <summary>Identificador do documento, representado como string de um ObjectId.</summary>
    public string Id { get; private set; } = string.Empty;

    public string Sku { get; private set; } = string.Empty;

    public string Nome { get; private set; } = string.Empty;

    public CategoriaMovel Categoria { get; private set; }

    public MaterialMovel Material { get; private set; }

    public string Cor { get; private set; } = string.Empty;

    public decimal Preco { get; private set; }

    public int QuantidadeEstoque { get; private set; }

    public int EstoqueMinimo { get; private set; }

    public bool Ativo { get; private set; } = true;

    public string? Descricao { get; private set; }

    public DateTime DataCadastro { get; private set; }

    public DateTime DataAtualizacao { get; private set; }

    private Movel()
    {
    }

    /// <summary>Cria um móvel aplicando as invariantes do domínio.</summary>
    public static Movel Criar(
        string sku,
        string nome,
        CategoriaMovel categoria,
        MaterialMovel material,
        string cor,
        decimal preco,
        int quantidadeEstoque,
        int estoqueMinimo,
        string? descricao,
        DateTime agora)
    {
        var movel = new Movel
        {
            Sku = ValidarSku(sku),
            Nome = ValidarNome(nome),
            Categoria = categoria,
            Material = material,
            Cor = ValidarCor(cor),
            Preco = ValidarPreco(preco),
            QuantidadeEstoque = ValidarQuantidade(quantidadeEstoque),
            EstoqueMinimo = ValidarQuantidadeMinima(estoqueMinimo),
            Descricao = NormalizarDescricao(descricao),
            Ativo = true,
            DataCadastro = agora,
            DataAtualizacao = agora
        };

        return movel;
    }

    /// <summary>
    /// Reconstitui um móvel persistido. Este método não aplica regras de entrada,
    /// pois os dados já foram validados antes de serem persistidos.
    /// </summary>
    public static Movel Reidratar(
        string id,
        string sku,
        string nome,
        CategoriaMovel categoria,
        MaterialMovel material,
        string cor,
        decimal preco,
        int quantidadeEstoque,
        int estoqueMinimo,
        bool ativo,
        string? descricao,
        DateTime dataCadastro,
        DateTime dataAtualizacao)
        => new()
        {
            Id = id,
            Sku = sku,
            Nome = nome,
            Categoria = categoria,
            Material = material,
            Cor = cor,
            Preco = preco,
            QuantidadeEstoque = quantidadeEstoque,
            EstoqueMinimo = estoqueMinimo,
            Ativo = ativo,
            Descricao = descricao,
            DataCadastro = dataCadastro,
            DataAtualizacao = dataAtualizacao
        };

    /// <summary>Aplica uma atualização parcial preservando as invariantes do domínio.</summary>
    public void Atualizar(
        string? nome,
        CategoriaMovel? categoria,
        MaterialMovel? material,
        string? cor,
        decimal? preco,
        int? quantidadeEstoque,
        int? estoqueMinimo,
        bool? ativo,
        string? descricao,
        string? sku,
        DateTime agora)
    {
        if (nome is not null)
        {
            Nome = ValidarNome(nome);
        }

        if (categoria is not null)
        {
            Categoria = categoria.Value;
        }

        if (material is not null)
        {
            Material = material.Value;
        }

        if (cor is not null)
        {
            Cor = ValidarCor(cor);
        }

        if (preco is not null)
        {
            Preco = ValidarPreco(preco.Value);
        }

        if (quantidadeEstoque is not null)
        {
            QuantidadeEstoque = ValidarQuantidade(quantidadeEstoque.Value);
        }

        if (estoqueMinimo is not null)
        {
            EstoqueMinimo = ValidarQuantidadeMinima(estoqueMinimo.Value);
        }

        if (ativo is not null)
        {
            Ativo = ativo.Value;
        }

        if (descricao is not null)
        {
            Descricao = NormalizarDescricao(descricao);
        }

        if (sku is not null)
        {
            Sku = ValidarSku(sku);
        }

        DataAtualizacao = agora;
    }

    /// <summary>Atribui o identificador gerado pelo mecanismo de persistência.</summary>
    public void AtribuirIdentificador(string id)
    {
        if (string.IsNullOrWhiteSpace(id))
        {
            throw new ArgumentException("O identificador do móvel é obrigatório.", nameof(id));
        }

        if (!string.IsNullOrWhiteSpace(Id) && !string.Equals(Id, id, StringComparison.Ordinal))
        {
            throw new InvalidOperationException("O identificador do móvel não pode ser alterado.");
        }

        Id = id;
    }

    private static string ValidarNome(string? nome)
    {
        var valor = nome?.Trim() ?? string.Empty;

        if (valor.Length == 0)
        {
            throw new ExcecaoDominio("O nome é obrigatório.");
        }

        if (valor.Length is < 3 or > 120)
        {
            throw new ExcecaoDominio("O nome deve ter entre 3 e 120 caracteres.");
        }

        return valor;
    }

    private static string ValidarCor(string? cor)
    {
        var valor = cor?.Trim() ?? string.Empty;

        if (valor.Length == 0)
        {
            throw new ExcecaoDominio("A cor é obrigatória.");
        }

        if (valor.Length > 40)
        {
            throw new ExcecaoDominio("A cor deve ter no máximo 40 caracteres.");
        }

        return valor;
    }

    private static decimal ValidarPreco(decimal preco)
    {
        if (preco <= 0)
        {
            throw new ExcecaoDominio("O preço deve ser maior que zero.");
        }

        return preco;
    }

    private static int ValidarQuantidade(int quantidade)
    {
        if (quantidade < 0)
        {
            throw new ExcecaoDominio("A quantidade em estoque não pode ser negativa.");
        }

        return quantidade;
    }

    private static int ValidarQuantidadeMinima(int quantidade)
    {
        if (quantidade < 0)
        {
            throw new ExcecaoDominio("O estoque mínimo não pode ser negativo.");
        }

        return quantidade;
    }

    private static string? NormalizarDescricao(string? descricao)
    {
        var valor = descricao?.Trim();

        if (string.IsNullOrEmpty(valor))
        {
            return null;
        }

        if (valor.Length > 500)
        {
            throw new ExcecaoDominio("A descrição deve ter no máximo 500 caracteres.");
        }

        return valor;
    }

    private static string ValidarSku(string sku)
    {
        var valor = sku.Trim().ToUpperInvariant();

        if (!Regex.IsMatch(valor, "^[A-Z0-9-]{3,24}$", RegexOptions.CultureInvariant))
        {
            throw new ExcecaoDominio(
                "O SKU deve ter entre 3 e 24 caracteres, usando apenas letras maiúsculas, números e hífen.");
        }

        return valor;
    }
}
