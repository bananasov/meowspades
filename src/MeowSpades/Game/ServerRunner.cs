using System.Diagnostics;
using System.Net;
using System.Numerics;
using System.Runtime.InteropServices;
using System.Text;
using Arch.Core;
using Arch.System;
using enet;
using Enet;
using MeowSpades.Cli;
using MeowSpades.Config;
using MeowSpades.Game.Maps;
using MeowSpades.Game.Models;
using MeowSpades.Game.Players;
using MeowSpades.Game.State;
using MeowSpades.Game.Systems;
using Serilog;
using Serilog.Core;

namespace MeowSpades.Game;

/// <summary>Hosts the ENet server and runs the game update loop.</summary>
internal static class ServerRunner
{
    /// <summary>The number of simulation ticks per second.</summary>
    private const int TargetTicksPerSecond = 60;

    /// <summary>The number of ticks the loop may fall behind before it stops trying to catch up.</summary>
    private const int MaximumTickBacklog = 5;
    /// <summary>Runs the server using the supplied command-line options.</summary>
    /// <param name="options">The parsed server options.</param>
    /// <returns>The process exit code.</returns>
    internal static int Run(ServeOptions options)
    {
        using var log = CreateLogger();

        ServerConfig? config = LoadConfig(options.ConfigPath);
        if (config is null)
        {
            return -1;
        }

        ushort port = options.Port ?? config.Port;
        string? mapPath = options.MapPath ?? config.MapPath;

        Log.Information(
            "Server configuration: port {Port}, max clients {MaxClients}, map {MapPath}, blue spawn {BlueSpawn}, green spawn {GreenSpawn}",
            port,
            config.MaxClients,
            mapPath ?? "(empty)",
            config.BlueSpawn,
            config.GreenSpawn);

        MapAsset? map = LoadMap(mapPath);
        if (map is null)
        {
            return -1;
        }

        using var host = CreateHost(port, config.MaxClients);
        if (host is null)
        {
            return -1;
        }

        Log.Information("Creating World and initializing systems");
        using var world = World.Create();
        var context = new ServerContext(config.MaxClients);
        var spawnResolver = new SpawnResolver(map.Map);
        var matchState = MatchState.CreateDefault();
        matchState.SetSpawnAreas(config.BlueSpawn, config.GreenSpawn);

        Vector3 blueTent = ResolveTentPosition(spawnResolver, config.BlueSpawn, "blue");
        Vector3 greenTent = ResolveTentPosition(spawnResolver, config.GreenSpawn, "green");
        matchState.SetTentPositions(blueTent, greenTent);

        Log.Information(
            "Resolved tent positions: blue {BlueTent}, green {GreenTent}",
            blueTent,
            greenTent);

        var roster = new PlayerRoster(world);
        using var systems = CreateSystems(world, host, map, matchState, roster, spawnResolver);

        RunUpdateLoop(systems, context);

        return 0;
    }

    private static Logger CreateLogger()
    {
        Encoding.RegisterProvider(CodePagesEncodingProvider.Instance);

        var logger = new LoggerConfiguration()
            .WriteTo.Console()
            .CreateLogger();
        Log.Logger = logger;

        return logger;
    }

    private static ServerConfig? LoadConfig(string? configPath)
    {
        if (string.IsNullOrWhiteSpace(configPath))
        {
            return ServerConfig.Default;
        }

        try
        {
            ServerConfig config = ServerConfigLoader.Load(configPath);
            Log.Information("Loaded configuration from {ConfigPath}", configPath);
            return config;
        }
        catch (Exception exception)
        {
            Log.Error(exception, "Failed to load configuration {ConfigPath}", configPath);
            return null;
        }
    }

    private static MapAsset? LoadMap(string? mapPath)
    {
        if (string.IsNullOrWhiteSpace(mapPath))
        {
            Log.Warning("No map specified; using an empty map.");
            return MapLoader.CreateEmpty();
        }

        try
        {
            MapAsset map = MapLoader.Load(mapPath);
            Log.Information(
                "Loaded map {MapName} ({UncompressedSize} bytes, {ChunkCount} chunks)",
                map.Name,
                map.UncompressedSize,
                map.Chunks.Count);

            return map;
        }
        catch (Exception exception)
        {
            Log.Error(exception, "Failed to load map {MapPath}", mapPath);
            return null;
        }
    }

    private static ManagedEnetHost? CreateHost(ushort port, int maxClients)
    {
        ENetAddress.FromIpAddress(IPAddress.IPv6Any, port, out var address);

        Log.Information("Creating Enet host on port {Port} for up to {MaxClients} clients", port, maxClients);
        var host = ManagedEnetHost.Create(address, (nuint)maxClients, 0, 0, 0, EnetHostOption.Ipv6DualMode);
        if (!host.TrySetCompressorWithRangeCoder())
        {
            Log.Error("Failed to enable the range coder compressor");
            host.Dispose();
            return null;
        }

        return host;
    }

