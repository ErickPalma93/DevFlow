using DevFlow.Domain.Common;
using DevFlow.Domain.Enums;

namespace DevFlow.Domain.Entities;

public class Card : EntityBase
{
    public string Titulo { get; set; } = "";
    public string? Descricao { get; set; }
    public string? Observacao { get; set; }
    public Etapa Etapa { get; set; } = Etapa.EmEspera;
    public TipoCard Tipo { get; set; } = TipoCard.NovoDesenvolvimento;

    /// <summary>De onde veio o pedido: Email (empresa + email), Teams (nome) ou Chamado (número + empresa).</summary>
    public OrigemCard Origem { get; set; } = OrigemCard.Nenhuma;
    public string? NumeroChamado { get; set; }
    public string? SolicitanteNome { get; set; }
    public string? SolicitanteEmail { get; set; }
    public Guid? EmpresaId { get; set; }
    public Empresa? Empresa { get; set; }

    /// <summary>
    /// Só vale em Em Desenvolvimento: true = é o card em que estou trabalhando agora; false = pausado.
    /// Quem garante que só existe um "atual" por vez é o CardService.
    /// </summary>
    public bool Atual { get; set; }

    /// <summary>Dono do card. Os repositórios filtram por este campo.</summary>
    public Guid OwnerUserId { get; set; }

    /// <summary>UTC. Preenchido só enquanto o card está em Finalizados.</summary>
    public DateTime? FinishedAt { get; set; }

    public List<CardProjeto> Projetos { get; set; } = [];
    public List<PullRequest> PullRequests { get; set; } = [];
    public List<CardHistorico> Historico { get; set; } = [];

    /// <summary>Cria um card novo e grava a etapa inicial no histórico.</summary>
    public static Card Criar(string titulo, TipoCard tipo, Etapa etapaInicial, Guid ownerUserId, DateTime agoraUtc)
    {
        if (string.IsNullOrWhiteSpace(titulo))
            throw new ArgumentException("O título é obrigatório.", nameof(titulo));

        var card = new Card
        {
            Titulo = titulo.Trim(),
            Tipo = tipo,
            Etapa = etapaInicial,
            OwnerUserId = ownerUserId,
            CreatedAt = agoraUtc,
            UpdatedAt = agoraUtc,
            CreatedByUserId = ownerUserId,
            UpdatedByUserId = ownerUserId,
            FinishedAt = etapaInicial == Etapa.Finalizados ? agoraUtc : null,
        };
        card.Historico.Add(new CardHistorico { CardId = card.Id, Etapa = etapaInicial, EntrouEm = agoraUtc });
        return card;
    }

    /// <summary>
    /// Move o card para outra etapa: grava histórico e cuida do FinishedAt e do Atual.
    /// Retorna false se o card já estava nessa etapa.
    /// </summary>
    public bool MoverPara(Etapa novaEtapa, DateTime agoraUtc)
    {
        if (novaEtapa == Etapa)
            return false;

        Etapa = novaEtapa;
        Atual = false; // ao entrar em Desenvolvimento, o CardService decide se vira o atual
        FinishedAt = novaEtapa == Etapa.Finalizados ? agoraUtc : null;
        Historico.Add(new CardHistorico { CardId = Id, Etapa = novaEtapa, EntrouEm = agoraUtc });
        return true;
    }

    /// <summary>Histórico válido (sem excluídos), do mais antigo para o mais novo.</summary>
    public IReadOnlyList<CardHistorico> HistoricoOrdenado() =>
        Historico.Where(h => !h.IsDeleted).OrderBy(h => h.EntrouEm).ToList();

    /// <summary>Quando o card entrou na etapa atual (UTC).</summary>
    public DateTime EntrouNaEtapaAtualEm()
    {
        var ultima = Historico.Where(h => !h.IsDeleted).OrderBy(h => h.EntrouEm).LastOrDefault();
        return ultima?.EntrouEm ?? CreatedAt;
    }
}
