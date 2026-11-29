using System.Numerics;
using MeowSpades.Vxl.Models;

namespace MeowSpades.Vxl.CLI.Reports;

internal readonly record struct MapBounds(int MinX, int MaxX, int MinY, int MaxY, int MinZ, int MaxZ);

internal readonly record struct ColorCount(byte Red, byte Green, byte Blue, long Count);

internal readonly record struct ColumnScan(
    long SolidVoxels,
    int EmptyColumns,
    int PartialColumns,
    int FullColumns,
    MapBounds? Bounds,
    Dictionary<int, long> ColorCounts);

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
        ColumnScan scan = ScanColumns(map);
        IReadOnlyList<ColorCount> topColors = BuildTopColors(scan.ColorCounts, top);

        return new MapSummary(
            vxl.Path,
            vxl.FileSize,
            VoxelMap.SizeX,
            VoxelMap.SizeY,
            VoxelMap.SizeZ,
            scan.SolidVoxels,
            (double)scan.SolidVoxels / VoxelMap.VoxelCount,
            scan.EmptyColumns,
            scan.PartialColumns,
            scan.FullColumns,
            scan.Bounds,
            scan.ColorCounts.Count,
            VxlWriter.MeasureSize(map),
            topColors);
    }

    private static ColumnScan ScanColumns(VoxelMap map)
    {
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

                CountColumnColors(map, x, y, mask, colorCounts);
            }
        }

        MapBounds? bounds = solidVoxels == 0
            ? null
            : new MapBounds(minX, maxX, minY, maxY, minZ, maxZ);

        return new ColumnScan(solidVoxels, emptyColumns, partialColumns, fullColumns, bounds, colorCounts);
    }

    private static void CountColumnColors(VoxelMap map, int x, int y, ulong mask, Dictionary<int, long> colorCounts)
    {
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

    private static IReadOnlyList<ColorCount> BuildTopColors(Dictionary<int, long> colorCounts, int top) =>
        colorCounts
            .OrderByDescending(pair => pair.Value)
            .ThenBy(pair => pair.Key)
            .Take(top)
            .Select(pair => new ColorCount(
                (byte)((pair.Key >> 16) & 0xFF),
                (byte)((pair.Key >> 8) & 0xFF),
                (byte)(pair.Key & 0xFF),
                pair.Value))
            .ToArray();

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

    private string FormatBounds() =>
        Bounds is { } bounds
            ? $"x {bounds.MinX}..{bounds.MaxX}, y {bounds.MinY}..{bounds.MaxY}, z {bounds.MinZ}..{bounds.MaxZ}"
            : "none";
}
