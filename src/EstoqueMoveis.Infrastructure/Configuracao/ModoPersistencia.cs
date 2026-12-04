namespace EstoqueMoveis.Infrastructure.Configuracao;

/// <summary>Modo de persistência configurado em <c>Estoque:Persistencia:Modo</c>.</summary>
public enum ModoPersistencia
{
    /// <summary>Usa MongoDB quando houver connection string; caso contrário, memória.</summary>
    Auto,

    /// <summary>Força o repositório em memória, mesmo com connection string configurada.</summary>
    Memoria,

    /// <summary>Força o MongoDB e falha se nenhuma connection string for informada.</summary>
    Mongo
}
