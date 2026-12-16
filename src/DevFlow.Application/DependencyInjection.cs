using DevFlow.Application.Services;
using Microsoft.Extensions.DependencyInjection;

namespace DevFlow.Application;

public static class DependencyInjection
{
    /// <summary>Registra os serviços (casos de uso) usados pela UI.</summary>
    public static IServiceCollection AddDevFlowApplication(this IServiceCollection services)
    {
        services.AddTransient<ICardService, CardService>();
        services.AddTransient<ICatalogoService, CatalogoService>();
        services.AddTransient<IAnaliseService, AnaliseService>();
        services.AddTransient<IRelatorioService, RelatorioService>();
        return services;
    }
}
