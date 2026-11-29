using System.Buffers;
using System.Numerics;
using MeowSpades.Vxl.Models;

namespace MeowSpades.Vxl.CLI;

internal readonly record struct MapBounds(int MinX, int MaxX, int MinY, int MaxY, int MinZ, int MaxZ);

internal readonly record struct ColorCount(byte Red, byte Green, byte Blue, long Count);

internal sealed record MapSummary(
    string File,
    long FileSize,
    int SizeX,
    int SizeY,
    int SizeZ,
    long SolidVoxels,
    double Density,
    int EmptyColumns,
    int PartialColumns,
    int FullColumns,
    MapBounds? Bounds,
    int UniqueColors,
    int ReencodedSize,
    IReadOnlyList<ColorCount> TopColors)
{
    public static MapSummary Create(VxlFile vxl, int top)
    {
        VoxelMap map = vxl.Map;
        long solidVoxels = 0;
        int emptyColumns = 0;
        int partialColumns = 0;
        int fullColumns = 0;
        int minX = int.MaxValue;
        int maxX = int.MinValue;
        int minY = int.MaxValue;
        int maxY = int.MinValue;
        int minZ = int.MaxValue;
        int maxZ = int.MinValue;
        var colorCounts = new Dictionary<int, long>();

        for (int y = 0; y < VoxelMap.SizeY; y++)
        {
            for (int x = 0; x < VoxelMap.SizeX; x++)
            {
                ulong mask = map.GetSolidColumn(x, y);
                if (mask == 0)
                {
                    emptyColumns++;
                    continue;
                }

                if (mask == ulong.MaxValue)
                {
                    fullColumns++;
                }
                else
                {
                    partialColumns++;
                }

                solidVoxels += BitOperations.PopCount(mask);
                minX = Math.Min(minX, x);
                maxX = Math.Max(maxX, x);
                minY = Math.Min(minY, y);
                maxY = Math.Max(maxY, y);
                minZ = Math.Min(minZ, BitOperations.TrailingZeroCount(mask));
                maxZ = Math.Max(maxZ, VoxelMap.SizeZ - 1 - BitOperations.LeadingZeroCount(mask));

                ulong remaining = mask;
                while (remaining != 0)
                {
                    int z = BitOperations.TrailingZeroCount(remaining);
                    remaining &= remaining - 1;

                    VoxelColor color = map.GetColor(x, y, z);
                    int key = (color.Red << 16) | (color.Green << 8) | color.Blue;
                    colorCounts[key] = colorCounts.GetValueOrDefault(key) + 1;
                }
            }
        }

        MapBounds? bounds = solidVoxels == 0
            ? null
            : new MapBounds(minX, maxX, minY, maxY, minZ, maxZ);

        IReadOnlyList<ColorCount> topColors = colorCounts
            .OrderByDescending(pair => pair.Value)
            .ThenBy(pair => pair.Key)
            .Take(top)
            .Select(pair => new ColorCount(
                (byte)((pair.Key >> 16) & 0xFF),
                (byte)((pair.Key >> 8) & 0xFF),
                (byte)(pair.Key & 0xFF),
                pair.Value))
            .ToArray();

        return new MapSummary(
            vxl.Path,
            vxl.FileSize,
            VoxelMap.SizeX,
            VoxelMap.SizeY,
            VoxelMap.SizeZ,
            solidVoxels,
            (double)solidVoxels / VoxelMap.VoxelCount,
            emptyColumns,
            partialColumns,
            fullColumns,
            bounds,
            colorCounts.Count,
            MeasureEncodedSize(map),
            topColors);
    }

    public void WriteText(TextWriter writer)
    {
        writer.WriteLine($"File:        {File}");
        writer.WriteLine($"Size:        {FileSize:N0} bytes ({FileSize / 1024.0 / 1024.0:N2} MiB)");
        writer.WriteLine($"Dimensions:  {SizeX} x {SizeY} x {SizeZ}");
        writer.WriteLine($"Solid:       {SolidVoxels:N0} voxels ({Density:P2})");
        writer.WriteLine($"Columns:     {EmptyColumns + PartialColumns + FullColumns:N0} total ({EmptyColumns:N0} empty, {PartialColumns:N0} partial, {FullColumns:N0} full)");
        writer.WriteLine($"Bounds:      {FormatBounds()}");
        writer.WriteLine($"Colors:      {UniqueColors:N0} unique");
        writer.WriteLine($"Re-encoded:  {ReencodedSize:N0} bytes");

        if (TopColors.Count > 0)
        {
            writer.WriteLine("Top colors:");
            foreach (ColorCount color in TopColors)
            {
                double share = SolidVoxels == 0 ? 0 : (double)color.Count / SolidVoxels;
                writer.WriteLine($"  RGB({color.Red,3}, {color.Green,3}, {color.Blue,3})  {color.Count,12:N0}  {share,7:P2}");
            }
        }
    }

    private static int MeasureEncodedSize(VoxelMap map)
    {
        byte[] buffer = ArrayPool<byte>.Shared.Rent(VxlWriter.GetMaxSize());
        try
        {
            return VxlWriter.Write(map, buffer);
        }
        finally
        {
            ArrayPool<byte>.Shared.Return(buffer);
        }
    }

    private string FormatBounds() =>
        Bounds is { } bounds
            ? $"x {bounds.MinX}..{bounds.MaxX}, y {bounds.MinY}..{bounds.MaxY}, z {bounds.MinZ}..{bounds.MaxZ}"
            : "none";
}

