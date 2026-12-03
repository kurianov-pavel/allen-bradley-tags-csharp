# Allen-Bradley tags from C# without a PLC

A small C# client that reads and writes Allen-Bradley (ControlLogix) tags over EtherNet/IP,
running against a free simulator in Docker. It also measures how long it takes to read
the same 100 values in five different ways.

- Simulator: `ab_server` from the [libplctag](https://github.com/libplctag/libplctag) sources (v2.7.2), built in Docker
- Client: .NET 10 console app on the `libplctag` NuGet package 1.5.2

## Run it

Build and start the simulator. It serves a few named tags, an array `Data` of 100 DINTs
and one hundred separate DINT tags `Tag1` to `Tag100`.

```bash
docker build -t ab-server simulator
docker run -d --name abserver -p 44818:44818 ab-server
```

Run the client from `src/AbTags`:

```bash
dotnet run -c Release -- types            # write and read back one tag of each kind
dotnet run -c Release -- bench 300        # read 100 values in five ways, 300 scans each
dotnet run -c Release -- faults missing   # a tag name the PLC does not have
```

Arguments after the image name go to `ab_server`. To make every answer arrive late:

```bash
docker rm -f abserver
docker run -d --name abserver -p 44818:44818 ab-server --delay=10
dotnet run -c Release -- bench 30
```

The other fault cases:

```bash
# start the simulator with --delay=500 first
dotnet run -c Release -- faults slow

# start the simulator normally, then run "docker stop abserver" and "docker start abserver" while this polls
dotnet run -c Release -- faults restart
```

Stop the simulator when you are done:

```bash
docker rm -f abserver
```

## Results

See [results.md](results.md) for the numbers from my machine.

## What the simulator does not do

- Tag values change only when a client writes them. Nothing counts or moves by itself.
- No user-defined types (UDTs) and no tag listing.
- Writes of an odd number of bytes fail, so a single `BOOL` or `SINT` cannot be written.
- Reading one bit of a DINT by name (`Flags.3`) works, writing it does not.
- It is a test tool, not a model of a real controller: it answers in well under a millisecond.

## Not covered

The sample talks to a simulator on the same machine. It has no retry or reconnect policy of
its own and no security: EtherNet/IP explicit messaging has no authentication to begin with.
