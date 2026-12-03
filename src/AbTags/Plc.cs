using libplctag;

namespace AbTags;

/// <summary>Where the PLC is and how to reach it. One place, so every tag is created the same way.</summary>
public static class Plc
{
    public const string Gateway = "127.0.0.1"; // IP address of the PLC (here: the simulator)
    public const string Path = "1,0";          // backplane 1, slot 0: where the CPU sits in a ControlLogix rack

    /// <summary>Creates a tag handle. Nothing is sent to the PLC until Initialize or InitializeAsync.</summary>
    public static Tag Tag(string name, int elementCount = 1, TimeSpan? timeout = null) => new()
    {
        Name = name,
        Gateway = Gateway,
        Path = Path,
        PlcType = PlcType.ControlLogix,
        Protocol = Protocol.ab_eip,
        ElementCount = elementCount,
        Timeout = timeout ?? TimeSpan.FromSeconds(5)
    };
}
