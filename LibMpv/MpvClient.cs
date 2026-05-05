using System;
using System.Globalization;
using System.Runtime.InteropServices;
using System.Threading;
using LibMpv.Native;

namespace LibMpv;

public sealed class MpvClient : IDisposable
{
    private IntPtr _handle;
    private Thread? _eventThread;
    private volatile bool _running;
    private bool _disposed;

    public event EventHandler?         FileLoaded;
    public event EventHandler?         Shutdown;
    public event EventHandler<int>?    EndFile;
    public event EventHandler<string>? PropertyChanged;

    public MpvClient()
    {
        _handle = MpvNative.mpv_create();
        if (_handle == IntPtr.Zero)
            throw new MpvException(-1, "Failed to create mpv context.");
    }

    // ── Setup (call before Initialize) ──────────────────────────────────────

    public void SetWid(IntPtr windowHandle)
    {
        long wid = windowHandle.ToInt64();
        CheckError(MpvNative.mpv_set_option(_handle, MpvNative.ToUtf8("wid"), MpvFormat.Int64, ref wid));
    }

    public void SetOptionString(string name, string value) =>
        CheckError(MpvNative.mpv_set_option_string(_handle, MpvNative.ToUtf8(name), MpvNative.ToUtf8(value)));

    public void Initialize()
    {
        CheckError(MpvNative.mpv_initialize(_handle));
        _running = true;
        _eventThread = new Thread(EventLoop) { IsBackground = true, Name = "mpv-events" };
        _eventThread.Start();
    }

    // ── Properties ───────────────────────────────────────────────────────────

    public void SetPropertyString(string name, string value) =>
        CheckError(MpvNative.mpv_set_property_string(_handle, MpvNative.ToUtf8(name), MpvNative.ToUtf8(value)));

    public string? GetPropertyString(string name)
    {
        var ptr = IntPtr.Zero;
        int err = MpvNative.mpv_get_property(_handle, MpvNative.ToUtf8(name), MpvFormat.String, ref ptr);
        if (err < 0 || ptr == IntPtr.Zero) return null;
        try     { return Marshal.PtrToStringUTF8(ptr); }
        finally { MpvNative.mpv_free(ptr); }
    }

    public void ObserveProperty(string name, MpvFormat format = MpvFormat.String) =>
        MpvNative.mpv_observe_property(_handle, 0, MpvNative.ToUtf8(name), format);

    public double Duration      => ParseDouble(GetPropertyString("duration"));
    public double Position      => ParseDouble(GetPropertyString("time-pos"));
    public bool   IsPaused      => GetPropertyString("pause") == "yes";
    public int    PlaylistCount => int.TryParse(GetPropertyString("playlist/count"), out var c) ? c : 0;
    public int    PlaylistPos   => int.TryParse(GetPropertyString("playlist-pos"), out var p) ? p : -1;

    // ── Commands ─────────────────────────────────────────────────────────────

    public void Command(params string[] args)
    {
        var ptrs = new IntPtr[args.Length + 1];
        for (int i = 0; i < args.Length; i++)
            ptrs[i] = Marshal.StringToCoTaskMemUTF8(args[i]);
        ptrs[args.Length] = IntPtr.Zero;

        try     { CheckError(MpvNative.mpv_command(_handle, ptrs)); }
        finally
        {
            foreach (var ptr in ptrs)
                if (ptr != IntPtr.Zero)
                    Marshal.FreeCoTaskMem(ptr);
        }
    }

    public void LoadFile(string path, string mode = "replace") => Command("loadfile", path, mode);
    public void Play()          => SetPropertyString("pause", "no");
    public void Pause()         => SetPropertyString("pause", "yes");
    public void Stop()          => Command("stop");
    public void TogglePause()   => Command("cycle", "pause");
    public void PlaylistNext()  => Command("playlist-next");
    public void PlaylistPrev()  => Command("playlist-prev");
    public void PlaylistPlay(int index) => SetPropertyString("playlist-pos", index.ToString());
    public void PlaylistRemove(int index) => Command("playlist-remove", index.ToString());
    public void PlaylistClear() => Command("playlist-clear");

    public string? GetPlaylistFilename(int index) => GetPropertyString($"playlist/{index}/filename");

    public void Seek(double seconds, bool absolute = false) =>
        Command("seek", seconds.ToString("F3", CultureInfo.InvariantCulture), absolute ? "absolute" : "relative");

    // ── Event loop ───────────────────────────────────────────────────────────

    private void EventLoop()
    {
        while (_running)
        {
            var ptr = MpvNative.mpv_wait_event(_handle, 1.0);
            if (ptr == IntPtr.Zero) continue;

            var ev = Marshal.PtrToStructure<MpvEvent>(ptr);
            switch (ev.EventId)
            {
                case MpvEventId.FileLoaded:
                    FileLoaded?.Invoke(this, EventArgs.Empty);
                    break;
                case MpvEventId.EndFile:
                    EndFile?.Invoke(this, ev.Error);
                    break;
                case MpvEventId.Shutdown:
                    _running = false;
                    Shutdown?.Invoke(this, EventArgs.Empty);
                    break;
                case MpvEventId.PropertyChange when ev.Data != IntPtr.Zero:
                    var namePtr = Marshal.ReadIntPtr(ev.Data);
                    PropertyChanged?.Invoke(this, Marshal.PtrToStringUTF8(namePtr) ?? "");
                    break;
            }
        }
    }

    // ── Helpers ──────────────────────────────────────────────────────────────

    private static double ParseDouble(string? value) =>
        double.TryParse(value, NumberStyles.Any, CultureInfo.InvariantCulture, out var d) ? d : 0;

    private void CheckError(int code)
    {
        if (code >= 0) return;
        var msg = Marshal.PtrToStringUTF8(MpvNative.mpv_error_string(code)) ?? $"error {code}";
        throw new MpvException(code, $"mpv error {code}: {msg}");
    }

    // ── Dispose ──────────────────────────────────────────────────────────────

    public void Dispose()
    {
        if (_disposed) return;
        _disposed = true;
        _running = false;
        _eventThread?.Join(1000);
        if (_handle == IntPtr.Zero) return;
        MpvNative.mpv_terminate_destroy(_handle);
        _handle = IntPtr.Zero;
    }

    /// <summary>Internal mpv handle — needed by MpvRenderContext.</summary>
    internal IntPtr Handle => _handle;
}