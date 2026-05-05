using System.Collections.ObjectModel;
using System.Linq;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

namespace LibMpv.Avalonia.Demo.ViewModels;

public partial class MainWindowViewModel : ViewModelBase
{
    private MpvClient? _mpvClient;
    private readonly string[] _filePaths = [];

    public MainWindowViewModel()
    {
    }

    public MainWindowViewModel(string[]? filePaths)
    {
        _filePaths = filePaths ?? [];
    }

    [ObservableProperty] private double _position;

    [ObservableProperty] private double _duration = 100;

    [ObservableProperty] private bool _isPlaying;

    [ObservableProperty] private ObservableCollection<string> _playlist = [];

    [ObservableProperty] private int _playlistPosition = -1;

    [ObservableProperty] private uint _windowWidth;
    [ObservableProperty] private uint _windowHeight;
    
    public void InitializeMpvClient(MpvClient client)
    {
        _mpvClient = client;

        for (var i = 0; i < _filePaths.Length; i++)
        {
            if (!string.IsNullOrWhiteSpace(_filePaths[i]))
                _mpvClient.LoadFile(_filePaths[i], i == 0 ? "replace" : "append");
        }
    }

    [RelayCommand]
    private void TogglePlayPause()
    {
        _mpvClient?.TogglePause();
    }

    [RelayCommand]
    private void Stop()
    {
        _mpvClient?.Stop();
        IsPlaying = false;
    }

    [RelayCommand]
    private void LoadFile(string path)
    {
        if (!string.IsNullOrWhiteSpace(path))
            _mpvClient?.LoadFile(path);
    }

    [RelayCommand]
    private void AppendFile(string path)
    {
        if (!string.IsNullOrWhiteSpace(path))
            _mpvClient?.LoadFile(path, "append");
    }

    [RelayCommand]
    private void PlaylistNext()
    {
        _mpvClient?.PlaylistNext();
    }

    [RelayCommand]
    private void PlaylistPrev()
    {
        _mpvClient?.PlaylistPrev();
    }

    public void Cleanup()
    {
        _mpvClient?.Dispose();
        _mpvClient = null;
    }
}