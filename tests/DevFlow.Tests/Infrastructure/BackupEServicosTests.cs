using DevFlow.Application.Dtos;
using DevFlow.Domain.Enums;
using DevFlow.Infrastructure.Persistence;
using DevFlow.Tests.Support;

namespace DevFlow.Tests.Infrastructure;

public class BackupEServicosTests : IAsyncLifetime
{
    private readonly BancoDeTeste _app = new();

    public Task InitializeAsync() => _app.InitializeAsync();
    public Task DisposeAsync() => _app.DisposeAsync();

    [Fact]
    public async Task Exporta_e_importa_backup()
    {
        var frota = (await _app.Catalogo.ListarProjetosAsync()).Single(m => m.Nome == "WR.Frota").Id;
        var id = await _app.Cards.SalvarAsync(new CardFormDto
        {
            Titulo = "Card do backup",
            Origem = OrigemCard.Chamado,
            NumeroChamado = "123",
            EmpresaNome = "LogBR",
            ProjetoIds = [frota],
            PullRequests = [new() { Valor = "1100" }],
        });
        await _app.Cards.MoverAsync(id, Etapa.EmDesenvolvimento);
        var antes = (await _app.Cards.ObterAsync(id))!;

        var json = await _app.Backup.ExportarJsonAsync();
        Assert.Contains("\"App\": \"DevFlow\"", json);
        Assert.Contains("\"Etapa\": \"EmDesenvolvimento\"", json);
        Assert.DoesNotContain("\"Texto\"", json); // propriedades calculadas não vão para o arquivo

        // Depois do backup, mexe nos dados...
        await _app.Cards.ExcluirAsync(id);
        await _app.Cards.SalvarAsync(new CardFormDto { Titulo = "Criado depois" });

        // ...e importa: tudo volta a ser como era.
        var resultado = await _app.Backup.ImportarJsonAsync(json);

        Assert.Equal(1, resultado.Cards);
        Assert.Equal(1, resultado.Empresas);
        var depois = (await _app.Cards.ObterAsync(id))!;
        Assert.Equal(antes.Form.Titulo, depois.Form.Titulo);
        Assert.Equal("LogBR", depois.Form.EmpresaNome);
        Assert.Equal([frota], depois.Form.ProjetoIds);
        Assert.Equal(["#1100"], depois.Form.PullRequests.Select(p => p.Texto));
        Assert.Equal(OrigemCard.Chamado, depois.Form.Origem);
        Assert.True(depois.Form.Atual);
        Assert.Equal(antes.CriadoEmLocal, depois.CriadoEmLocal);
        var quadro = await _app.Cards.ObterQuadroAsync(null, 2026, 12);
        Assert.Equal(["Card do backup"], quadro.Colunas.SelectMany(c => c.Cards).Select(c => c.Titulo));
    }

