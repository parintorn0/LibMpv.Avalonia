namespace LibMpv;

public sealed class MpvException(int code, string message) : Exception(message)
{
    public int ErrorCode { get; } = code;
}