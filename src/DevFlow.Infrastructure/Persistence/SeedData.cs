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

    public static readonly IReadOnlyList<string> Projetos =
    [
        "WR.Cadastro", "WR.Frota", "WR.Faturamento", "WR.Fiscal", "Datapar.WR",
        "Portal (Front)", "Portal (API)", "Workflow (Front)", "Workflow (API)", "WR Front",
        "Agendador Service", "Novo Agendador", "Outros",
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

        // Cria os projetos que faltarem (pelo nome) e mantém a ordem da lista acima.
        // Projetos criados à mão no futuro (por um admin) não são mexidos.
        var existentes = await db.Projetos.IgnoreQueryFilters().ToListAsync(ct);
        for (var i = 0; i < Projetos.Count; i++)
        {
            var nome = Projetos[i];
            var projeto = existentes.FirstOrDefault(p => string.Equals(p.Nome, nome, StringComparison.OrdinalIgnoreCase));
            if (projeto is null)
            {
                // "modulo:" no id mantém os mesmos ids da versão em que projetos se chamavam módulos.
                db.Projetos.Add(new Projeto { Id = IdDoNome("modulo:" + nome), Nome = nome, Ordem = i + 1 });
            }
            else if (projeto.Ordem != i + 1)
            {
                projeto.Ordem = i + 1;
            }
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
