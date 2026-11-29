using MeowSpades.Vxl.Models;

namespace MeowSpades.Vxl.Tests;

public sealed class VoxelMapTests
{
    [Fact]
    public void Dimensions_MatchVxlFormat()
    {
        Assert.Equal(512, VoxelMap.SizeX);
        Assert.Equal(512, VoxelMap.SizeY);
        Assert.Equal(64, VoxelMap.SizeZ);
        Assert.Equal(512 * 512, VoxelMap.ColumnCount);
        Assert.Equal(512 * 512 * 64, VoxelMap.VoxelCount);
    }

    [Fact]
    public void VoxelColor_UsesThreeBytesPerColor()
    {
        Assert.Equal(3, VoxelColor.BytesPerColor);
    }

    [Fact]
    public void NewMap_HasNoSolidVoxels()
    {
        var map = new VoxelMap();

        for (int y = 0; y < VoxelMap.SizeY; y++)
        {
            for (int x = 0; x < VoxelMap.SizeX; x++)
            {
                Assert.Equal(0UL, map.GetSolidColumn(x, y));
            }
        }
    }

    [Theory]
    [InlineData(0, 0, 0)]
    [InlineData(511, 511, 63)]
    [InlineData(123, 456, 32)]
    public void SetSolid_TogglesVoxel(int x, int y, int z)
    {
        var map = new VoxelMap();

        map.SetSolid(x, y, z, true);
        Assert.True(map.IsSolid(x, y, z));

        map.SetSolid(x, y, z, false);
        Assert.False(map.IsSolid(x, y, z));
    }

    [Theory]
    [InlineData(-1, 0, 0)]
    [InlineData(512, 0, 0)]
    [InlineData(0, -1, 0)]
    [InlineData(0, 512, 0)]
    [InlineData(0, 0, -1)]
    [InlineData(0, 0, 64)]
    public void IsSolid_RejectsOutOfRangeCoordinates(int x, int y, int z)
    {
        var map = new VoxelMap();

        Assert.Throws<ArgumentOutOfRangeException>(() => map.IsSolid(x, y, z));
    }

    [Fact]
    public void SetColor_RoundTrips()
    {
        var map = new VoxelMap();
        var color = new VoxelColor(12, 34, 56);

        map.SetColor(10, 20, 30, color);

        Assert.Equal(color, map.GetColor(10, 20, 30));
    }

    [Fact]
    public void SetColor_DoesNotAffectNeighbouringVoxels()
    {
        var map = new VoxelMap();
        map.SetColor(10, 20, 30, new VoxelColor(1, 2, 3));

        Assert.Equal(new VoxelColor(0, 0, 0), map.GetColor(11, 20, 30));
        Assert.Equal(new VoxelColor(0, 0, 0), map.GetColor(10, 21, 30));
        Assert.Equal(new VoxelColor(0, 0, 0), map.GetColor(10, 20, 31));
    }

    [Theory]
    [InlineData(-1, 0, 0)]
    [InlineData(512, 0, 0)]
    [InlineData(0, -1, 0)]
    [InlineData(0, 512, 0)]
    [InlineData(0, 0, -1)]
    [InlineData(0, 0, 64)]
    public void GetColor_RejectsOutOfRangeCoordinates(int x, int y, int z)
    {
        var map = new VoxelMap();

        Assert.Throws<ArgumentOutOfRangeException>(() => map.GetColor(x, y, z));
    }

    [Theory]
    [InlineData(-1, 0, 0)]
    [InlineData(512, 0, 0)]
    [InlineData(0, -1, 0)]
    [InlineData(0, 512, 0)]
    [InlineData(0, 0, -1)]
    [InlineData(0, 0, 64)]
    public void SetColor_RejectsOutOfRangeCoordinates(int x, int y, int z)
    {
        var map = new VoxelMap();

        Assert.Throws<ArgumentOutOfRangeException>(() => map.SetColor(x, y, z, default));
    }

    [Fact]
    public void SetSolidColumn_RoundTrips()
    {
        var map = new VoxelMap();
        ulong mask = (1UL << 0) | (1UL << 31) | (1UL << 63);

        map.SetSolidColumn(3, 4, mask);

        Assert.Equal(mask, map.GetSolidColumn(3, 4));
        Assert.True(map.IsSolid(3, 4, 0));
        Assert.True(map.IsSolid(3, 4, 31));
        Assert.True(map.IsSolid(3, 4, 63));
        Assert.False(map.IsSolid(3, 4, 1));
    }

    [Theory]
    [InlineData(-1, 0)]
    [InlineData(512, 0)]
    [InlineData(0, -1)]
    [InlineData(0, 512)]
    public void GetSolidColumn_RejectsOutOfRangeCoordinates(int x, int y)
    {
        var map = new VoxelMap();

        Assert.Throws<ArgumentOutOfRangeException>(() => map.GetSolidColumn(x, y));
    }

    [Theory]
    [InlineData(-1, 0)]
    [InlineData(512, 0)]
    [InlineData(0, -1)]
    [InlineData(0, 512)]
    public void SetSolidColumn_RejectsOutOfRangeCoordinates(int x, int y)
    {
        var map = new VoxelMap();

        Assert.Throws<ArgumentOutOfRangeException>(() => map.SetSolidColumn(x, y, 0));
    }
}
