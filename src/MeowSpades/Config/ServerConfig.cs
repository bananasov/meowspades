using System.Numerics;

namespace MeowSpades.Config;

/// <summary>Contains the server configuration loaded from a KDL document.</summary>
public sealed class ServerConfig
{
    /// <summary>The default UDP port.</summary>
    public const ushort DefaultPort = 32887;

    /// <summary>The default maximum number of clients.</summary>
    public const int DefaultMaxClients = 32;

    /// <summary>The default blue team spawn area.</summary>
    public static readonly SpawnArea DefaultBlueSpawn = new(
        new Vector3(128, 128, 32),
        new Vector3(128, 128, 32));

    /// <summary>The default green team spawn area.</summary>
    public static readonly SpawnArea DefaultGreenSpawn = new(
        new Vector3(384, 384, 32),
        new Vector3(384, 384, 32));


    /// <summary>Gets the UDP port to listen on.</summary>
    public ushort Port { get; init; } = DefaultPort;

    /// <summary>Gets the maximum number of connected clients.</summary>
    public int MaxClients { get; init; } = DefaultMaxClients;

    /// <summary>Gets the VXL map path, or <see langword="null"/> when no map is configured.</summary>
    public string? MapPath { get; init; }

    /// <summary>Gets the blue team spawn area.</summary>
    public SpawnArea BlueSpawn { get; init; } = DefaultBlueSpawn;

    /// <summary>Gets the green team spawn area.</summary>
    public SpawnArea GreenSpawn { get; init; } = DefaultGreenSpawn;


    /// <summary>Gets the default configuration.</summary>
    public static ServerConfig Default => new();
}
