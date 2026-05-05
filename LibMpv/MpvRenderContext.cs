using System;
using System.Runtime.InteropServices;
using LibMpv.Native;

namespace LibMpv;

public sealed class MpvRenderContext : IDisposable
{
    private IntPtr _ctx;
    private bool _disposed;

    // Keep delegates alive — GC must not collect them
    private readonly MpvRenderUpdateFn _updateCallback;
    private readonly MpvGetProcAddressFn _getProcAddressDelegate;

    [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
    private delegate IntPtr MpvGetProcAddressFn(IntPtr ctx, IntPtr name);

    public MpvRenderContext(MpvClient client, Func<string, IntPtr> getProcAddress, Action onUpdate)
    {
        _getProcAddressDelegate = (_, namePtr) =>
        {
            var name = Marshal.PtrToStringAnsi(namePtr) ?? "";
            return getProcAddress(name);
        };

        var glInitParams = new MpvOpenGlInitParams
        {
            GetProcAddress = Marshal.GetFunctionPointerForDelegate(_getProcAddressDelegate),
            GetProcAddressCtx = IntPtr.Zero,
        };

        // mpv_render_context_create expects mpv_render_param[] — a contiguous struct array
        // terminated by an entry with Type = Invalid (0)
        using var apiType = new CoTaskString("opengl");
        using var glInitParamsMem = new StructMem<MpvOpenGlInitParams>(glInitParams);

        var createParams = new MpvRenderParam[]
        {
            new() { Type = MpvRenderParamType.ApiType, Data = apiType.Ptr },
            new() { Type = MpvRenderParamType.OpenGlInitParams, Data = glInitParamsMem.Ptr },
            new() { Type = MpvRenderParamType.Invalid, Data = IntPtr.Zero },
        };

        using var createParamsMem = new StructArrayMem<MpvRenderParam>(createParams);

        int err = MpvNative.mpv_render_context_create(out _ctx, client.Handle, createParamsMem.Ptr);
        if (err < 0)
            throw new MpvException(err, $"Failed to create mpv render context: {err}");

        _updateCallback = _ => onUpdate();
        MpvNative.mpv_render_context_set_update_callback(_ctx, _updateCallback, IntPtr.Zero);
    }

    public void Render(int fboId, int width, int height)
    {
        if (_ctx == IntPtr.Zero) return;

        var fbo = new MpvOpenGlFbo
        {
            FboId = fboId,
            Width = width,
            Height = height,
            InternalFormat = 0,
        };

        int flipY = 1;

        using var fboMem = new StructMem<MpvOpenGlFbo>(fbo);
        using var flipYMem = new StructMem<int>(flipY);

        var renderParams = new MpvRenderParam[]
        {
            new() { Type = MpvRenderParamType.OpenGlFbo, Data = fboMem.Ptr },
            new() { Type = MpvRenderParamType.FlipY, Data = flipYMem.Ptr },
            new() { Type = MpvRenderParamType.Invalid, Data = IntPtr.Zero },
        };

        using var renderParamsMem = new StructArrayMem<MpvRenderParam>(renderParams);
        MpvNative.mpv_render_context_render(_ctx, renderParamsMem.Ptr);
    }

    public bool NeedsUpdate =>
        _ctx != IntPtr.Zero && (MpvNative.mpv_render_context_update(_ctx) & 1) != 0;

    public void Dispose()
    {
        if (_disposed) return;
        _disposed = true;
        if (_ctx == IntPtr.Zero) return;
        MpvNative.mpv_render_context_free(_ctx);
        _ctx = IntPtr.Zero;
    }
}

// ── Native memory helpers ────────────────────────────────────────────────────

/// <summary>Pins a single unmanaged struct on the heap.</summary>
internal sealed class StructMem<T> : IDisposable where T : struct
{
    public IntPtr Ptr { get; }

    public StructMem(T value)
    {
        Ptr = Marshal.AllocHGlobal(Marshal.SizeOf<T>());
        Marshal.StructureToPtr(value, Ptr, false);
    }

    public void Dispose() => Marshal.FreeHGlobal(Ptr);
}

/// <summary>Copies a managed struct array into a contiguous native block.</summary>
internal sealed class StructArrayMem<T> : IDisposable where T : struct
{
    public IntPtr Ptr { get; }
    private readonly int _byteSize;

    public StructArrayMem(T[] items)
    {
        int elemSize = Marshal.SizeOf<T>();
        _byteSize = elemSize * items.Length;
        Ptr = Marshal.AllocHGlobal(_byteSize);
        for (int i = 0; i < items.Length; i++)
            Marshal.StructureToPtr(items[i], Ptr + i * elemSize, false);
    }

    public void Dispose() => Marshal.FreeHGlobal(Ptr);
}

/// <summary>Allocates an ANSI string in unmanaged memory.</summary>
internal sealed class CoTaskString : IDisposable
{
    public IntPtr Ptr { get; }
    public CoTaskString(string s) => Ptr = Marshal.StringToCoTaskMemAnsi(s);
    public void Dispose() => Marshal.FreeCoTaskMem(Ptr);
}