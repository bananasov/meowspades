using System.Diagnostics;
using System.Net;
using System.Numerics;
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
            new IngressSystem(world, host),
            new WorldUpdateSystem(world),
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
