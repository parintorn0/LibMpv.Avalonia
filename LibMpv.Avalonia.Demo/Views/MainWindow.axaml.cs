using System;
using Avalonia.Controls;
using LibMpv.Avalonia.Demo.ViewModels;

namespace LibMpv.Avalonia.Demo.Views;

public partial class MainWindow : Window
{
    public MainWindow()
    {
        InitializeComponent();
    }

    private MainWindowViewModel? ViewModel => DataContext as MainWindowViewModel;

    private void VideoView_MpvInitialized(object? sender, MpvClient client)
        => ViewModel?.InitializeMpvClient(client);
    
    protected override void OnClosed(EventArgs e)
    {
        ViewModel?.Cleanup();
        base.OnClosed(e);
    }
}
