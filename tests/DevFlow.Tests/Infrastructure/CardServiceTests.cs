using DevFlow.Application.Dtos;
using DevFlow.Domain.Entities;
using DevFlow.Domain.Enums;
using DevFlow.Infrastructure.Persistence;
using DevFlow.Tests.Support;
using Microsoft.EntityFrameworkCore;

namespace DevFlow.Tests.Infrastructure;

public class CardServiceTests : IAsyncLifetime
{
    private readonly BancoDeTeste _app = new();

    public Task InitializeAsync() => _app.InitializeAsync();
    public Task DisposeAsync() => _app.DisposeAsync();

    private async Task<Guid> Modulo(string nome) =>
        (await _app.Catalogo.ListarModulosAsync()).Single(m => m.Nome == nome).Id;

    private async Task<Guid> CriarCard(string titulo = "Corrigir rateio", Etapa etapa = Etapa.EmEspera) =>
        await _app.Cards.SalvarAsync(new CardFormDto { Titulo = titulo, Etapa = etapa, Tipo = TipoCard.Correcao });

    [Fact]
    public async Task Seed_cria_usuario_admin_e_modulos()
    {
        await using var db = _app.NovoContexto();
        var admin = await db.Users.SingleAsync();
        Assert.Equal(SeedData.UsuarioLocalId, admin.Id);
        Assert.Equal(UserRole.Admin, admin.Role);

        var modulos = await _app.Catalogo.ListarModulosAsync();
        Assert.Equal(SeedData.Modulos, modulos.Select(m => m.Nome));
        Assert.Empty(await _app.Catalogo.ListarEmpresasAsync());
    }

    [Fact]
    public async Task Cria_card_com_modulos_prs_e_empresa_nova()
    {
        var id = await _app.Cards.SalvarAsync(new CardFormDto
        {
            Titulo = "  Corrigir rateio de frota ",
            Tipo = TipoCard.Correcao,
            Etapa = Etapa.EmDesenvolvimento,
            TeveChamado = true,
            NumeroChamado = "#47001",
            EmpresaNome = "LogBR",
            ModuloIds = [await Modulo("WR.Frota"), await Modulo("WR.Fiscal")],
            PullRequests = [new() { Valor = "1100" }, new() { Valor = "https://git/pr/2", Rotulo = "API" }],
        });

        var d = (await _app.Cards.ObterAsync(id))!;
        Assert.Equal("Corrigir rateio de frota", d.Form.Titulo);
        Assert.Equal("47001", d.Form.NumeroChamado);
        Assert.Equal("LogBR", d.Form.EmpresaNome);
        Assert.Equal(2, d.Form.ModuloIds.Count);
        Assert.Equal(["#1100", "API (https://git/pr/2)"], d.Form.PullRequests.Select(p => p.Texto));
        Assert.Equal(Etapa.EmDesenvolvimento, Assert.Single(d.Historico).Etapa);

        // A mesma empresa com outra grafia não é duplicada.
        await _app.Cards.SalvarAsync(new CardFormDto { Titulo = "Outro", TeveChamado = true, EmpresaNome = "logbr" });
        Assert.Single(await _app.Catalogo.ListarEmpresasAsync());

        await using var db = _app.NovoContexto();
        var card = await db.Cards.SingleAsync(c => c.Id == id);
        Assert.Equal(SeedData.UsuarioLocalId, card.OwnerUserId);
        Assert.Equal(SeedData.UsuarioLocalId, card.CreatedByUserId);
        Assert.Equal(_app.Clock.UtcNow, card.CreatedAt);
        Assert.Equal(DateTimeKind.Utc, card.CreatedAt.Kind);
    }

    [Fact]
    public async Task Edita_card_trocando_modulos_prs_e_etapa()
    {
        var frota = await Modulo("WR.Frota");
        var fiscal = await Modulo("WR.Fiscal");
        var id = await _app.Cards.SalvarAsync(new CardFormDto
        {
            Titulo = "Card",
            ModuloIds = [frota],
            PullRequests = [new() { Valor = "1" }, new() { Valor = "2" }],
        });
        var antes = await _app.Cards.ObterAsync(id);
        var rowVersionAntes = await RowVersion(id);

        _app.Clock.UtcNow = _app.Clock.UtcNow.AddDays(2);
        var form = antes!.Form;
        form.ModuloIds = [fiscal];
        form.PullRequests.RemoveAll(p => p.Valor == "1");
        form.PullRequests.Single().Rotulo = "Front";
        form.PullRequests.Add(new PullRequestFormDto { Valor = "3" });
        form.Etapa = Etapa.EmHomologacao;
        await _app.Cards.SalvarAsync(form);

        var depois = (await _app.Cards.ObterAsync(id))!;
        Assert.Equal([fiscal], depois.Form.ModuloIds);
        Assert.Equal(["Front (#2)", "#3"], depois.Form.PullRequests.Select(p => p.Texto));
        Assert.Equal(Etapa.EmHomologacao, depois.Form.Etapa);
        Assert.Equal(2, depois.Historico.Count);
        Assert.NotEqual(rowVersionAntes, await RowVersion(id));

        // Nada foi apagado de verdade: os removidos ficaram marcados como excluídos.
        await using var db = _app.NovoContexto();
        Assert.Equal(2, await db.CardModulos.IgnoreQueryFilters().CountAsync(m => m.CardId == id));
        Assert.Equal(1, await db.PullRequests.IgnoreQueryFilters().CountAsync(p => p.CardId == id && p.IsDeleted));
        var card = await db.Cards.SingleAsync(c => c.Id == id);
        Assert.Equal(_app.Clock.UtcNow, card.UpdatedAt);
    }

