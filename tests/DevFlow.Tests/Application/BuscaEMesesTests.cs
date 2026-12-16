using DevFlow.Application.Calculos;
using DevFlow.Application.Dtos;
using DevFlow.Tests.Support;

namespace DevFlow.Tests.Application;

public class BuscaEMesesTests
{
    [Theory]
    [InlineData("rateio")]        // título
    [InlineData("RATEIO")]        // maiúsculas
    [InlineData("47001")]         // chamado
    [InlineData("#47001")]        // chamado com #
    [InlineData("logbr")]         // empresa
    [InlineData("wr.frota")]      // módulo
    [InlineData("1100")]          // PR
    [InlineData("")]              // vazio mostra tudo
    public void Busca_encontra(string termo)
    {
        Assert.True(CardBusca.Corresponde(Cenario.RateioFrota(), termo));
    }

    [Fact]
    public void Busca_ignora_acentos()
    {
        Assert.True(CardBusca.Corresponde(Cenario.Icms(), "calculo"));
        Assert.False(CardBusca.Corresponde(Cenario.Icms(), "frota"));
    }

    [Fact]
    public void Meses_do_mais_novo_para_o_mais_antigo()
    {
        var meses = Meses.Listar(new DateOnly(2026, 12, 16), [new DateOnly(2025, 3, 10)]);

        Assert.Equal(new MesDto(2026, 12), meses[0]);
        Assert.Equal(new MesDto(2025, 3), meses[^1]);
        Assert.Equal(22, meses.Count);
    }

    [Fact]
    public void Meses_mostra_pelo_menos_12()
    {
        var meses = Meses.Listar(new DateOnly(2026, 12, 16), []);

        Assert.Equal(12, meses.Count);
        Assert.Equal(new MesDto(2026, 1), meses[^1]);
        Assert.Equal("Dezembro de 2026", meses[0].Nome);
        Assert.Equal(new MesDto(2026, 3), MesDto.DaChave("2026-03"));
    }
}
