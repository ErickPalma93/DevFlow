using DevFlow.Application.Abstractions;
using DevFlow.Domain.Enums;
using DevFlow.Infrastructure.Persistence;

namespace DevFlow.Infrastructure.Services;

/// <summary>
/// Hoje o app tem um único usuário local (Admin), criado pelo seed.
/// Quando houver login, troque esta classe por uma que leia o usuário autenticado.
/// </summary>
public sealed class LocalCurrentUserService : ICurrentUserService
{
    public Guid UserId => SeedData.UsuarioLocalId;
    public string UserName => SeedData.UsuarioLocalNome;
    public UserRole Role => UserRole.Admin;
}