    private async Task<Guid> RowVersion(Guid id)
    {
        await using var db = _app.NovoContexto();
        return (await db.Cards.SingleAsync(c => c.Id == id)).RowVersion;
    }

    [Fact]
    public async Task Mover_para_finalizados_e_voltar()
    {
        var id = await CriarCard(etapa: Etapa.EmHomologacao);
        var fim = _app.Clock.UtcNow.AddHours(1);
        _app.Clock.UtcNow = fim;

        await _app.Cards.MoverAsync(id, Etapa.Finalizados);
        var d = (await _app.Cards.ObterAsync(id))!;
        Assert.Equal(Etapa.Finalizados, d.Form.Etapa);
        Assert.NotNull(d.FinalizadoEmLocal);
        Assert.Equal(2, d.Historico.Count);
        Assert.Equal("Em Homologação → Finalizados", d.Historico[0].Descricao);

        await _app.Cards.MoverAsync(id, Etapa.EmDesenvolvimento);
        d = (await _app.Cards.ObterAsync(id))!;
        Assert.Null(d.FinalizadoEmLocal);
        Assert.Equal(3, d.Historico.Count);
        Assert.Equal("Finalizados → Em Desenvolvimento", d.Historico[0].Descricao);
    }

    [Fact]
    public async Task Quadro_mostra_finalizados_so_do_mes_escolhido()
    {
        _app.Clock.UtcNow = Fuso.Local(2026, 11, 30, 22, 0);
        var novembro = await CriarCard("De novembro");
        await _app.Cards.MoverAsync(novembro, Etapa.Finalizados);

        _app.Clock.UtcNow = Fuso.Local(2026, 12, 1, 9, 0);
        var dezembro = await CriarCard("De dezembro");
        await _app.Cards.MoverAsync(dezembro, Etapa.Finalizados);
        await CriarCard("Em andamento");

        _app.Clock.UtcNow = Fuso.Local(2026, 12, 16, 17, 10);

        var qDez = await _app.Cards.ObterQuadroAsync(null, 2026, 12);
        var finDez = qDez.Colunas.Single(c => c.Etapa == Etapa.Finalizados).Cards;
        Assert.Equal(["De dezembro"], finDez.Select(c => c.Titulo));
        Assert.StartsWith("Finalizado 01/12/2026 · ", finDez[0].TextoFinalizado);
        Assert.Equal(["Em andamento"], qDez.Colunas.Single(c => c.Etapa == Etapa.EmEspera).Cards.Select(c => c.Titulo));

        var qNov = await _app.Cards.ObterQuadroAsync(null, 2026, 11);
        Assert.Equal(["De novembro"], qNov.Colunas.Single(c => c.Etapa == Etapa.Finalizados).Cards.Select(c => c.Titulo));

        Assert.Equal(new MesDto(2026, 12), qDez.MesesFinalizados[0]);
    }

    [Fact]
    public async Task Quadro_filtra_pela_busca()
    {
        await _app.Cards.SalvarAsync(new CardFormDto { Titulo = "Tela de motoristas", PullRequests = [new() { Valor = "777" }] });
        await CriarCard("Outra coisa");

        var q = await _app.Cards.ObterQuadroAsync("777", 2026, 12);

        Assert.Equal(["Tela de motoristas"], q.Colunas.SelectMany(c => c.Cards).Select(c => c.Titulo));
    }

    [Fact]
    public async Task Excluir_faz_soft_delete()
    {
        var id = await CriarCard();

        await _app.Cards.ExcluirAsync(id);

        Assert.Null(await _app.Cards.ObterAsync(id));
        Assert.Empty((await _app.Cards.ObterQuadroAsync(null, 2026, 12)).Colunas.SelectMany(c => c.Cards));
        await using var db = _app.NovoContexto();
        Assert.True((await db.Cards.IgnoreQueryFilters().SingleAsync(c => c.Id == id)).IsDeleted);
    }

    [Fact]
    public async Task Cards_de_outro_usuario_nao_aparecem()
    {
        await using (var db = _app.NovoContexto())
        {
            var outro = new User { Name = "Outra pessoa", Email = "x@y", Role = UserRole.Member };
            db.Users.Add(outro);
            db.Cards.Add(Card.Criar("Card alheio", TipoCard.Correcao, Etapa.EmEspera, outro.Id, _app.Clock.UtcNow));
            await db.SaveChangesAsync();
        }
        await CriarCard("Meu card");

        var q = await _app.Cards.ObterQuadroAsync(null, 2026, 12);

        Assert.Equal(["Meu card"], q.Colunas.SelectMany(c => c.Cards).Select(c => c.Titulo));
    }

    [Fact]
    public async Task Titulo_obrigatorio()
    {
        await Assert.ThrowsAsync<ArgumentException>(() => _app.Cards.SalvarAsync(new CardFormDto { Titulo = " " }));
    }

    [Fact]
    public async Task Sem_chamado_limpa_numero_e_empresa()
    {
        var id = await _app.Cards.SalvarAsync(new CardFormDto { Titulo = "X", TeveChamado = false, NumeroChamado = "1", EmpresaNome = "ACME" });

        var d = (await _app.Cards.ObterAsync(id))!;
        Assert.Null(d.Form.NumeroChamado);
        Assert.Null(d.Form.EmpresaNome);
        Assert.Empty(await _app.Catalogo.ListarEmpresasAsync());
    }
}
