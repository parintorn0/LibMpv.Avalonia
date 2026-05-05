using System.Runtime.InteropServices;

namespace LibMpv.Native;

[StructLayout(LayoutKind.Sequential)]
internal struct MpvEvent
{
    public MpvEventId EventId;
    public int        Error;
    public ulong      ReplyUserdata;
    public IntPtr     Data;
}

// Render API param types
internal enum MpvRenderParamType : int
{
    Invalid         = 0,
    ApiType         = 1,
    OpenGlInitParams = 2,
    OpenGlFbo       = 3,
    FlipY           = 4,
}

[StructLayout(LayoutKind.Sequential)]
internal struct MpvRenderParam
{
    public MpvRenderParamType Type;
    public IntPtr             Data;
}

[StructLayout(LayoutKind.Sequential)]
internal struct MpvOpenGlInitParams
{
    public IntPtr GetProcAddress;     // fn pointer
    public IntPtr GetProcAddressCtx;
}

[StructLayout(LayoutKind.Sequential)]
internal struct MpvOpenGlFbo
{
    public int FboId;
    public int Width;
    public int Height;
    public int InternalFormat; // 0 = default
}

[UnmanagedFunctionPointer(CallingConvention.Cdecl)]
internal delegate void MpvRenderUpdateFn(IntPtr callbackCtx);