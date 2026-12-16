using DevFlow.Domain.Enums;

namespace DevFlow.Application.Abstractions;

/// <summary>
/// Usuário logado. Hoje devolve sempre o usuário local (Admin).
/// No futuro, virá do login (token da API / provedor de identidade).
/// </summary>
public interface ICurrentUserService
{
    Guid UserId { get; }
    string UserName { get; }
    UserRole Role { get; }
    bool IsAdmin => Role == UserRole.Admin;
}
