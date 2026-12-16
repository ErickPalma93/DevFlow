using DevFlow.Application.Dtos;
using DevFlow.Domain.Enums;
using DevFlow.Domain.Rules;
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
        var frota = (await _app.Catalogo.ListarModulosAsync()).Single(m => m.Nome == "WR.Frota").Id;
        var id = await _app.Cards.SalvarAsync(new CardFormDto
        {
            Titulo = "Card do backup",
            TeveChamado = true,
            NumeroChamado = "123",
            EmpresaNome = "LogBR",
            ModuloIds = [frota],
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
        Assert.Equal([frota], depois.Form.ModuloIds);
        Assert.Equal(["#1100"], depois.Form.PullRequests.Select(p => p.Texto));
        Assert.Equal(2, depois.Historico.Count);
        Assert.Equal(antes.CriadoEmLocal, depois.CriadoEmLocal);
        var quadro = await _app.Cards.ObterQuadroAsync(null, 2026, 12);
        Assert.Equal(["Card do backup"], quadro.Colunas.SelectMany(c => c.Cards).Select(c => c.Titulo));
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
        var id = await _app.Cards.SalvarAsync(new CardFormDto { Titulo = "Feito", Tipo = TipoCard.Correcao, TeveChamado = true, EmpresaNome = "ACME" });
        await _app.Cards.MoverAsync(id, Etapa.Finalizados);
        await _app.Cards.SalvarAsync(new CardFormDto { Titulo = "Novo" });

        var a = await _app.Analises.ObterAsync(2026, 12);
        Assert.Equal(1, a.Finalizados);
        Assert.Equal(1, a.ChamadosFinalizados);
        Assert.Equal(1, a.Correcoes);
        Assert.Equal(2, a.CriadosNoMes);
        Assert.Equal(0, a.MediaDiasInicioAoFim);
        Assert.Equal([new BarraDto("ACME", 1)], a.ChamadosPorEmpresa);
        Assert.Equal(new MesDto(2026, 12), (await _app.Analises.ListarMesesAsync())[0]);

        var r = await _app.Relatorios.GerarAsync(TipoPeriodo.Dia, new DateOnly(2026, 12, 16));
        Assert.Contains("  Finalizados ............ 1", r.Texto);
        Assert.Contains("  Cards criados .......... 2", r.Texto);
        Assert.Equal("devflow-dia-2026-12-16.txt", r.NomeArquivo);
    }
}
