using DevFlow.Domain.Common;

namespace DevFlow.Domain.Entities;

/// <summary>Ligação N:N entre card e projeto.</summary>
public class CardProjeto : EntityBase
{
    public Guid CardId { get; set; }
    public Guid ProjetoId { get; set; }
    public Projeto? Projeto { get; set; }
}
