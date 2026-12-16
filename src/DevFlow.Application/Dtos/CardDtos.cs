using DevFlow.Domain.Entities;
using DevFlow.Domain.Enums;
using DevFlow.Domain.Rules;

namespace DevFlow.Application.Dtos;

/// <summary>O que o card mostra no quadro.</summary>
public sealed record CardResumoDto(
    Guid Id,
    string Titulo,
    TipoCard Tipo,
    Etapa Etapa,
    bool TeveChamado,
    string? NumeroChamado,
    string? EmpresaNome,
    IReadOnlyList<string> Modulos,
    int DiasNaEtapa,
    bool Parado,
    DateTime? FinalizadoEmLocal,
    int DiasTotal)
{
    /// <summary>Quantos módulos aparecem no card antes do "+N".</summary>
    public const int MaxModulosVisiveis = 3;

    public IEnumerable<string> ModulosVisiveis => Modulos.Take(MaxModulosVisiveis);

    public int ModulosOcultos => Math.Max(0, Modulos.Count - MaxModulosVisiveis);

    /// <summary>"#47001 · LogBR", "#47001" ou null.</summary>
    public string? TextoChamado => CardTextos.Chamado(TeveChamado, NumeroChamado, EmpresaNome, " · ");

    /// <summary>"chegou hoje", "1 dia aqui", "N dias aqui".</summary>
    public string TextoDias => DiasNaEtapa <= 0 ? "chegou hoje" : $"{TempoCalculator.FormatarDias(DiasNaEtapa)} aqui";

    /// <summary>"Finalizado 15/12/2026 · 5 dias no total".</summary>
    public string? TextoFinalizado => FinalizadoEmLocal is { } fim
        ? $"Finalizado {Datas.FormatarData(fim)} · {CardTextos.DiasNoTotal(DiasTotal)}"
        : null;
}

public static class CardTextos
{
    /// <summary>Número do chamado com "#" na frente (sem duplicar).</summary>
    public static string NumeroChamado(string numero) => "#" + numero.Trim().TrimStart('#');

    public static string? Chamado(bool teveChamado, string? numero, string? empresa, string separador)
    {
        if (!teveChamado)
            return null;

        var temNumero = !string.IsNullOrWhiteSpace(numero);
        var temEmpresa = !string.IsNullOrWhiteSpace(empresa);
        if (temNumero && temEmpresa) return NumeroChamado(numero!) + separador + empresa!.Trim();
        if (temNumero) return NumeroChamado(numero!);
        if (temEmpresa) return "Chamado" + separador + empresa!.Trim();
        return "Chamado";
    }

    public static string DiasNoTotal(int dias) => dias <= 0 ? "no mesmo dia" : $"{TempoCalculator.FormatarQuantidadeDias(dias)} no total";
}

/// <summary>Formulário do card (criar e editar).</summary>
public sealed class CardFormDto
{
    public Guid? Id { get; set; }
    public string Titulo { get; set; } = "";
    public string? Descricao { get; set; }
    public string? Observacao { get; set; }
    public Etapa Etapa { get; set; } = Etapa.EmEspera;
    public TipoCard Tipo { get; set; } = TipoCard.NovoDesenvolvimento;
    public bool TeveChamado { get; set; }
    public string? NumeroChamado { get; set; }

    /// <summary>Nome digitado ou escolhido. Se não existir, a empresa é criada ao salvar.</summary>
    public string? EmpresaNome { get; set; }

    public List<Guid> ModuloIds { get; set; } = [];
    public List<PullRequestFormDto> PullRequests { get; set; } = [];
}

public sealed class PullRequestFormDto
{
    /// <summary>Null para PR novo.</summary>
    public Guid? Id { get; set; }
    public string Valor { get; set; } = "";
    public string? Rotulo { get; set; }

    public bool EhUrl => new PullRequest { Valor = Valor }.EhUrl;

    public string Texto => new PullRequest { Valor = Valor, Rotulo = Rotulo }.Texto;
}

public sealed record TempoEtapaDto(string Nome, string Texto);

public sealed record HistoricoDto(Etapa Etapa, Etapa? EtapaAnterior, DateTime EntrouEmLocal)
{
    public string Descricao => EtapaAnterior is { } de
        ? $"{de.Nome()} → {Etapa.Nome()}"
        : $"Criado na etapa {Etapa.Nome()}";
}

/// <summary>Tudo que o painel do card mostra.</summary>
public sealed record CardDetalheDto(
    CardFormDto Form,
    DateTime CriadoEmLocal,
    DateTime? FinalizadoEmLocal,
    int DiasNaEtapa,
    IReadOnlyList<TempoEtapaDto> Tempos,
    string TempoTotal,
    IReadOnlyList<HistoricoDto> Historico);

public sealed record ColunaDto(Etapa Etapa, IReadOnlyList<CardResumoDto> Cards)
{
    public string Nome => Etapa.Nome();
}

public sealed record MesDto(int Ano, int Mes)
{
    public string Nome => Datas.NomeMesAno(Ano, Mes);

    /// <summary>Valor para usar em &lt;select&gt;: "2026-12".</summary>
    public string Chave => $"{Ano:0000}-{Mes:00}";

    public static MesDto? DaChave(string? chave)
    {
        if (string.IsNullOrWhiteSpace(chave) || chave.Length != 7) return null;
        return int.TryParse(chave[..4], out var a) && int.TryParse(chave[5..], out var m) && m is >= 1 and <= 12
            ? new MesDto(a, m)
            : null;
    }
}

/// <summary>O quadro inteiro, já filtrado pela busca e pelo mês dos finalizados.</summary>
public sealed record QuadroDto(IReadOnlyList<ColunaDto> Colunas, IReadOnlyList<MesDto> MesesFinalizados);

public sealed record ModuloDto(Guid Id, string Nome);

public sealed record EmpresaDto(Guid Id, string Nome);
