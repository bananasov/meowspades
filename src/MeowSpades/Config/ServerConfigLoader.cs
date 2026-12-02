using System.Numerics;
using KdlSharp;
using KdlSharp.Exceptions;

namespace MeowSpades.Config;

/// <summary>Loads server configuration from KDL documents.</summary>
public static class ServerConfigLoader
{
    /// <summary>Loads a server configuration from a KDL file.</summary>
    /// <param name="path">The path to the KDL file.</param>
    /// <returns>The loaded configuration.</returns>
    /// <exception cref="IOException">The file could not be read.</exception>
    /// <exception cref="InvalidDataException">The document is invalid or contains invalid values.</exception>
    public static ServerConfig Load(string path)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(path);

        string fullPath = Path.GetFullPath(path);
        string text = File.ReadAllText(fullPath);

        KdlDocument document;
        try
        {
            document = KdlDocument.Parse(text);
        }
        catch (KdlParseException exception)
        {
            throw new InvalidDataException($"Failed to parse configuration '{path}'.", exception);
        }

        KdlNode? server = document.Nodes.FirstOrDefault(node => node.Name == "server");
        if (server is null)
        {
            throw new InvalidDataException($"Configuration '{path}' must contain a 'server' node.");
        }

        KdlNode? mapNode = server.Children.FirstOrDefault(node => node.Name == "map");

        return new ServerConfig
        {
            Port = ReadPort(server, path),
            MaxClients = ReadMaxClients(server, path),
            MapPath = mapNode is null ? null : ReadMapPath(mapNode, fullPath, path),
            BlueSpawn = mapNode is null
                ? ServerConfig.DefaultBlueSpawn
                : ReadSpawnArea(mapNode, "blue-spawn", ServerConfig.DefaultBlueSpawn, path),
            GreenSpawn = mapNode is null
                ? ServerConfig.DefaultGreenSpawn
                : ReadSpawnArea(mapNode, "green-spawn", ServerConfig.DefaultGreenSpawn, path),
        };
    }

    private static ushort ReadPort(KdlNode server, string path)
    {
        int port = ReadInt32(server, "port", ServerConfig.DefaultPort, path);
        if (port is < 1 or > ushort.MaxValue)
        {
            throw Invalid(path, "The 'port' value must be between 1 and 65535.");
        }

        return (ushort)port;
    }

    private static int ReadMaxClients(KdlNode server, string path)
    {
        int maxClients = ReadInt32(server, "max-clients", ServerConfig.DefaultMaxClients, path);
        if (maxClients is < 1 or > 255)
        {
            throw Invalid(path, "The 'max-clients' value must be between 1 and 255.");
        }

        return maxClients;
    }

    private static string? ReadMapPath(KdlNode mapNode, string fullPath, string path)
    {
        KdlValue? value = GetValue(mapNode, "path", path);
        if (value is null)
        {
            return null;
        }

        string? mapPath = value.AsString();
        if (string.IsNullOrWhiteSpace(mapPath))
        {
            throw Invalid(path, "The 'path' value must be a non-empty string.");
        }

        if (Path.IsPathRooted(mapPath))
        {
            return mapPath;
        }

        string? directory = Path.GetDirectoryName(fullPath);
        return string.IsNullOrEmpty(directory)
            ? mapPath
            : Path.GetFullPath(Path.Combine(directory, mapPath));
    }

    private static SpawnArea ReadSpawnArea(KdlNode mapNode, string name, SpawnArea defaultValue, string path)
    {
        KdlNode? spawnNode = mapNode.Children.FirstOrDefault(node => node.Name == name);
        if (spawnNode is null)
        {
            return defaultValue;
        }

        KdlNode? startNode = spawnNode.Children.FirstOrDefault(node => node.Name == "start");
        KdlNode? endNode = spawnNode.Children.FirstOrDefault(node => node.Name == "end");
        if (startNode is null || endNode is null)
        {
            throw Invalid(path, $"The '{name}' node must contain 'start' and 'end' nodes.");
        }

        return new SpawnArea(
            ReadVector3(startNode, $"{name}.start", path),
            ReadVector3(endNode, $"{name}.end", path));
    }

    private static Vector3 ReadVector3(KdlNode node, string name, string path)
    {
        if (node.Arguments.Count != 3)
        {
            throw Invalid(path, $"The '{name}' node must have exactly three numeric arguments.");
        }

        var x = node.Arguments[0].AsDouble();
        var y = node.Arguments[1].AsDouble();
        var z = node.Arguments[2].AsDouble();
        if (x is null || y is null || z is null ||
            !double.IsFinite(x.Value) ||
            !double.IsFinite(y.Value) ||
            !double.IsFinite(z.Value))
        {
            throw Invalid(path, $"The '{name}' node must contain three finite numbers.");
        }

        return new Vector3((float)x.Value, (float)y.Value, (float)z.Value);
    }

    private static int ReadInt32(KdlNode server, string name, int defaultValue, string path)
    {
        KdlValue? value = GetValue(server, name, path);
        if (value is null)
        {
            return defaultValue;
        }

        int? parsed = value.AsInt32();
        if (parsed is null)
        {
            throw Invalid(path, $"The '{name}' value must be an integer.");
        }

        return parsed.Value;
    }

    private static KdlValue? GetValue(KdlNode node, string name, string path)
    {
        KdlNode? child = node.Children.FirstOrDefault(childNode => childNode.Name == name);
        if (child is not null)
        {
            if (child.Arguments.Count == 0)
            {
                throw Invalid(path, $"The '{name}' node must have a value.");
            }

            return child.Arguments[0];
        }

        return node.GetProperty(name);
    }

    private static InvalidDataException Invalid(string path, string message) =>
        new($"Invalid configuration '{path}': {message}");
}
