using System.Globalization;
using AbTags;
using libplctag;

// Usage:
//   AbTags types                 read and write one tag of each kind
//   AbTags bench [scans]         read 100 values in five ways and time each scan
//   AbTags scan <method> <n>     run one method for exactly n scans (used to count packets on the wire)
//   AbTags faults <case>         slow | missing | restart: what a misbehaving PLC looks like to the client

CultureInfo.CurrentCulture = CultureInfo.InvariantCulture;
string command = args.Length > 0 ? args[0] : "types";

try
{
    switch (command)
    {
        case "bench":
            int scans = args.Length > 1 ? int.Parse(args[1]) : 200;
            await Bench.PrepareAsync();
            var results = new List<Bench.Result>();
            foreach (string method in Bench.Methods)
            {
                results.Add(await Bench.RunAsync(method, scans));
                Console.WriteLine($"  done: {results[^1].Method}");
            }
            Console.WriteLine();
            Console.WriteLine("| Method | Scans | Scan avg, ms | Scan p95, ms | Scan max, ms | Scans per second |");
            Console.WriteLine("|---|---:|---:|---:|---:|---:|");
            foreach (Bench.Result r in results)
                Console.WriteLine($"| {r.Method} | {r.Scans} | {r.AverageMs:F2} | {r.P95Ms:F2} | {r.MaxMs:F2} | {r.ScansPerSecond:F0} |");
            break;

        case "scan":
            await Bench.PrepareAsync();
            await Bench.RunAsync(args[1], int.Parse(args[2]), warmUpScans: 0);
            break;

        case "types":
            await Types.RunAsync();
            break;

        case "faults":
            await Faults.RunAsync(args.Length > 1 ? args[1] : "");
            break;

        default:
            Console.WriteLine($"Unknown command '{command}'");
            break;
    }
}
finally
{
    // Stops the native library's threads before the .NET runtime goes away.
    LibPlcTag.Shutdown();
}
