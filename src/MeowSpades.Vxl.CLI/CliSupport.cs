using System.CommandLine;
using System.Text.Json;
using System.Text.Json.Serialization;
using MeowSpades.Vxl.Models;

namespace MeowSpades.Vxl.CLI;

internal static class GlobalOptions
{
    public static readonly Option<bool> Json = new("--json")
    {
        Description = "Emit machine-readable JSON instead of text.",
        Recursive = true
    };
}

internal static class JsonOutput
{
    private static readonly JsonSerializerOptions Options = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        WriteIndented = true,
        DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull
    };

    public static void Write<T>(T value) =>
        Console.WriteLine(JsonSerializer.Serialize(value, Options));
}

internal static class CommandRunner
{
    public static int Run(Func<int> action)
    {
        try
        {
            return action();
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or InvalidDataException or ArgumentOutOfRangeException)
        {
            Console.Error.WriteLine($"error: {ex.Message}");
            return 1;
        }
    }
}

internal static class CliSupport
{
    public static Argument<FileInfo> CreateFileArgument()
    {
        var argument = new Argument<FileInfo>("file")
        {
            Description = "The VXL file to read."
        };
        argument.Validators.Add(result =>
        {
            FileInfo? file = result.GetValueOrDefault<FileInfo>();
            if (file is null || !file.Exists)
            {
                result.AddError($"File not found: {file?.FullName ?? "(none)"}");
            }
        });
        return argument;
    }

    public static Option<int> CreateCoordinateOption(string name, string alias, int max, string description)
    {
        var option = new Option<int>(name, alias)
        {
            Description = description,
            Required = true
        };
        option.Validators.Add(result =>
        {
            int value = result.GetValueOrDefault<int>();
            if (value < 0 || value >= max)
            {
                result.AddError($"{name} must be between 0 and {max - 1}.");
            }
        });
        return option;
    }

    public static Option<int> CreateTopOption()
    {
        var option = new Option<int>("--top", "-t")
        {
            Description = "Number of most common colors to list.",
            DefaultValueFactory = _ => 5
        };
        option.Validators.Add(result =>
        {
            if (result.GetValueOrDefault<int>() < 0)
            {
                result.AddError("--top must be non-negative.");
            }
        });
        return option;
    }

    public static Option<int> CreateScaleOption()
    {
        var option = new Option<int>("--scale", "-s")
        {
            Description = "Downsample factor (1 = full 512x512).",
            DefaultValueFactory = _ => 8
        };
        option.Validators.Add(result =>
        {
            int value = result.GetValueOrDefault<int>();
            if (value < 1 || value > VoxelMap.SizeX)
            {
                result.AddError($"--scale must be between 1 and {VoxelMap.SizeX}.");
            }
        });
        return option;
    }
}

internal sealed class VxlFile
{
    private VxlFile(string path, long fileSize, VoxelMap map)
    {
        Path = path;
        FileSize = fileSize;
        Map = map;
    }

    public string Path { get; }
    public long FileSize { get; }
    public VoxelMap Map { get; }

    public static VxlFile Load(FileInfo file)
    {
        byte[] data = File.ReadAllBytes(file.FullName);
        VoxelMap map = VxlReader.Read(data);
        return new VxlFile(file.FullName, data.LongLength, map);
    }
}
