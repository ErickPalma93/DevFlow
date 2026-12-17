using DevFlow.Domain.Enums;
using DevFlow.Infrastructure.Persistence;
using DevFlow.Infrastructure.Services;
using DevFlow.Tests.Support;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;

namespace DevFlow.Tests.Infrastructure;

/// <summary>Um banco criado na primeira versão do app é atualizado sem perder dados.</summary>
public class MigracaoTests
{
    [Fact]
    public async Task Banco_da_versao_1_vira_projetos_e_origem_sem_perder_dados()
    {
        await using var conexao = new SqliteConnection("Data Source=:memory:");
        await conexao.OpenAsync();
        var opcoes = new DbContextOptionsBuilder<DevFlowDbContext>().UseSqlite(conexao).Options;
        await using var db = new DevFlowDbContext(opcoes, new FakeClock(Cenario.Agora), new LocalCurrentUserService());
        var migrator = db.GetService<IMigrator>();

        // Banco como a versão 1 deixava: módulos e "TeveChamado".
        await migrator.MigrateAsync("20261216204131_Inicial");
        var dono = G(SeedData.UsuarioLocalId);
        var modulo = G(SeedData.IdDoNome("modulo:WR.Frota"));
        var empresa = G(Guid.NewGuid());
        var comChamado = Guid.NewGuid();
        var semChamado = Guid.NewGuid();
        const string Base = "'2026-12-02 12:00:00', '2026-12-02 12:00:00', 0";
        // Só ids gerados aqui mesmo entram no SQL.
        var sql = $"""
            INSERT INTO Users (Id, Name, Email, Role, IsActive, CreatedAt, UpdatedAt, IsDeleted, RowVersion)
                VALUES ('{dono}', 'Usuário local', 'local@devflow', 'Admin', 1, {Base}, '{G(Guid.NewGuid())}');
            INSERT INTO Modulos (Id, Nome, Ordem, IsActive, CreatedAt, UpdatedAt, IsDeleted, RowVersion)
                VALUES ('{modulo}', 'WR.Frota', 2, 1, {Base}, '{G(Guid.NewGuid())}');
            INSERT INTO Empresas (Id, Nome, CreatedAt, UpdatedAt, IsDeleted, RowVersion)
                VALUES ('{empresa}', 'LogBR', {Base}, '{G(Guid.NewGuid())}');
            INSERT INTO Cards (Id, Titulo, Etapa, Tipo, TeveChamado, NumeroChamado, EmpresaId, OwnerUserId, CreatedAt, UpdatedAt, IsDeleted, RowVersion)
                VALUES ('{G(comChamado)}', 'Com chamado', 'EmDesenvolvimento', 'Correcao', 1, '47001', '{empresa}', '{dono}', {Base}, '{G(Guid.NewGuid())}');
            INSERT INTO Cards (Id, Titulo, Etapa, Tipo, TeveChamado, OwnerUserId, CreatedAt, UpdatedAt, IsDeleted, RowVersion)
                VALUES ('{G(semChamado)}', 'Sem chamado', 'EmEspera', 'NovoDesenvolvimento', 0, '{dono}', {Base}, '{G(Guid.NewGuid())}');
            INSERT INTO CardModulos (Id, CardId, ModuloId, CreatedAt, UpdatedAt, IsDeleted, RowVersion)
                VALUES ('{G(Guid.NewGuid())}', '{G(comChamado)}', '{modulo}', {Base}, '{G(Guid.NewGuid())}');
            """;
        await db.Database.ExecuteSqlRawAsync(sql);

        await migrator.MigrateAsync();
        await SeedData.AplicarAsync(db);

        var com = await db.Cards.Include(c => c.Projetos).ThenInclude(p => p.Projeto).Include(c => c.Empresa)
            .SingleAsync(c => c.Id == comChamado);
        Assert.Equal(OrigemCard.Chamado, com.Origem);
        Assert.Equal("47001", com.NumeroChamado);
        Assert.Equal("LogBR", com.Empresa!.Nome);
        Assert.False(com.Atual);
        Assert.Equal(["WR.Frota"], com.Projetos.Select(p => p.Projeto!.Nome));

        var sem = await db.Cards.SingleAsync(c => c.Id == semChamado);
        Assert.Equal(OrigemCard.Nenhuma, sem.Origem);

        // Os projetos novos entram sem duplicar o que já existia.
        Assert.Equal(SeedData.Projetos, await db.Projetos.OrderBy(p => p.Ordem).Select(p => p.Nome).ToListAsync());
    }

    /// <summary>Guid como o EF Core grava no SQLite.</summary>
    private static string G(Guid id) => id.ToString().ToUpperInvariant();
}
