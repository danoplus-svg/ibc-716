using Avalonia;
using Avalonia.Controls.ApplicationLifetimes;
using Avalonia.Markup.Xaml;
using Ibc716Utility.Data;
using Ibc716Utility.Desktop.Views;

namespace Ibc716Utility.Desktop;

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
            var repo = new ProfileRepository();
            desktop.MainWindow = new MainWindow(repo);
        }

        base.OnFrameworkInitializationCompleted();
    }
}
