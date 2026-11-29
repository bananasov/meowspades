using System.Buffers;
using System.Numerics;
using MeowSpades.Vxl.Models;

namespace MeowSpades.Vxl.Tests;

/// <summary>Shared helpers for exercising the VXL reader and writer.</summary>
internal static class VxlTestHelpers
{
    /// <summary>Encodes a map into a right-sized buffer using a pooled scratch buffer.</summary>
    public static byte[] WriteMap(VoxelMap map)
    {
        byte[] buffer = ArrayPool<byte>.Shared.Rent(VxlWriter.GetMaxSize());
        try
        {
            int written = VxlWriter.Write(map, buffer);
            return buffer.AsSpan(0, written).ToArray();
        }
        finally
        {
            ArrayPool<byte>.Shared.Return(buffer);
        }
    }

    /// <summary>Counts the solid voxels in a map.</summary>
    public static int CountSolidVoxels(VoxelMap map)
    {
        int count = 0;
        for (int y = 0; y < VoxelMap.SizeY; y++)
        {
            for (int x = 0; x < VoxelMap.SizeX; x++)
            {
                count += BitOperations.PopCount(map.GetSolidColumn(x, y));
            }
        }

        return count;
    }

    /// <summary>Asserts that two maps have identical solidity and solid-voxel colors.</summary>
    public static void AssertMapsEqual(VoxelMap expected, VoxelMap actual)
    {
        for (int y = 0; y < VoxelMap.SizeY; y++)
        {
            for (int x = 0; x < VoxelMap.SizeX; x++)
            {
                ulong expectedSolid = expected.GetSolidColumn(x, y);
                ulong actualSolid = actual.GetSolidColumn(x, y);
                Assert.True(
                    expectedSolid == actualSolid,
                    $"Solidity mismatch at ({x}, {y}): expected 0x{expectedSolid:X16}, actual 0x{actualSolid:X16}.");

                ulong remaining = expectedSolid;
                while (remaining != 0)
                {
                    int z = BitOperations.TrailingZeroCount(remaining);
                    remaining &= remaining - 1;

                    VoxelColor expectedColor = expected.GetColor(x, y, z);
                    VoxelColor actualColor = actual.GetColor(x, y, z);
                    Assert.True(
                        expectedColor == actualColor,
                        $"Color mismatch at ({x}, {y}, {z}): expected {expectedColor}, actual {actualColor}.");
                }
            }
        }
    }
}
