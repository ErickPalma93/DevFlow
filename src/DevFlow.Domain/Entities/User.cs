using DevFlow.Domain.Common;
using DevFlow.Domain.Enums;

namespace DevFlow.Domain.Entities;

/// <summary>
/// Usuário do sistema. Hoje existe só o usuário local (Admin), criado pelo seed.
/// </summary>
public class User : EntityBase
{
    public string Name { get; set; } = "";
    public string Email { get; set; } = "";
    public UserRole Role { get; set; } = UserRole.Member;
    public bool IsActive { get; set; } = true;
}
