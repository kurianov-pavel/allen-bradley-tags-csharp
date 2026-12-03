using System.Diagnostics;
using libplctag;

namespace AbTags;

/// <summary>Shows what the client sees when the PLC does not behave.</summary>
public static class Faults
{
    public static Task RunAsync(string which) => which switch
    {
        "slow" => SlowAsync(),
        "missing" => MissingAsync(),
        "restart" => RestartAsync(),
        _ => throw new ArgumentException("Use one of: slow, missing, restart")
    };

    /// <summary>Run the simulator with --delay=500: every answer comes half a second late.</summary>
    private static async Task SlowAsync()
    {
        using Tag impatient = Plc.Tag("Count", timeout: TimeSpan.FromSeconds(1));
        await ReportAsync("Initialize, timeout 1 s", () => impatient.InitializeAsync());

        // Connecting takes several round trips, so it needs far more than one answer's worth of time.
        using Tag patient = Plc.Tag("Count", timeout: TimeSpan.FromSeconds(10));
        await ReportAsync("Initialize, timeout 10 s", () => patient.InitializeAsync());
        await ReportAsync("Read, timeout 10 s", () => patient.ReadAsync());

        patient.Timeout = TimeSpan.FromMilliseconds(200);
        await ReportAsync("Read, timeout 200 ms", () => patient.ReadAsync());
        patient.Timeout = TimeSpan.FromSeconds(10);
        await ReportAsync("Read again, timeout 10 s", () => patient.ReadAsync());
    }

    /// <summary>A tag name the PLC does not have.</summary>
    private static async Task MissingAsync()
    {
        using Tag missing = Plc.Tag("NoSuchTag");
        await ReportAsync("Initialize a tag that does not exist", () => missing.InitializeAsync());
    }

    /// <summary>
    /// Polls one tag twice a second for 40 seconds with the same handle.
    /// Stop and start the simulator while it runs to see whether the handle recovers on its own.
    /// </summary>
    private static async Task RestartAsync()
    {
        using Tag count = Plc.Tag("Count", timeout: TimeSpan.FromSeconds(2));
        await count.InitializeAsync();
        count.SetInt32(0, 1234);
        await count.WriteAsync();

        var clock = Stopwatch.StartNew();
        string last = "";
        while (clock.Elapsed < TimeSpan.FromSeconds(40))
        {
            string now;
            try
            {
                await count.ReadAsync();
                now = $"ok, Count = {count.GetInt32(0)}";
            }
            catch (LibPlcTagException e)
            {
                now = e.Message;
            }

            if (now != last) Console.WriteLine($"{clock.Elapsed.TotalSeconds,5:F1} s  {now}");
            last = now;
            await Task.Delay(500);
        }
    }

    private static async Task ReportAsync(string what, Func<Task> action)
    {
        long start = Stopwatch.GetTimestamp();
        string outcome;
        try
        {
            await action();
            outcome = "ok";
        }
        catch (LibPlcTagException e)
        {
            outcome = e.Message;
        }
        Console.WriteLine($"{what}: {outcome} after {Stopwatch.GetElapsedTime(start).TotalMilliseconds:F0} ms");
    }
}
