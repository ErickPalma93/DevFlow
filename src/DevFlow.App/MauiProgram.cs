using CommunityToolkit.Maui;
using DevFlow.App.Services;
using DevFlow.Application;
using DevFlow.Application.Abstractions;
using DevFlow.Infrastructure;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;
using Microsoft.Maui.Storage;

namespace DevFlow.App;

public static class MauiProgram
{
    public static MauiApp CreateMauiApp()
    {
        var builder = MauiApp.CreateBuilder();
        builder
            .UseMauiApp<App>()
            .UseMauiCommunityToolkit();

        builder.Services.AddMauiBlazorWebView();
#if DEBUG
        builder.Services.AddBlazorWebViewDeveloperTools();
        builder.Logging.AddDebug();
#endif

        // appsettings.json vai embutido no app (Database:Provider = Sqlite).
        using (var json = typeof(MauiProgram).Assembly.GetManifestResourceStream("DevFlow.App.appsettings.json"))
        {
            if (json is not null)
                builder.Configuration.AddJsonStream(json);
        }
        var opcoesBanco = builder.Configuration.GetSection(DatabaseOptions.Secao).Get<DatabaseOptions>() ?? new DatabaseOptions();

        var caminhos = new CaminhosDoApp(FileSystem.AppDataDirectory);
        Directory.CreateDirectory(caminhos.PastaDados);

        builder.Services.AddSingleton(caminhos);
        builder.Services.AddDevFlowApplication();
        builder.Services.AddDevFlowInfrastructure(opcoesBanco, caminhos.CaminhoBanco);
        builder.Services.AddSingleton<IPlataformaService, MauiPlataformaService>();
        builder.Services.AddSingleton<AvisoService>();

        var app = builder.Build();

        // Aplica as migrations e o seed antes de abrir a tela.
        // Task.Run evita travar a thread da interface enquanto espera.
        try
        {
            var inicializador = app.Services.GetRequiredService<IDatabaseInitializer>();
            Task.Run(() => inicializador.InicializarAsync()).GetAwaiter().GetResult();
        }
        catch (Exception ex)
        {
            AppStatus.ErroInicializacao = ex.Message;
        }

        return app;
    }
}
