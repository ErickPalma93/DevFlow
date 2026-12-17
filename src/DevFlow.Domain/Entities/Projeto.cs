using DevFlow.Domain.Common;

namespace DevFlow.Domain.Entities;

/// <summary>Tabela configurável (no futuro, gerenciada por um admin).</summary>
public class Projeto : EntityBase
{
    public string Nome { get; set; } = "";
    public int Ordem { get; set; }
    public bool IsActive { get; set; } = true;
}