    [Fact]
    public async Task Importa_backup_da_versao_1_com_modulos_e_chamado()
    {
        var frota = SeedData.IdDoNome("modulo:WR.Frota");
        var card = Guid.NewGuid();
        var empresa = Guid.NewGuid();
        var dono = SeedData.UsuarioLocalId;
        var json = $$"""
        {
          "App": "DevFlow",
          "Versao": 1,
          "ExportadoEm": "2026-12-10T12:00:00Z",
          "Users": [{ "Id": "{{dono}}", "Name": "Usuário local", "Email": "local@devflow", "Role": "Admin", "IsActive": true,
                      "CreatedAt": "2026-12-01T12:00:00Z", "UpdatedAt": "2026-12-01T12:00:00Z", "IsDeleted": false, "RowVersion": "{{Guid.NewGuid()}}" }],
          "Modulos": [{ "Id": "{{frota}}", "Nome": "WR.Frota", "Ordem": 2, "IsActive": true,
                        "CreatedAt": "2026-12-01T12:00:00Z", "UpdatedAt": "2026-12-01T12:00:00Z", "IsDeleted": false, "RowVersion": "{{Guid.NewGuid()}}" }],
          "Empresas": [{ "Id": "{{empresa}}", "Nome": "LogBR",
                         "CreatedAt": "2026-12-01T12:00:00Z", "UpdatedAt": "2026-12-01T12:00:00Z", "IsDeleted": false, "RowVersion": "{{Guid.NewGuid()}}" }],
          "Cards": [{ "Id": "{{card}}", "Titulo": "Card antigo", "Etapa": "EmEspera", "Tipo": "Correcao",
                      "TeveChamado": true, "NumeroChamado": "47001", "EmpresaId": "{{empresa}}", "OwnerUserId": "{{dono}}",
                      "CreatedAt": "2026-12-02T12:00:00Z", "UpdatedAt": "2026-12-02T12:00:00Z", "IsDeleted": false, "RowVersion": "{{Guid.NewGuid()}}" }],
          "CardModulos": [{ "Id": "{{Guid.NewGuid()}}", "CardId": "{{card}}", "ModuloId": "{{frota}}",
                            "CreatedAt": "2026-12-02T12:00:00Z", "UpdatedAt": "2026-12-02T12:00:00Z", "IsDeleted": false, "RowVersion": "{{Guid.NewGuid()}}" }],
          "PullRequests": [],
          "Historico": [{ "Id": "{{Guid.NewGuid()}}", "CardId": "{{card}}", "Etapa": "EmEspera", "EntrouEm": "2026-12-02T12:00:00Z",
                          "CreatedAt": "2026-12-02T12:00:00Z", "UpdatedAt": "2026-12-02T12:00:00Z", "IsDeleted": false, "RowVersion": "{{Guid.NewGuid()}}" }]
        }
        """;

        var resultado = await _app.Backup.ImportarJsonAsync(json);

        Assert.Equal(1, resultado.Cards);
        var d = (await _app.Cards.ObterAsync(card))!.Form;
        Assert.Equal(OrigemCard.Chamado, d.Origem);
        Assert.Equal("47001", d.NumeroChamado);
        Assert.Equal("LogBR", d.EmpresaNome);
        Assert.Equal([frota], d.ProjetoIds);
        // A carga inicial completa os projetos que o backup antigo não tinha.
        Assert.Equal(SeedData.Projetos, (await _app.Catalogo.ListarProjetosAsync()).Select(p => p.Nome));
    }

    [Theory]
    [InlineData("isto não é json")]
    [InlineData("{\"App\": \"OutroApp\"}")]
    public async Task Importar_arquivo_invalido_avisa_e_nao_apaga_nada(string json)
    {
        await _app.Cards.SalvarAsync(new CardFormDto { Titulo = "Continua aqui" });

        await Assert.ThrowsAsync<InvalidOperationException>(() => _app.Backup.ImportarJsonAsync(json));

        var quadro = await _app.Cards.ObterQuadroAsync(null, 2026, 12);
        Assert.Single(quadro.Colunas.SelectMany(c => c.Cards));
    }

    [Fact]
    public async Task Analises_e_relatorio_usam_os_dados_do_banco()
    {
        var id = await _app.Cards.SalvarAsync(new CardFormDto { Titulo = "Feito", Tipo = TipoCard.Correcao, Origem = OrigemCard.Chamado, EmpresaNome = "ACME" });
        await _app.Cards.MoverAsync(id, Etapa.Finalizados);
        await _app.Cards.SalvarAsync(new CardFormDto { Titulo = "Novo" });

        var a = await _app.Analises.ObterAsync(2026, 12);
        Assert.Equal(1, a.Finalizados);
        Assert.Equal(1, a.FinalizadosCorrecoes);
        Assert.Equal(1, a.EmEspera);
        Assert.Equal(1, a.EmAndamento);
        Assert.Equal(new MesDto(2026, 12), (await _app.Analises.ListarMesesAsync())[0]);

        var r = await _app.Relatorios.GerarAsync(2026, 12);
        Assert.Contains("  Finalizados no mês ..... 1", r.Texto);
        Assert.Contains("  Em espera .............. 1", r.Texto);
        Assert.Equal("devflow-relatorio-2026-12.txt", r.NomeArquivo);
        Assert.Equal(new MesDto(2026, 12), (await _app.Relatorios.ListarMesesAsync())[0]);
    }
}
