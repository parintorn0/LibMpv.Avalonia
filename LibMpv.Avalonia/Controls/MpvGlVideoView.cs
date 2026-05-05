using System;
using System.Runtime.InteropServices;
using global::Avalonia;
using global::Avalonia.Collections;
using global::Avalonia.Controls;
using global::Avalonia.OpenGL;
using global::Avalonia.OpenGL.Controls;
using global::Avalonia.Threading;
using LibMpv;
using LibMpv.Native;

namespace LibMpv.Avalonia.Controls;

public sealed class MpvGlVideoView : OpenGlControlBase
{
    public static readonly StyledProperty<bool> IsPlayingProperty =
        AvaloniaProperty.Register<MpvGlVideoView, bool>(nameof(IsPlaying));

    public static readonly StyledProperty<double> DurationProperty =
        AvaloniaProperty.Register<MpvGlVideoView, double>(nameof(Duration));

    public static readonly StyledProperty<double> PositionProperty =
        AvaloniaProperty.Register<MpvGlVideoView, double>(nameof(Position));

    public static readonly StyledProperty<AvaloniaList<string>?> PlaylistProperty =
        AvaloniaProperty.Register<MpvGlVideoView, AvaloniaList<string>?>(nameof(Playlist));

    public static readonly StyledProperty<int> PlaylistPositionProperty =
        AvaloniaProperty.Register<MpvGlVideoView, int>(nameof(PlaylistPosition), -1);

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

    public AvaloniaList<string>? Playlist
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

    private MpvRenderContext? _renderCtx;
    private bool _updatingFromMpv;

    static MpvGlVideoView()
    {
        IsPlayingProperty.Changed.AddClassHandler<MpvGlVideoView>(OnIsPlayingChanged);
        PositionProperty.Changed.AddClassHandler<MpvGlVideoView>(OnPositionChanged);
        PlaylistPositionProperty.Changed.AddClassHandler<MpvGlVideoView>(OnPlaylistPositionChanged);
    }

    private static void OnIsPlayingChanged(MpvGlVideoView view, AvaloniaPropertyChangedEventArgs e)
    {
        if (view.Client is null || view._updatingFromMpv) return;
        if ((bool)e.NewValue!) view.Client.Play();
        else view.Client.Pause();
    }

    private static void OnPositionChanged(MpvGlVideoView view, AvaloniaPropertyChangedEventArgs e)
    {
        if (view.Client is null || view._updatingFromMpv) return;
        view.Client.Seek((double)e.NewValue!, absolute: true);
    }

    private static void OnPlaylistPositionChanged(MpvGlVideoView view, AvaloniaPropertyChangedEventArgs e)
    {
        if (view.Client is null || view._updatingFromMpv) return;
        var idx = (int)e.NewValue!;
        if (idx >= 0) view.Client.PlaylistPlay(idx);
    }

    // ── OpenGL lifecycle ─────────────────────────────────────────────────────

    protected override void OnOpenGlInit(GlInterface gl)
    {
        var client = new MpvClient();
        client.SetOptionString("force-window", "no");
        client.SetOptionString("terminal", "no");
        client.SetOptionString("input-default-bindings", "no");
        client.SetOptionString("input-vo-keyboard", "no");
        client.SetOptionString("vo", "libmpv");
        client.SetOptionString("hwdec", "no");
        client.Initialize();

        _renderCtx = new MpvRenderContext(
            client,
            fnName => gl.GetProcAddress(fnName),
            onUpdate: () => Dispatcher.UIThread.Post(RequestNextFrameRendering));

        SubscribeToClient(client);
        Client = client;
        MpvInitialized?.Invoke(this, client);
    }

    protected override void OnOpenGlRender(GlInterface gl, int fb)
    {
        if (_renderCtx is null) return;

        var width = (int)Bounds.Width;
        var height = (int)Bounds.Height;
        if (width <= 0 || height <= 0) return;

        _renderCtx.Render(fb, width, height);
    }

    protected override void OnOpenGlDeinit(GlInterface gl)
    {
        _renderCtx?.Dispose();
        _renderCtx = null;
        Client?.Dispose();
        Client = null;
    }

    // ── Client event subscriptions ───────────────────────────────────────────

    private void SubscribeToClient(MpvClient client)
    {
        client.FileLoaded += (_, _) =>
            Dispatcher.UIThread.Post(() =>
            {
                _updatingFromMpv = true;
                Duration = client.Duration;
                RefreshPlaylist(client);
                _updatingFromMpv = false;
            });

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
                        RefreshPlaylist(client);
                        _updatingFromMpv = false;
                    });
                    break;
            }
        };

        client.ObserveProperty("pause");
        client.ObserveProperty("time-pos");
        client.ObserveProperty("playlist-pos");
        client.ObserveProperty("playlist-count");
    }

    private void RefreshPlaylist(MpvClient client)
    {
        if (Playlist is null) return;
        var count = client.PlaylistCount;
        Playlist.Clear();
        for (var i = 0; i < count; i++)
            Playlist.Add(client.GetPlaylistFilename(i) ?? $"[{i}]");
        PlaylistPosition = client.PlaylistPos;
    }
}