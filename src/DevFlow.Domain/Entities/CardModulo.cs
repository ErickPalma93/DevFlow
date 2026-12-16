using DevFlow.Domain.Common;

namespace DevFlow.Domain.Entities;

/// <summary>Ligação N:N entre card e módulo.</summary>
public class CardModulo : EntityBase
{
    public Guid CardId { get; set; }
    public Guid ModuloId { get; set; }
    public Modulo? Modulo { get; set; }
}
