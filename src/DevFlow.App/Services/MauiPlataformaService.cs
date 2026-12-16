using System.Diagnostics;
using System.Text;
using CommunityToolkit.Maui.Storage;
using Microsoft.Maui.ApplicationModel;
using Microsoft.Maui.ApplicationModel.DataTransfer;
using Microsoft.Maui.Devices;
using Microsoft.Maui.Storage;

namespace DevFlow.App.Services;

public sealed class MauiPlataformaService(CaminhosDoApp caminhos) : IPlataformaService
{
    public string PastaDados => caminhos.PastaDados;
    public string CaminhoBanco => caminhos.CaminhoBanco;
    public string Versao => AppInfo.Current.VersionString;

    public Task AbrirLinkAsync(string url) => Launcher.Default.OpenAsync(new Uri(url));

    public Task CopiarTextoAsync(string texto) => Clipboard.Default.SetTextAsync(texto);

    public async Task<string?> SalvarArquivoAsync(string nomeSugerido, string conteudo, CancellationToken ct = default)
    {
        // UTF-8 com BOM: acentos aparecem certos em qualquer editor do Windows.
        var bytes = Encoding.UTF8.GetPreamble().Concat(Encoding.UTF8.GetBytes(conteudo)).ToArray();
        using var stream = new MemoryStream(bytes);
        var resultado = await FileSaver.Default.SaveAsync(nomeSugerido, stream, ct);
        return resultado.IsSuccessful ? resultado.FilePath : null;
    }

    public async Task<string?> LerArquivoJsonAsync(CancellationToken ct = default)
    {
        var tipos = new FilePickerFileType(new Dictionary<DevicePlatform, IEnumerable<string>>
        {
            [DevicePlatform.WinUI] = [".json"],
            [DevicePlatform.MacCatalyst] = ["public.json"],
            [DevicePlatform.Android] = ["application/json"],
        });
        var arquivo = await FilePicker.Default.PickAsync(new PickOptions { PickerTitle = "Escolha o backup do DevFlow (.json)", FileTypes = tipos });
        if (arquivo is null)
            return null;

        await using var stream = await arquivo.OpenReadAsync();
        using var leitor = new StreamReader(stream, Encoding.UTF8, detectEncodingFromByteOrderMarks: true);
        return await leitor.ReadToEndAsync(ct);
    }

    public async Task AbrirPastaDadosAsync()
    {
#if WINDOWS
        Process.Start(new ProcessStartInfo("explorer.exe", $"\"{PastaDados}\"") { UseShellExecute = true });
        await Task.CompletedTask;
#else
        await Launcher.Default.OpenAsync(new Uri("file://" + PastaDados));
#endif
    }

    public async Task<string> SalvarCopiaDeSegurancaAsync(string nomeArquivo, string conteudo)
    {
        Directory.CreateDirectory(caminhos.PastaBackups);
        var caminho = Path.Combine(caminhos.PastaBackups, nomeArquivo);
        await File.WriteAllTextAsync(caminho, conteudo, Encoding.UTF8);
        return caminho;
    }
}
