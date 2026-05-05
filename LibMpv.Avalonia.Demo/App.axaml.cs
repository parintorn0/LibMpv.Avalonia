using Avalonia;
using Avalonia.Controls.ApplicationLifetimes;
using Avalonia.Data.Core;
using Avalonia.Data.Core.Plugins;
using System.Linq;
using Avalonia.Markup.Xaml;
using LibMpv.Avalonia.Demo.ViewModels;
using LibMpv.Avalonia.Demo.Views;

namespace LibMpv.Avalonia.Demo;

public partial class App(string[] args) : Application
{
    public override void Initialize()
    {
        AvaloniaXamlLoader.Load(this);
    }

    public override void OnFrameworkInitializationCompleted()
    {
        if (ApplicationLifetime is IClassicDesktopStyleApplicationLifetime desktop)
        {
            desktop.MainWindow = new MainWindow
            {
                DataContext = new MainWindowViewModel(args),
            };
        }

        base.OnFrameworkInitializationCompleted();
    }
}