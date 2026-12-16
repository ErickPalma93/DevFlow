namespace DevFlow.App;

// "Application" aqui seria confundido com o namespace DevFlow.Application, por isso o nome completo.
public partial class App : Microsoft.Maui.Controls.Application
{
    public App()
    {
        InitializeComponent();
    }

    protected override Window CreateWindow(IActivationState? activationState) =>
        new(new MainPage())
        {
            Title = "DevFlow",
            MinimumWidth = 960,
            MinimumHeight = 640,
        };
}
