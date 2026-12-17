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

    private async Task<Guid> Projeto(string nome) =>
        (await _app.Catalogo.ListarProjetosAsync()).Single(m => m.Nome == nome).Id;

    private async Task<Guid> CriarCard(string titulo = "Corrigir rateio", Etapa etapa = Etapa.EmEspera) =>
        await _app.Cards.SalvarAsync(new CardFormDto { Titulo = titulo, Etapa = etapa, Tipo = TipoCard.Correcao });

    [Fact]
    public async Task Seed_cria_usuario_admin_e_projetos()
    {
        await using var db = _app.NovoContexto();
        var admin = await db.Users.SingleAsync();
        Assert.Equal(SeedData.UsuarioLocalId, admin.Id);
        Assert.Equal(UserRole.Admin, admin.Role);

        var projetos = await _app.Catalogo.ListarProjetosAsync();
        Assert.Equal(SeedData.Projetos, projetos.Select(m => m.Nome));
        Assert.Empty(await _app.Catalogo.ListarEmpresasAsync());
    }

    [Fact]
    public async Task Cria_card_com_projetos_prs_e_empresa_nova()
    {
        var id = await _app.Cards.SalvarAsync(new CardFormDto
        {
            Titulo = "  Corrigir rateio de frota ",
            Tipo = TipoCard.Correcao,
            Etapa = Etapa.EmDesenvolvimento,
            Origem = OrigemCard.Chamado,
            NumeroChamado = "#47001",
            EmpresaNome = "LogBR",
            ProjetoIds = [await Projeto("WR.Frota"), await Projeto("WR.Fiscal")],
            PullRequests = [new() { Valor = "1100" }, new() { Valor = "https://git/pr/2", Rotulo = "API" }],
        });

        var d = (await _app.Cards.ObterAsync(id))!;
        Assert.Equal("Corrigir rateio de frota", d.Form.Titulo);
        Assert.Equal("47001", d.Form.NumeroChamado);
        Assert.Equal("LogBR", d.Form.EmpresaNome);
        Assert.Equal(2, d.Form.ProjetoIds.Count);
        Assert.Equal(["#1100", "API (https://git/pr/2)"], d.Form.PullRequests.Select(p => p.Texto));
        Assert.Equal([Etapa.EmDesenvolvimento], await Historico(id));

        // A mesma empresa com outra grafia não é duplicada.
        await _app.Cards.SalvarAsync(new CardFormDto { Titulo = "Outro", Origem = OrigemCard.Chamado, EmpresaNome = "logbr" });
        Assert.Single(await _app.Catalogo.ListarEmpresasAsync());

        await using var db = _app.NovoContexto();
        var card = await db.Cards.SingleAsync(c => c.Id == id);
        Assert.Equal(SeedData.UsuarioLocalId, card.OwnerUserId);
        Assert.Equal(SeedData.UsuarioLocalId, card.CreatedByUserId);
        Assert.Equal(_app.Clock.UtcNow, card.CreatedAt);
        Assert.Equal(DateTimeKind.Utc, card.CreatedAt.Kind);
    }

    [Fact]
    public async Task Edita_card_trocando_projetos_prs_e_etapa()
    {
        var frota = await Projeto("WR.Frota");
        var fiscal = await Projeto("WR.Fiscal");
        var id = await _app.Cards.SalvarAsync(new CardFormDto
        {
            Titulo = "Card",
            ProjetoIds = [frota],
            PullRequests = [new() { Valor = "1" }, new() { Valor = "2" }],
        });
        var antes = await _app.Cards.ObterAsync(id);
        var rowVersionAntes = await RowVersion(id);

        _app.Clock.UtcNow = _app.Clock.UtcNow.AddDays(2);
        var form = antes!.Form;
        form.ProjetoIds = [fiscal];
        form.PullRequests.RemoveAll(p => p.Valor == "1");
        form.PullRequests.Single().Rotulo = "Front";
        form.PullRequests.Add(new PullRequestFormDto { Valor = "3" });
        form.Etapa = Etapa.EmHomologacao;
        await _app.Cards.SalvarAsync(form);

        var depois = (await _app.Cards.ObterAsync(id))!;
        Assert.Equal([fiscal], depois.Form.ProjetoIds);
        Assert.Equal(["Front (#2)", "#3"], depois.Form.PullRequests.Select(p => p.Texto));
        Assert.Equal(Etapa.EmHomologacao, depois.Form.Etapa);
        Assert.Equal([Etapa.EmEspera, Etapa.EmHomologacao], await Historico(id));
        Assert.NotEqual(rowVersionAntes, await RowVersion(id));

        // Nada foi apagado de verdade: os removidos ficaram marcados como excluídos.
        await using var db = _app.NovoContexto();
        Assert.Equal(2, await db.CardProjetos.IgnoreQueryFilters().CountAsync(m => m.CardId == id));
        Assert.Equal(1, await db.PullRequests.IgnoreQueryFilters().CountAsync(p => p.CardId == id && p.IsDeleted));
        var card = await db.Cards.SingleAsync(c => c.Id == id);
        Assert.Equal(_app.Clock.UtcNow, card.UpdatedAt);
    }

    /// <summary>Etapas gravadas no histórico (não aparece mais na tela, mas é a base do tempo por etapa).</summary>
    private async Task<List<Etapa>> Historico(Guid id)
    {
        await using var db = _app.NovoContexto();
        return await db.CardHistoricos.Where(h => h.CardId == id).OrderBy(h => h.EntrouEm).Select(h => h.Etapa).ToListAsync();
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
        Assert.Equal([Etapa.EmHomologacao, Etapa.Finalizados], await Historico(id));

        await _app.Cards.MoverAsync(id, Etapa.EmDesenvolvimento);
        d = (await _app.Cards.ObterAsync(id))!;
        Assert.Null(d.FinalizadoEmLocal);
        Assert.Equal([Etapa.EmHomologacao, Etapa.Finalizados, Etapa.EmDesenvolvimento], await Historico(id));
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
    public async Task Origem_nenhuma_limpa_todos_os_campos()
    {
        var id = await _app.Cards.SalvarAsync(new CardFormDto
        {
            Titulo = "X", Origem = OrigemCard.Nenhuma, NumeroChamado = "1", EmpresaNome = "ACME",
            SolicitanteNome = "Ana", SolicitanteEmail = "ana@acme.com",
        });

        var d = (await _app.Cards.ObterAsync(id))!;
        Assert.Null(d.Form.NumeroChamado);
        Assert.Null(d.Form.EmpresaNome);
        Assert.Null(d.Form.SolicitanteNome);
        Assert.Null(d.Form.SolicitanteEmail);
        Assert.Empty(await _app.Catalogo.ListarEmpresasAsync());
    }

    [Theory]
    [InlineData(OrigemCard.Email, "Email", "ACME · ana@acme.com")]
    [InlineData(OrigemCard.Teams, "Teams", "Ana Souza")]
    [InlineData(OrigemCard.Chamado, "Chamado", "#47001 · ACME")]
    public async Task Origem_guarda_so_os_campos_dela(OrigemCard origem, string nome, string texto)
    {
        var form = new CardFormDto
        {
            Titulo = "X", Origem = origem, NumeroChamado = "#47001", EmpresaNome = "ACME",
            SolicitanteNome = "Ana Souza", SolicitanteEmail = "ana@acme.com",
        };
        var id = await _app.Cards.SalvarAsync(form);

        var d = (await _app.Cards.ObterAsync(id))!.Form;
        Assert.Equal(origem, d.Origem);
        Assert.Equal(origem == OrigemCard.Chamado ? "47001" : null, d.NumeroChamado);
        Assert.Equal(origem == OrigemCard.Teams ? "Ana Souza" : null, d.SolicitanteNome);
        Assert.Equal(origem == OrigemCard.Email ? "ana@acme.com" : null, d.SolicitanteEmail);
        Assert.Equal(origem == OrigemCard.Teams ? null : "ACME", d.EmpresaNome);
        Assert.Equal(nome, origem.Nome());

        var card = (await _app.Cards.ObterQuadroAsync(null, 2026, 12)).Colunas.SelectMany(c => c.Cards).Single();
        Assert.Equal(texto, card.TextoOrigem);
    }

    [Fact]
    public async Task Busca_encontra_solicitante()
    {
        await _app.Cards.SalvarAsync(new CardFormDto { Titulo = "Pedido do Teams", Origem = OrigemCard.Teams, SolicitanteNome = "João Pereira" });
        await _app.Cards.SalvarAsync(new CardFormDto { Titulo = "Pedido por email", Origem = OrigemCard.Email, SolicitanteEmail = "maria@acme.com" });

        Assert.Equal(["Pedido do Teams"], (await Titulos("joao")));
        Assert.Equal(["Pedido por email"], (await Titulos("maria@")));
    }

    private async Task<List<string>> Titulos(string? busca) =>
        (await _app.Cards.ObterQuadroAsync(busca, 2026, 12)).Colunas.SelectMany(c => c.Cards).Select(c => c.Titulo).ToList();

    private async Task<Dictionary<string, bool>> Atuais()
    {
        var dev = (await _app.Cards.ObterQuadroAsync(null, 2026, 12)).Colunas.Single(c => c.Etapa == Etapa.EmDesenvolvimento);
        return dev.Cards.ToDictionary(c => c.Titulo, c => c.Atual);
    }

    [Fact]
    public async Task Primeiro_card_em_desenvolvimento_vira_o_atual_e_os_seguintes_chegam_pausados()
    {
        var a = await CriarCard("A");
        var b = await CriarCard("B");

        await _app.Cards.MoverAsync(a, Etapa.EmDesenvolvimento);
        await _app.Cards.MoverAsync(b, Etapa.EmDesenvolvimento);

        Assert.Equal(new Dictionary<string, bool> { ["A"] = true, ["B"] = false }, await Atuais());
    }

    [Fact]
    public async Task So_um_card_e_o_atual()
    {
        var a = await CriarCard("A", Etapa.EmDesenvolvimento);
        var b = await CriarCard("B", Etapa.EmDesenvolvimento);
        Assert.Equal(new Dictionary<string, bool> { ["A"] = true, ["B"] = false }, await Atuais());

        await _app.Cards.DefinirAtualAsync(b, true);
        Assert.Equal(new Dictionary<string, bool> { ["A"] = false, ["B"] = true }, await Atuais());

        await _app.Cards.DefinirAtualAsync(b, false);
        Assert.Equal(new Dictionary<string, bool> { ["A"] = false, ["B"] = false }, await Atuais());

        // Pelo formulário também.
        var form = (await _app.Cards.ObterAsync(a))!.Form;
        Assert.False(form.Atual);
        form.Atual = true;
        await _app.Cards.SalvarAsync(form);
        Assert.Equal(new Dictionary<string, bool> { ["A"] = true, ["B"] = false }, await Atuais());
    }

    [Fact]
    public async Task Sair_de_desenvolvimento_deixa_de_ser_o_atual()
    {
        var a = await CriarCard("A", Etapa.EmDesenvolvimento);
        await _app.Cards.MoverAsync(a, Etapa.EmHomologacao);

        await using (var db = _app.NovoContexto())
            Assert.False((await db.Cards.SingleAsync(c => c.Id == a)).Atual);
        Assert.Null((await _app.Cards.ObterAsync(a))!.Form.Atual);

        // Fora de Desenvolvimento não dá para marcar como atual.
        await _app.Cards.DefinirAtualAsync(a, true);
        await using (var db = _app.NovoContexto())
            Assert.False((await db.Cards.SingleAsync(c => c.Id == a)).Atual);

        // Voltando, e sem outro atual, ele volta a ser o atual.
        await _app.Cards.MoverAsync(a, Etapa.EmDesenvolvimento);
        Assert.Equal(new Dictionary<string, bool> { ["A"] = true }, await Atuais());
    }

    [Fact]
    public async Task Quadro_mostra_todas_as_informacoes_do_card()
    {
        await _app.Cards.SalvarAsync(new CardFormDto
        {
            Titulo = "Completo",
            Descricao = "Descrição do card",
            Observacao = "Obs",
            ProjetoIds = [await Projeto("WR.Frota"), await Projeto("WR.Fiscal"), await Projeto("Portal (API)"), await Projeto("Novo Agendador")],
            PullRequests =
            [
                new() { Valor = "https://dev.azure.com/x/_git/y/pullrequest/1100", Rotulo = "Ajuste da tela" },
                new() { Valor = "1200" },
                new() { Valor = "https://git/pr/abc", Rotulo = "Sem número" },
            ],
        });

        var c = (await _app.Cards.ObterQuadroAsync(null, 2026, 12)).Colunas.SelectMany(x => x.Cards).Single();
        Assert.Equal("Descrição do card", c.Descricao);
        Assert.Equal("Obs", c.Observacao);
        Assert.Equal(["WR.Frota", "WR.Fiscal", "Portal (API)", "Novo Agendador"], c.Projetos);
        Assert.Equal(
            [
                new PrResumoDto("#1100 · Ajuste da tela", "https://dev.azure.com/x/_git/y/pullrequest/1100"),
                new PrResumoDto("#1200", null),
                new PrResumoDto("Sem número", "https://git/pr/abc"),
            ],
            c.PullRequests);
    }
}