    private static Group<ServerContext> CreateSystems(
        World world,
        ManagedEnetHost host,
        MapAsset map,
        MatchState matchState,
        PlayerRoster roster,
        SpawnResolver spawnResolver)
    {
        var systems = new Group<ServerContext>(
            "Systems",
            new IngressSystem(world, host, roster),
            new WorldUpdateSystem(world, roster),
            new MapTransferSystem(world, map, matchState),
            new PlayerJoinSystem(world, roster, matchState, spawnResolver),
            new EgressSystem(world, host)
        );
        systems.Initialize();

        return systems;
    }

    private static Vector3 ResolveTentPosition(SpawnResolver resolver, SpawnArea area, string team)
    {
        Vector3 desired = area.GetSpawnPosition();
        if (resolver.TryResolve(desired, out Vector3 resolved))
        {
            return resolved;
        }

        Log.Warning(
            "No solid ground found for {Team} tent near {Position}; using the configured position",
            team,
            desired);

        return desired;
    }

    private static void RunUpdateLoop(Group<ServerContext> systems, ServerContext context)
    {
        using var shutdown = new CancellationTokenSource();

        // SIGINT and SIGTERM are the only signals .NET handles on Windows too: they map to the
        // console Ctrl+C and console close/shutdown control events. On Unix they cover Ctrl+C and
        // service-manager termination. Console.CancelKeyPress stays registered as the interactive
        // fallback for hosts where no signal handler could be installed.
        using var terminateSignal = RegisterShutdownSignal(PosixSignal.SIGTERM, shutdown);
        using var interruptSignal = RegisterShutdownSignal(PosixSignal.SIGINT, shutdown);

        ConsoleCancelEventHandler onCancelKeyPress = (_, eventArgs) =>
        {
            eventArgs.Cancel = true;
            TryRequestShutdown(shutdown);
        };
        Console.CancelKeyPress += onCancelKeyPress;

        double ticksPerFrame = Stopwatch.Frequency / (double)TargetTicksPerSecond;
        double nextTick = Stopwatch.GetTimestamp();
        context.DeltaTime = (float)(1.0 / TargetTicksPerSecond);

        Log.Information("Starting main loop at {TickRate} ticks per second", TargetTicksPerSecond);

        try
        {
            while (!shutdown.IsCancellationRequested)
            {
                systems.BeforeUpdate(in context);
                systems.Update(in context);
                systems.AfterUpdate(in context);

                nextTick += ticksPerFrame;
                double remaining = nextTick - Stopwatch.GetTimestamp();

                if (remaining > 0)
                {
                    int sleepMilliseconds = (int)(remaining * 1000.0 / Stopwatch.Frequency);
                    if (sleepMilliseconds > 0)
                    {
                        Thread.Sleep(sleepMilliseconds);
                    }
                }
                else if (remaining < -ticksPerFrame * MaximumTickBacklog)
                {
                    // The server fell far behind; drop the backlog rather than spinning to catch up.
                    nextTick = Stopwatch.GetTimestamp();
                }
            }
        }
        finally
        {
            Console.CancelKeyPress -= onCancelKeyPress;
            Log.Information("Exiting server");
        }
    }

    /// <summary>Registers a cross-platform handler that cancels the update loop.</summary>
    /// <param name="signal">
    /// The signal to handle. <see cref="PosixSignal.SIGINT"/> and <see cref="PosixSignal.SIGTERM"/> are
    /// supported on both Unix and Windows; Windows implements them with console control events.
    /// </param>
    /// <param name="shutdown">The source completed when the signal is received.</param>
    /// <returns>The registration that removes the handler, or <see langword="null"/> when the platform cannot install it.</returns>
    private static IDisposable? RegisterShutdownSignal(PosixSignal signal, CancellationTokenSource shutdown)
    {
        try
        {
            return PosixSignalRegistration.Create(signal, signalContext =>
            {
                signalContext.Cancel = true;
                TryRequestShutdown(shutdown);
            });
        }
        catch (PlatformNotSupportedException)
        {
            // Headless Windows hosts (for example a process without a console) have no control
            // events to hook; Console.CancelKeyPress and SIGTERM from the service manager remain.
            Log.Debug("Signal {Signal} is not supported on this platform", signal);
            return null;
        }
    }

    private static void TryRequestShutdown(CancellationTokenSource shutdown)
    {
        try
        {
            shutdown.Cancel();
        }
        catch (ObjectDisposedException)
        {
            // A handler fired while the update loop was already shutting down.
        }
    }
}
