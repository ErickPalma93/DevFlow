using System.Security.Cryptography;
using System.Text;
using DevFlow.Domain.Entities;
using DevFlow.Domain.Enums;
using Microsoft.EntityFrameworkCore;

namespace DevFlow.Infrastructure.Persistence;

/// <summary>Dados iniciais. Roda toda vez que o app abre, mas só grava o que estiver faltando.</summary>
public static class SeedData
{
    /// <summary>Id fixo do usuário local, para os dados continuarem dele em qualquer reinstalação.</summary>
    public static readonly Guid UsuarioLocalId = Guid.Parse("de5f1000-0000-4000-8000-000000000001");
    public const string UsuarioLocalNome = "Usuário local";

    public static readonly IReadOnlyList<string> Modulos =
    [
        "WR.Cadastro", "WR.Frota", "WR.Faturamento", "WR.Fiscal", "Datapar.WR",
        "Portal (Front)", "Portal (API)", "Workflow (Front)", "Workflow (API)", "WR Front", "Outros",
    ];

    public static async Task AplicarAsync(DevFlowDbContext db, CancellationToken ct = default)
    {
        if (!await db.Users.IgnoreQueryFilters().AnyAsync(u => u.Id == UsuarioLocalId, ct))
        {
            db.Users.Add(new User
            {
                Id = UsuarioLocalId,
                Name = UsuarioLocalNome,
                Email = "local@devflow",
                Role = UserRole.Admin,
                IsActive = true,
            });
        }

        if (!await db.Modulos.IgnoreQueryFilters().AnyAsync(ct))
        {
            for (var i = 0; i < Modulos.Count; i++)
                db.Modulos.Add(new Modulo { Id = IdDoNome("modulo:" + Modulos[i]), Nome = Modulos[i], Ordem = i + 1 });
        }

        await db.SaveChangesAsync(ct);
    }

    /// <summary>Guid sempre igual para o mesmo nome (ajuda a sincronizar com a nuvem no futuro).</summary>
    public static Guid IdDoNome(string nome)
    {
        var hash = MD5.HashData(Encoding.UTF8.GetBytes(nome));
        hash[6] = (byte)((hash[6] & 0x0F) | 0x30); // versão 3 (baseado em nome)
        hash[8] = (byte)((hash[8] & 0x3F) | 0x80);
        return new Guid(hash);
    }
}
