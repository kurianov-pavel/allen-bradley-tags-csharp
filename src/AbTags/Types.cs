using libplctag;

namespace AbTags;

/// <summary>Writes and reads back one tag of each kind the simulator offers.</summary>
public static class Types
{
    public static async Task RunAsync()
    {
        // DINT: a 32-bit signed integer, the workhorse type of a Logix PLC.
        using Tag count = Plc.Tag("Count");
        await count.InitializeAsync();          // connects and does the first read
        count.SetInt32(0, 42);                  // changes the local buffer only
        await count.WriteAsync();               // sends the buffer to the PLC
        await count.ReadAsync();
        Console.WriteLine($"Count   (DINT)   = {count.GetInt32(0)}");

        // REAL: a 32-bit float.
        using Tag speed = Plc.Tag("Speed");
        await speed.InitializeAsync();
        speed.SetFloat32(0, 12.5f);
        await speed.WriteAsync();
        await speed.ReadAsync();
        Console.WriteLine($"Speed   (REAL)   = {speed.GetFloat32(0)}");

        // Flags packed into a DINT: bit 3 is set, the other 31 bits are left as they were.
        using Tag flags = Plc.Tag("Flags");
        await flags.InitializeAsync();
        flags.SetBit(3, true);
        await flags.WriteAsync();
        await flags.ReadAsync();
        Console.WriteLine($"Flags   (DINT)   = {flags.GetInt32(0)}, bit 3 = {flags.GetBit(3)}");

        // STRING: a 4-byte length followed by 82 characters.
        using Tag name = Plc.Tag("Name");
        await name.InitializeAsync();
        name.SetString(0, "Line 3");
        await name.WriteAsync();
        await name.ReadAsync();
        Console.WriteLine($"Name    (STRING) = '{name.GetString(0)}' ({name.GetSize()} bytes on the wire)");

        // A whole array in one tag. The offset is in bytes, so element i of a DINT array is at i * 4.
        using Tag data = Plc.Tag("Data", elementCount: 100);
        await data.InitializeAsync();
        for (int i = 0; i < 100; i++) data.SetInt32(i * 4, i * i);
        await data.WriteAsync();
        await data.ReadAsync();
        Console.WriteLine($"Data    (DINT[100]) = {data.GetInt32(0)}, {data.GetInt32(4)}, {data.GetInt32(8)} ... {data.GetInt32(99 * 4)}");

        // One element of that array, addressed by name.
        using Tag element = Plc.Tag("Data[7]");
        await element.InitializeAsync();
        Console.WriteLine($"Data[7]             = {element.GetInt32(0)}");

        // Five elements starting at index 10.
        using Tag slice = Plc.Tag("Data[10]", elementCount: 5);
        await slice.InitializeAsync();
        Console.WriteLine($"Data[10..14]        = {string.Join(", ", Enumerable.Range(0, 5).Select(i => slice.GetInt32(i * 4)))}");
    }
}
