namespace LibMpv.Native;

public enum MpvFormat : int
{
    None      = 0,
    String    = 1,
    OsdString = 2,
    Flag      = 3,
    Int64     = 4,
    Double    = 5,
}

public enum MpvEventId : int
{
    None            = 0,
    Shutdown        = 1,
    LogMessage      = 2,
    StartFile       = 6,
    EndFile         = 7,
    FileLoaded      = 8,
    VideoReconfig   = 17,
    Seek            = 20,
    PlaybackRestart = 21,
    PropertyChange  = 22,
    QueueOverflow   = 24,
}

public enum MpvEndFileReason : int
{
    Eof      = 0,
    Stop     = 2,
    Quit     = 3,
    Error    = 4,
    Redirect = 5,
}