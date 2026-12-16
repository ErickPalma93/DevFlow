using DevFlow.Domain.Common;

namespace DevFlow.Domain.Entities;

/// <summary>Empresa do chamado. É criada sozinha quando um nome novo é digitado no card.</summary>
public class Empresa : EntityBase
{
    public string Nome { get; set; } = "";
}
