namespace DevFlow.Domain.Common;

/// <summary>
/// Base de todas as entidades. Os campos já deixam o app pronto para sincronizar
/// com a nuvem e ter vários usuários no futuro.
/// </summary>
public abstract class EntityBase
{
    /// <summary>Gerado no próprio cliente para facilitar a sincronização.</summary>
    public Guid Id { get; set; } = Guid.NewGuid();

    /// <summary>Sempre em UTC.</summary>
    public DateTime CreatedAt { get; set; }

    /// <summary>Sempre em UTC.</summary>
    public DateTime UpdatedAt { get; set; }

    public Guid? CreatedByUserId { get; set; }
    public Guid? UpdatedByUserId { get; set; }

    /// <summary>Exclusão lógica: o registro nunca some do banco.</summary>
    public bool IsDeleted { get; set; }

    /// <summary>Token de concorrência: muda a cada gravação.</summary>
    public Guid RowVersion { get; set; } = Guid.NewGuid();
}
