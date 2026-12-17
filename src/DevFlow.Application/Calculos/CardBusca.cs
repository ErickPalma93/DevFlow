using System.Globalization;
using System.Text;
using DevFlow.Domain.Entities;

namespace DevFlow.Application.Calculos;

/// <summary>Busca do topo: título, descrição, observação, chamado, solicitante, empresa, projeto ou PR. Ignora acentos e maiúsculas.</summary>
public static class CardBusca
{
    public static bool Corresponde(Card card, string? termo)
    {
        if (string.IsNullOrWhiteSpace(termo))
            return true;

        var alvo = Normalizar(termo);
        return Campos(card).Any(c => c is not null && Normalizar(c).Contains(alvo));
    }

    private static IEnumerable<string?> Campos(Card card)
    {
        yield return card.Titulo;
        yield return card.Descricao;
        yield return card.Observacao;
        yield return card.NumeroChamado;
        yield return card.SolicitanteNome;
        yield return card.SolicitanteEmail;
        yield return card.Empresa?.Nome;
        foreach (var m in card.Projetos.Where(m => !m.IsDeleted))
            yield return m.Projeto?.Nome;
        foreach (var pr in card.PullRequests.Where(p => !p.IsDeleted))
        {
            yield return pr.Valor;
            yield return pr.Rotulo;
        }
    }

    public static string Normalizar(string texto)
    {
        var decomposto = texto.Trim().ToLowerInvariant().Normalize(NormalizationForm.FormD);
        var sb = new StringBuilder(decomposto.Length);
        foreach (var c in decomposto)
        {
            if (CharUnicodeInfo.GetUnicodeCategory(c) != UnicodeCategory.NonSpacingMark)
                sb.Append(c);
        }
        return sb.ToString().TrimStart('#');
    }
}
