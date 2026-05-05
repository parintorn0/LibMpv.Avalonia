using System;
using System.Collections.ObjectModel;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Platform;
using Avalonia.Threading;

namespace LibMpv.Avalonia.Controls;

public sealed class MpvVideoView : NativeControlHost
{
    public static readonly StyledProperty<bool> IsPlayingProperty =
        AvaloniaProperty.Register<MpvVideoView, bool>(nameof(IsPlaying));

    public static readonly StyledProperty<double> DurationProperty =
        AvaloniaProperty.Register<MpvVideoView, double>(nameof(Duration));

    public static readonly StyledProperty<double> PositionProperty =
        AvaloniaProperty.Register<MpvVideoView, double>(nameof(Position));

    public static readonly StyledProperty<ObservableCollection<string>?> PlaylistProperty =
        AvaloniaProperty.Register<MpvVideoView, ObservableCollection<string>?>(nameof(Playlist));

    public static readonly StyledProperty<int> PlaylistPositionProperty =
        AvaloniaProperty.Register<MpvVideoView, int>(nameof(PlaylistPosition), -1);

    private bool _updatingFromMpv;

    public bool IsPlaying
    {
        get => GetValue(IsPlayingProperty);
        set => SetValue(IsPlayingProperty, value);
    }

    public double Duration
    {
        get => GetValue(DurationProperty);
        set => SetValue(DurationProperty, value);
    }

    public double Position
    {
        get => GetValue(PositionProperty);
        set => SetValue(PositionProperty, value);
    }

    public ObservableCollection<string>? Playlist
    {
        get => GetValue(PlaylistProperty);
        set => SetValue(PlaylistProperty, value);
    }

    public int PlaylistPosition
    {
        get => GetValue(PlaylistPositionProperty);
        set => SetValue(PlaylistPositionProperty, value);
    }

    public MpvClient? Client { get; private set; }

    public event EventHandler<MpvClient>? MpvInitialized;

    static MpvVideoView()
    {
        IsPlayingProperty.Changed.AddClassHandler<MpvVideoView>(OnIsPlayingChanged);
        PositionProperty.Changed.AddClassHandler<MpvVideoView>(OnPositionChanged);
        PlaylistPositionProperty.Changed.AddClassHandler<MpvVideoView>(OnPlaylistPositionChanged);
    }

    private static void OnIsPlayingChanged(MpvVideoView view, AvaloniaPropertyChangedEventArgs e)
    {
        if (view.Client is null || view._updatingFromMpv) return;

        var isPlaying = (bool)e.NewValue!;
        if (isPlaying)
            view.Client.Play();
        else
            view.Client.Pause();
    }

    private static void OnPositionChanged(MpvVideoView view, AvaloniaPropertyChangedEventArgs e)
    {
        if (view.Client is null || view._updatingFromMpv) return;

        var position = (double)e.NewValue!;
        view.Client.Seek(position, absolute: true);
    }

    private static void OnPlaylistPositionChanged(MpvVideoView view, AvaloniaPropertyChangedEventArgs e)
    {
        if (view.Client is null || view._updatingFromMpv) return;

        var index = (int)e.NewValue!;
        if (index >= 0)
            view.Client.PlaylistPlay(index);
    }

    protected override IPlatformHandle CreateNativeControlCore(IPlatformHandle parent)
    {
        var handle = base.CreateNativeControlCore(parent);
        InitializeMpv(handle.Handle);
        return handle;
    }

    protected override void DestroyNativeControlCore(IPlatformHandle control)
    {
        Client?.Dispose();
        Client = null;
        base.DestroyNativeControlCore(control);
    }

    private void RefreshPlaylist()
    {
        if (Client is null || Playlist is null) return;

        var count = Client.PlaylistCount;
        Playlist.Clear();
        for (var i = 0; i < count; i++)
            Playlist.Add(Client.GetPlaylistFilename(i) ?? $"[{i}]");

        PlaylistPosition = Client.PlaylistPos;
    }

    private void InitializeMpv(IntPtr nativeHandle)
    {
        if (nativeHandle == IntPtr.Zero) return;

        var client = new MpvClient();
        client.SetOptionString("force-window", "no");
        client.SetOptionString("terminal", "no");
        client.SetOptionString("input-default-bindings", "no");
        client.SetOptionString("input-vo-keyboard", "no");
        client.SetOptionString("hwdec", "no");
        client.SetWid(nativeHandle);
        client.SetOptionString("vo", "x11");
        client.Initialize();

        client.FileLoaded += (_, _) =>
        {
            Dispatcher.UIThread.Post(() =>
            {
                _updatingFromMpv = true;
                Duration = client.Duration;
                RefreshPlaylist();
                _updatingFromMpv = false;
            });
        };

        client.PropertyChanged += (_, prop) =>
        {
            switch (prop)
            {
                case "pause":
                    Dispatcher.UIThread.Post(() =>
                    {
                        _updatingFromMpv = true;
                        IsPlaying = !client.IsPaused;
                        _updatingFromMpv = false;
                    });
                    break;
                case "time-pos":
                    Dispatcher.UIThread.Post(() =>
                    {
                        _updatingFromMpv = true;
                        Position = client.Position;
                        _updatingFromMpv = false;
                    });
                    break;
                case "playlist-pos":
                    Dispatcher.UIThread.Post(() =>
                    {
                        _updatingFromMpv = true;
                        PlaylistPosition = client.PlaylistPos;
                        _updatingFromMpv = false;
                    });
                    break;
                case "playlist-count":
                    Dispatcher.UIThread.Post(() =>
                    {
                        _updatingFromMpv = true;
                        RefreshPlaylist();
                        _updatingFromMpv = false;
                    });
                    break;
            }
        };

        client.ObserveProperty("pause");
        client.ObserveProperty("time-pos");
        client.ObserveProperty("playlist-pos");
        client.ObserveProperty("playlist-count");

        Client = client;
        MpvInitialized?.Invoke(this, client);
    }
}
