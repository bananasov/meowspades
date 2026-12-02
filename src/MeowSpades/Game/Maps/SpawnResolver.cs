using System.Numerics;
using MeowSpades.Vxl.Models;

namespace MeowSpades.Game.Maps;

/// <summary>Resolves desired spawn positions to the top of solid ground.</summary>
public sealed class SpawnResolver(VoxelMap map)
{
    private const int MaxSearchRadius = 32;

    /// <summary>Attempts to resolve a desired spawn position to solid ground.</summary>
    /// <param name="desired">The desired spawn position.</param>
    /// <param name="resolved">The resolved spawn position.</param>
    /// <returns><see langword="true"/> when solid ground was found; otherwise, <see langword="false"/>.</returns>
    public bool TryResolve(Vector3 desired, out Vector3 resolved)
    {
        var x = Math.Clamp((int)MathF.Floor(desired.X), 0, VoxelMap.SizeX - 1);
        var y = Math.Clamp((int)MathF.Floor(desired.Y), 0, VoxelMap.SizeY - 1);

        if (TryFindGround(x, y, out int z))
        {
            resolved = new Vector3(
                Math.Clamp(desired.X, 0, VoxelMap.SizeX - 1),
                Math.Clamp(desired.Y, 0, VoxelMap.SizeY - 1),
                z);
            return true;
        }

        for (int radius = 1; radius <= MaxSearchRadius; radius++)
        {
            for (int dx = -radius; dx <= radius; dx++)
            {
                for (int dy = -radius; dy <= radius; dy++)
                {
                    if (Math.Abs(dx) != radius && Math.Abs(dy) != radius)
                    {
                        continue;
                    }

                    int searchX = x + dx;
                    int searchY = y + dy;
                    if ((uint)searchX >= VoxelMap.SizeX || (uint)searchY >= VoxelMap.SizeY)
                    {
                        continue;
                    }

                    if (TryFindGround(searchX, searchY, out z))
                    {
                        resolved = new Vector3(searchX, searchY, z);
                        return true;
                    }
                }
            }
        }

        resolved = desired;
        return false;
    }

    private bool TryFindGround(int x, int y, out int z)
    {
        ulong solid = map.GetSolidColumn(x, y);
        if (solid == 0)
        {
            z = 0;
            return false;
        }

        z = BitOperations.TrailingZeroCount(solid);
        return true;
    }
}
