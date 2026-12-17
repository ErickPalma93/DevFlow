using DevFlow.Domain.Entities;
using DevFlow.Domain.Enums;
using DevFlow.Domain.Rules;

namespace DevFlow.Application.Dtos;

/// <summary>PR como aparece no card do quadro.</summary>
public sealed record PrResumoDto(string Texto, string? Url);

/// <summary>Tudo que o card mostra no quadro.</summary>
public sealed record CardResumoDto(
    Guid Id,
    string Titulo,
    string? Descricao,
    string? Observacao,
    TipoCard Tipo,
    Etapa Etapa,
    bool Atual,
    OrigemCard Origem,
    string? TextoOrigem,
    IReadOnlyList<string> Projetos,
    IReadOnlyList<PrResumoDto> PullRequests,
    int DiasNaEtapa,
    bool Parado,
    DateTime? FinalizadoEmLocal,
    int DiasTotal)
{
    /// <summary>"chegou hoje", "1 dia aqui", "N dias aqui".</summary>
    public string TextoDias => DiasNaEtapa <= 0 ? "chegou hoje" : $"{TempoCalculator.FormatarDias(DiasNaEtapa)} aqui";

    /// <summary>"Finalizado 15/12/2026 · 5 dias no total".</summary>
    public string? TextoFinalizado => FinalizadoEmLocal is { } fim
        ? $"Finalizado {Datas.FormatarData(fim)} · {CardTextos.DiasNoTotal(DiasTotal)}"
        : null;

    /// <summary>Mostra o chip Atual/Pausado? Só em Em Desenvolvimento.</summary>
    public bool MostraSituacao => Etapa == Etapa.EmDesenvolvimento;
}

public static class CardTextos
{
    /// <summary>Número do chamado com "#" na frente (sem duplicar).</summary>
    public static string NumeroChamado(string numero) => "#" + numero.Trim().TrimStart('#');

    /// <summary>
    /// Detalhes da origem, sem o nome dela:
    /// Email → "LogBR · ana@logbr.com"; Teams → "Ana Souza"; Chamado → "#47001 · LogBR".
    /// Null quando não há nada para mostrar.
    /// </summary>
    public static string? Origem(OrigemCard origem, string? numero, string? empresa, string? nome, string? email, string separador = " · ")
    {
        IEnumerable<string?> partes = origem switch
        {
            OrigemCard.Email => [empresa, email],
            OrigemCard.Teams => [nome],
            OrigemCard.Chamado => [string.IsNullOrWhiteSpace(numero) ? null : NumeroChamado(numero), empresa],
            _ => [],
        };
        var texto = string.Join(separador, partes.Where(p => !string.IsNullOrWhiteSpace(p)).Select(p => p!.Trim()));
        return texto.Length == 0 ? null : texto;
    }

    public static string? Origem(Card c, string separador = " · ") =>
        Origem(c.Origem, c.NumeroChamado, c.Empresa?.Nome, c.SolicitanteNome, c.SolicitanteEmail, separador);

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

    public OrigemCard Origem { get; set; } = OrigemCard.Nenhuma;
    public string? NumeroChamado { get; set; }
    public string? SolicitanteNome { get; set; }
    public string? SolicitanteEmail { get; set; }

    /// <summary>Nome digitado ou escolhido. Se não existir, a empresa é criada ao salvar.</summary>
    public string? EmpresaNome { get; set; }

    /// <summary>
    /// Em Desenvolvimento: true = atual, false = pausado.
    /// Null = automático (vira o atual se nenhum outro card for o atual).
    /// </summary>
    public bool? Atual { get; set; }

    public List<Guid> ProjetoIds { get; set; } = [];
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

/// <summary>Tudo que o painel do card mostra.</summary>
public sealed record CardDetalheDto(
    CardFormDto Form,
    DateTime CriadoEmLocal,
    DateTime? FinalizadoEmLocal,
    int DiasNaEtapa,
    IReadOnlyList<TempoEtapaDto> Tempos,
    string TempoTotal);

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

public sealed record ProjetoDto(Guid Id, string Nome);

public sealed record EmpresaDto(Guid Id, string Nome);
