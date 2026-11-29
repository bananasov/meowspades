using MeowSpades.Vxl.Models;

namespace MeowSpades.Vxl.CLI.Reports;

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
                chars[col] = AnySolidInBlock(map, x0, x1, y0, y1, z) ? '#' : '.';
            }

            rows[row] = new string(chars);
        }

        return new SliceReport(z, scale, width, height, rows);
    }

    private static bool AnySolidInBlock(VoxelMap map, int x0, int x1, int y0, int y1, int z)
    {
        for (int y = y0; y < y1; y++)
        {
            for (int x = x0; x < x1; x++)
            {
                if (map.IsSolid(x, y, z))
                {
                    return true;
                }
            }
        }

        return false;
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
