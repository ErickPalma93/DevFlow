using DevFlow.Domain.Entities;

namespace DevFlow.Application.Abstractions;

/// <summary>
/// Acesso aos cards do usuário atual. A implementação já filtra por dono e ignora excluídos.
/// Hoje é EF Core + SQLite; amanhã pode ser um cliente HTTP falando com uma API.
/// </summary>
public interface ICardRepository
{
    /// <summary>Todos os cards (com projetos, PRs, histórico e empresa).</summary>
    Task<List<Card>> ListarAsync(CancellationToken ct = default);

    Task<Card?> ObterAsync(Guid id, CancellationToken ct = default);

    Task AdicionarAsync(Card card, CancellationToken ct = default);

    /// <summary>Carrega o card, aplica a alteração e grava. Retorna false se não encontrou.</summary>
    Task<bool> AlterarAsync(Guid id, Action<Card> alteracao, CancellationToken ct = default);
}

/// <summary>Tabelas configuráveis (projetos e empresas).</summary>
public interface ICatalogoRepository
{
    Task<List<Projeto>> ListarProjetosAsync(CancellationToken ct = default);

    Task<List<Empresa>> ListarEmpresasAsync(CancellationToken ct = default);

    /// <summary>Procura pelo nome (sem diferenciar maiúsculas) e cria se não existir.</summary>
    Task<Empresa> ObterOuCriarEmpresaAsync(string nome, CancellationToken ct = default);
}
