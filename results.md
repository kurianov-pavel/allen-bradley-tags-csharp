# Results

Measured on 2026-12-01. Client and simulator on the same Windows machine, simulator in Docker Desktop.
libplctag NuGet 1.5.2 (native core 2.6.0), ab_server from libplctag v2.7.2, .NET 10, Release build.

Each scan reads the same 100 DINT values and checks every one of them.

## Simulator answers immediately

`dotnet run -c Release -- bench 300`, run 1:

| Method | Scans | Scan avg, ms | Scan p95, ms | Scan max, ms | Scans per second |
|---|---:|---:|---:|---:|---:|
| 100 tags, one by one | 300 | 60.08 | 71.46 | 93.46 | 17 |
| 100 tags, all at once, packing off | 300 | 51.34 | 61.44 | 80.07 | 19 |
| 100 tags, all at once, packing on | 300 | 2.90 | 3.74 | 5.97 | 345 |
| 1 array of 100, GetInt32 per value | 300 | 1.75 | 2.13 | 3.13 | 572 |
| 1 array of 100, GetBuffer once | 300 | 0.54 | 0.74 | 5.17 | 1848 |

Run 2:

| Method | Scans | Scan avg, ms | Scan p95, ms | Scan max, ms | Scans per second |
|---|---:|---:|---:|---:|---:|
| 100 tags, one by one | 300 | 64.04 | 79.45 | 100.65 | 16 |
| 100 tags, all at once, packing off | 300 | 57.76 | 68.78 | 87.43 | 17 |
| 100 tags, all at once, packing on | 300 | 3.42 | 4.14 | 4.98 | 292 |
| 1 array of 100, GetInt32 per value | 300 | 1.85 | 2.28 | 3.91 | 541 |
| 1 array of 100, GetBuffer once | 300 | 0.62 | 0.80 | 1.06 | 1622 |

## Simulator delays every answer by 10 ms

Simulator started with `--delay=10`, then `dotnet run -c Release -- bench 30`:

| Method | Scans | Scan avg, ms | Scan p95, ms | Scan max, ms | Scans per second |
|---|---:|---:|---:|---:|---:|
| 100 tags, one by one | 30 | 1083.60 | 1094.57 | 1095.62 | 1 |
| 100 tags, all at once, packing off | 30 | 1069.72 | 1083.44 | 1083.65 | 1 |
| 100 tags, all at once, packing on | 30 | 22.86 | 23.87 | 24.05 | 44 |
| 1 array of 100, GetInt32 per value | 30 | 11.72 | 12.19 | 12.49 | 85 |
| 1 array of 100, GetBuffer once | 30 | 10.72 | 10.90 | 11.30 | 93 |

## Packets per scan

Counted in the simulator's `--debug` log ("got packet" lines), as the difference between
a run with 0 scans and runs with 5 and 10 scans (`dotnet run -c Release -- scan <method> <n>`).

| Method | Packets received by the PLC per scan |
|---|---:|
| 100 tags, one by one | 100 |
| 100 tags, all at once, packing off | 100 |
| 100 tags, all at once, packing on | 2 (11 packets for 5 scans, 21 for 10) |
| 1 array of 100 | 1 |

## Faults

Simulator with `--delay=500`, `faults slow`:

```
Initialize, timeout 1 s: ErrorTimeout after 1009 ms
Initialize, timeout 10 s: ok after 515 ms
Read, timeout 10 s: ok after 503 ms
Read, timeout 200 ms: ErrorTimeout after 201 ms
Read again, timeout 10 s: ok after 801 ms
```

With `--delay=1000` the same five lines took 1009, 2017, 1003, 201 and 1802 ms.
With `--delay=2000` the client did not connect at all within a 30 s timeout.

`faults missing`, simulator running: `ErrorBadParam after 34 ms`.
The same command with the simulator stopped: `ErrorTimeout after 5009 ms`.

`faults restart`, simulator stopped for about 10 s and started again while the client polled:

```
  0.0 s  ok, Count = 1234
 11.0 s  ErrorTimeout
 23.2 s  ok, Count = 0
```
