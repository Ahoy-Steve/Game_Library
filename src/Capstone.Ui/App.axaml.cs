using Avalonia;
using Avalonia.Controls.ApplicationLifetimes;
using Avalonia.Markup.Xaml;
using Capstone.Core.Json;
using Capstone.Core.Storage;
using Capstone.Core.ViewModels;

namespace Capstone.Ui;

public partial class App : Application
{
    public override void Initialize()
    {
        AvaloniaXamlLoader.Load(this);
    }

    public override void OnFrameworkInitializationCompleted()
    {
        if (ApplicationLifetime is IClassicDesktopStyleApplicationLifetime desktop)
        {
            var library = new GameLibrary();
            desktop.MainWindow = new MainWindow { DataContext = new CatalogueViewModel(library) };
            _ = FillAsync(library);
        }

        base.OnFrameworkInitializationCompleted();
    }
    
    private static async Task FillAsync(GameLibrary library)
    {
        try
        {
            await GameSeed.FillAsync(library, Path.Combine(AppContext.BaseDirectory, "data", "games.json"), Console.WriteLine);
        }
        catch (Exception ex) when (ex is IOException or InvalidDataException)
        {
            Console.WriteLine($"Could not load the games: {ex.Message}");
        }
    }
}