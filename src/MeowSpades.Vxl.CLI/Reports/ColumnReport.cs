using MeowSpades.Vxl.Models;

namespace MeowSpades.Vxl.CLI.Reports;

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
