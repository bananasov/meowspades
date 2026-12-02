using System.Diagnostics;
using System.Net;
using System.Text;
using Arch.Core;
using Arch.System;
using enet;
using Enet;
using MeowSpades.Cli;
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
    // TODO: Read this from the configuration file once config loading is implemented.
    private const int DefaultMaxClients = 32;

    /// <summary>Runs the server using the supplied command-line options.</summary>
    /// <param name="options">The parsed server options.</param>
    /// <returns>The process exit code.</returns>
    internal static int Run(ServeOptions options)
    {
        using var log = CreateLogger();
        WarnIfConfigNotLoaded(options.ConfigPath);

        MapAsset? map = LoadMap(options.MapPath);
        if (map is null)
        {
            return -1;
        }

        using var host = CreateHost(options.Port);
        if (host is null)
        {
            return -1;
        }

        Log.Information("Creating World and initializing systems");
        using var world = World.Create();
        var context = new ServerContext(DefaultMaxClients);
        var matchState = MatchState.CreateDefault();
        var roster = new PlayerRoster(world, matchState);
        using var systems = CreateSystems(world, host, map, matchState, roster);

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

    private static void WarnIfConfigNotLoaded(string? configPath)
    {
        if (configPath is not null)
        {
            Log.Warning(
                "Configuration loading is not implemented yet; ignoring {ConfigPath}",
                configPath);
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

    private static ManagedEnetHost? CreateHost(ushort port)
    {
        ENetAddress.FromIpAddress(IPAddress.IPv6Any, port, out var address);

        Log.Information("Creating Enet host on port {Port}", port);
        var host = ManagedEnetHost.Create(address, (nuint)DefaultMaxClients, 0, 0, 0, EnetHostOption.Ipv6DualMode);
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
        PlayerRoster roster)
    {
        var systems = new Group<ServerContext>(
            "Systems",
            new IngressSystem(world, host),
            new WorldUpdateSystem(world),
            new MapTransferSystem(world, map, matchState),
            new PlayerJoinSystem(world, roster, matchState),
            new EgressSystem(world, host)
        );
        systems.Initialize();

        return systems;
    }

    private static void RunUpdateLoop(Group<ServerContext> systems, ServerContext context)
    {
        var stopwatch = Stopwatch.StartNew();
        long previousTicks = stopwatch.ElapsedTicks;
        double tickFrequency = 1.0 / Stopwatch.Frequency;

        Log.Information("Starting main loop");

        // TODO: Proper Ctrl+C handling
        try
        {
            while (!Console.KeyAvailable)
            {
                long currentTicks = stopwatch.ElapsedTicks;
                var deltaTime = (float)((currentTicks - previousTicks) * tickFrequency);
                previousTicks = currentTicks;
                context.DeltaTime = deltaTime;

                systems.BeforeUpdate(in context);
                systems.Update(in context);
                systems.AfterUpdate(in context);
            }
        }
        finally
        {
            Log.Information("Exiting server");
        }
    }
}
