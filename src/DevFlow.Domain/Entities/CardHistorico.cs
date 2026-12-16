using DevFlow.Domain.Common;
using DevFlow.Domain.Enums;

namespace DevFlow.Domain.Entities;

/// <summary>Cada entrada registra quando o card entrou numa etapa.</summary>
public class CardHistorico : EntityBase
{
    public Guid CardId { get; set; }
    public Etapa Etapa { get; set; }

    /// <summary>UTC.</summary>
    public DateTime EntrouEm { get; set; }
}
