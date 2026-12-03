using System.Buffers.Binary;
using System.Diagnostics;
using libplctag;

namespace AbTags;

/// <summary>Reads the same 100 DINT values in different ways and times each full scan.</summary>
public static class Bench
{
    public const int ValueCount = 100;

    public static readonly string[] Methods = ["onebyone", "unpacked", "packed", "array", "arraybuffer"];

    public sealed record Result(string Method, int Scans, double AverageMs, double P95Ms, double MaxMs)
    {
        public double ScansPerSecond => 1000.0 / AverageMs;
    }

    /// <summary>Writes known values first, so every scan can be checked: Tag{i} = i and Data[i-1] = i.</summary>
    public static async Task PrepareAsync()
    {
        using Tag data = Plc.Tag("Data", ValueCount);
        await data.InitializeAsync();
        for (int i = 0; i < ValueCount; i++) data.SetInt32(i * 4, i + 1);
        await data.WriteAsync();

        for (int i = 1; i <= ValueCount; i++)
        {
            using Tag tag = Plc.Tag($"Tag{i}");
            await tag.InitializeAsync();
            tag.SetInt32(0, i);
            await tag.WriteAsync();
        }
    }

    /// <summary>Runs one method: a few warm-up scans, then the timed ones.</summary>
    public static async Task<Result> RunAsync(string method, int scans, int warmUpScans = 5)
    {
        (string title, Tag[] tags, Func<Task> scan) = await CreateAsync(method);
        try
        {
            for (int i = 0; i < warmUpScans; i++) await scan();

            var times = new double[scans];
            for (int i = 0; i < scans; i++)
            {
                long start = Stopwatch.GetTimestamp();
                await scan();
                times[i] = Stopwatch.GetElapsedTime(start).TotalMilliseconds;
            }

            if (scans == 0) return new Result(title, 0, 0, 0, 0);
            Array.Sort(times);
            return new Result(title, scans, times.Average(), times[(int)Math.Ceiling(0.95 * scans) - 1], times[^1]);
        }
        finally
        {
            foreach (Tag tag in tags) tag.Dispose();
        }
    }

    private static async Task<(string Title, Tag[] Tags, Func<Task> Scan)> CreateAsync(string method)
    {
        switch (method)
        {
            // 100 separate tags, read one after another: one request, one answer, repeat.
            case "onebyone":
            {
                Tag[] tags = await CreateSeparateTagsAsync(allowPacking: true);
                return ("100 tags, one by one", tags, async () =>
                {
                    foreach (Tag tag in tags) await tag.ReadAsync();
                    Check(tags);
                });
            }

            // 100 separate tags, all reads started together, each request in its own packet.
            case "unpacked":
            {
                Tag[] tags = await CreateSeparateTagsAsync(allowPacking: false);
                return ("100 tags, all at once, packing off", tags, async () =>
                {
                    await Task.WhenAll(tags.Select(tag => tag.ReadAsync()));
                    Check(tags);
                });
            }

            // The same, but the library may put many requests into one packet.
            case "packed":
            {
                Tag[] tags = await CreateSeparateTagsAsync(allowPacking: true);
                return ("100 tags, all at once, packing on", tags, async () =>
                {
                    await Task.WhenAll(tags.Select(tag => tag.ReadAsync()));
                    Check(tags);
                });
            }

            // One array tag with 100 elements, each value taken with its own GetInt32 call.
            case "array":
            {
                Tag data = Plc.Tag("Data", ValueCount);
                await data.InitializeAsync();
                return ("1 array of 100, GetInt32 per value", [data], async () =>
                {
                    await data.ReadAsync();
                    for (int i = 0; i < ValueCount; i++) Expect("Data", i, data.GetInt32(i * 4));
                });
            }

            // The same array, but the whole buffer is copied out once and decoded in C#.
            case "arraybuffer":
            {
                Tag data = Plc.Tag("Data", ValueCount);
                await data.InitializeAsync();
                var buffer = new byte[ValueCount * 4];
                return ("1 array of 100, GetBuffer once", [data], async () =>
                {
                    await data.ReadAsync();
                    data.GetBuffer(buffer);
                    for (int i = 0; i < ValueCount; i++)
                        Expect("Data", i, BinaryPrimitives.ReadInt32LittleEndian(buffer.AsSpan(i * 4)));
                });
            }

            default:
                throw new ArgumentException($"Unknown method '{method}'. Use one of: {string.Join(", ", Methods)}");
        }
    }

    private static async Task<Tag[]> CreateSeparateTagsAsync(bool allowPacking)
    {
        var tags = new Tag[ValueCount];
        for (int i = 0; i < ValueCount; i++)
        {
            tags[i] = Plc.Tag($"Tag{i + 1}");
            tags[i].AllowPacking = allowPacking;
            await tags[i].InitializeAsync();
        }
        return tags;
    }

    private static void Check(Tag[] tags)
    {
        for (int i = 0; i < tags.Length; i++) Expect("Tag", i, tags[i].GetInt32(0));
    }

    // A benchmark that reads wrong values fast is worthless, so every value of every scan is checked.
    private static void Expect(string what, int index, int value)
    {
        if (value != index + 1)
            throw new InvalidDataException($"{what} #{index + 1} = {value}, expected {index + 1}");
    }
}
