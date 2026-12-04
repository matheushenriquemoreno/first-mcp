namespace EstoqueMoveis.Infrastructure.Configuracao;

/// <summary>Configurações gerais do domínio de estoque.</summary>
public sealed class EstoqueOpcoes
{
    public const string Secao = "Estoque";

    /// <summary>Indica se a semente de dados deve rodar automaticamente na inicialização.</summary>
    public bool SementeAutomatica { get; set; } = true;
}
