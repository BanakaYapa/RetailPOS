using Avalonia;
using Avalonia.Controls.ApplicationLifetimes;
using Avalonia.Markup.Xaml;
using POS.Core.Data;
using POS.Desktop.Services;
using POS.Desktop.Views;

namespace POS.Desktop;

public partial class App : Application
{
    public override void Initialize()
    {
        AvaloniaXamlLoader.Load(this);
        ThemeService.Initialize();
    }

    public override void OnFrameworkInitializationCompleted()
    {
        // Ensure database and default seed users exist right when the app launches
        using (var context = new PosDbContext())
        {
            context.EnsureSeedData();
        }

        if (ApplicationLifetime is IClassicDesktopStyleApplicationLifetime desktop)
        {
            desktop.MainWindow = new MainWindow { DataContext = new POS.Desktop.ViewModels.ShellViewModel() };
        }

        base.OnFrameworkInitializationCompleted();
    }
}