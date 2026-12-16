namespace DevFlow.App.Services;

/// <summary>Mensagens curtas no canto da tela ("Card salvo.", erros etc.).</summary>
public sealed class AvisoService
{
    private int _versao;

    public event Action? Mudou;

    public string? Texto { get; private set; }
    public bool Erro { get; private set; }

    public void Sucesso(string texto) => _ = MostrarAsync(texto, erro: false);

    public void Falha(string texto) => _ = MostrarAsync(texto, erro: true);

    public void Fechar()
    {
        Texto = null;
        Mudou?.Invoke();
    }

    private async Task MostrarAsync(string texto, bool erro)
    {
        var versao = ++_versao;
        Texto = texto;
        Erro = erro;
        Mudou?.Invoke();

        await Task.Delay(erro ? 7000 : 3000);
        if (versao == _versao)
            Fechar();
    }
}