internal readonly record struct SolidRun(int Start, int End);

internal readonly record struct VoxelEntry(int Z, byte Red, byte Green, byte Blue);

internal sealed record ColumnReport(
    int X,
    int Y,
    string SolidMask,
    int SolidVoxels,
    IReadOnlyList<SolidRun> Runs,
    IReadOnlyList<VoxelEntry> Voxels)
{
    public static ColumnReport Create(VoxelMap map, int x, int y)
    {
        ulong mask = map.GetSolidColumn(x, y);
        var runs = new List<SolidRun>();
        var voxels = new List<VoxelEntry>();

        int z = 0;
        while (z < VoxelMap.SizeZ)
        {
            if ((mask & (1UL << z)) == 0)
            {
                z++;
                continue;
            }

            int start = z;
            while (z < VoxelMap.SizeZ && (mask & (1UL << z)) != 0)
            {
                VoxelColor color = map.GetColor(x, y, z);
                voxels.Add(new VoxelEntry(z, color.Red, color.Green, color.Blue));
                z++;
            }

            runs.Add(new SolidRun(start, z - 1));
        }

        return new ColumnReport(
            x,
            y,
            $"0x{mask:X16}",
            voxels.Count,
            runs,
            voxels);
    }

    public void WriteText(TextWriter writer)
    {
        writer.WriteLine($"Column ({X}, {Y})");
        writer.WriteLine($"Solid mask:   {SolidMask}");
        writer.WriteLine($"Solid voxels: {SolidVoxels}");
        writer.WriteLine($"Runs:         {FormatRuns()}");
        foreach (VoxelEntry voxel in Voxels)
        {
            writer.WriteLine($"  z={voxel.Z,2}  RGB({voxel.Red,3}, {voxel.Green,3}, {voxel.Blue,3})");
        }
    }

    private string FormatRuns() =>
        Runs.Count == 0
            ? "none"
            : string.Join(", ", Runs.Select(run => run.Start == run.End ? $"{run.Start}" : $"{run.Start}-{run.End}"));
}

internal sealed record SliceReport(
    int Z,
    int Scale,
    int Width,
    int Height,
    IReadOnlyList<string> Rows)
{
    public static SliceReport Create(VoxelMap map, int z, int scale)
    {
        int width = (VoxelMap.SizeX + scale - 1) / scale;
        int height = (VoxelMap.SizeY + scale - 1) / scale;
        var rows = new string[height];

        for (int row = 0; row < height; row++)
        {
            var chars = new char[width];
            int y0 = row * scale;
            int y1 = Math.Min(y0 + scale, VoxelMap.SizeY);

            for (int col = 0; col < width; col++)
            {
                int x0 = col * scale;
                int x1 = Math.Min(x0 + scale, VoxelMap.SizeX);
                bool anySolid = false;

                for (int y = y0; y < y1 && !anySolid; y++)
                {
                    for (int x = x0; x < x1; x++)
                    {
                        if (map.IsSolid(x, y, z))
                        {
                            anySolid = true;
                            break;
                        }
                    }
                }

                chars[col] = anySolid ? '#' : '.';
            }

            rows[row] = new string(chars);
        }

        return new SliceReport(z, scale, width, height, rows);
    }

    public void WriteText(TextWriter writer)
    {
        writer.WriteLine($"Slice z={Z} (scale {Scale}, {Width}x{Height})");
        foreach (string row in Rows)
        {
            writer.WriteLine(row);
        }
    }
}
