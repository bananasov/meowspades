using MeowSpades.Vxl.Models;

namespace MeowSpades.Vxl.Tests;

public sealed class VxlWriterTests
{
    [Fact]
    public void GetMaxSize_Default_ReturnsFullMapCapacity()
    {
        int expected = VoxelMap.ColumnCount * (VoxelMap.SizeZ + 1) * 4;

        Assert.Equal(expected, VxlWriter.GetMaxSize());
    }

    [Theory]
    [InlineData(0, 0)]
    [InlineData(1, 260)]
    [InlineData(2, 520)]
    public void GetMaxSize_ReturnsColumnCapacity(int columnCount, int expected)
    {
        Assert.Equal(expected, VxlWriter.GetMaxSize(columnCount));
    }

    [Theory]
    [InlineData(-1)]
    [InlineData(VoxelMap.ColumnCount + 1)]
    public void GetMaxSize_RejectsInvalidColumnCount(int columnCount)
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => VxlWriter.GetMaxSize(columnCount));
    }

    [Fact]
    public void Write_NullMap_Throws()
    {
        byte[] destination = new byte[VxlWriter.GetMaxSize(1)];

        Assert.Throws<ArgumentNullException>(() =>
        {
            _ = VxlWriter.Write(null!, destination);
        });
    }

    [Theory]
    [InlineData(-1, 1)]
    [InlineData(0, -1)]
    [InlineData(VoxelMap.ColumnCount, 1)]
    [InlineData(0, VoxelMap.ColumnCount + 1)]
    public void Write_RejectsInvalidColumnRange(int startColumn, int columnCount)
    {
        var map = new VoxelMap();
        byte[] destination = new byte[1];

        Assert.Throws<ArgumentOutOfRangeException>(() =>
        {
            _ = VxlWriter.Write(map, destination, startColumn, columnCount);
        });
    }

    [Fact]
    public void Write_EmptyMap_WritesEmptyColumnSentinel()
    {
        var map = new VoxelMap();
        byte[] destination = new byte[VxlWriter.GetMaxSize(1)];

        int written = VxlWriter.Write(map, destination, 0, 1);

        Assert.Equal(4, written);
        Assert.Equal(new byte[] { 0, 64, 63, 0 }, destination[..written]);
    }

    [Fact]
    public void Write_SingleVoxel_WritesExpectedBytes()
    {
        var map = new VoxelMap();
        map.SetSolid(0, 0, 0, true);
        map.SetColor(0, 0, 0, new VoxelColor(10, 20, 30));
        byte[] destination = new byte[VxlWriter.GetMaxSize(1)];

        int written = VxlWriter.Write(map, destination, 0, 1);

        byte[] expected =
        [
            2, 0, 0, 0,
            10, 20, 30, 0,
            0, 64, 63, 1,
        ];
        Assert.Equal(expected, destination[..written]);
    }

    [Fact]
    public void Write_FullySolidColumn_WritesEveryColorRecord()
    {
        var map = new VoxelMap();
        for (int z = 0; z < VoxelMap.SizeZ; z++)
        {
            map.SetSolid(0, 0, z, true);
            map.SetColor(0, 0, z, new VoxelColor((byte)z, (byte)(z + 1), (byte)(z + 2)));
        }

        byte[] destination = new byte[VxlWriter.GetMaxSize(1)];

        int written = VxlWriter.Write(map, destination, 0, 1);

        Assert.Equal(4 + VoxelMap.SizeZ * 4, written);
        Assert.Equal(new byte[] { 0, 0, 63, 0 }, destination[..4]);
        for (int z = 0; z < VoxelMap.SizeZ; z++)
        {
            int offset = 4 + z * 4;
            Assert.Equal((byte)z, destination[offset]);
            Assert.Equal((byte)(z + 1), destination[offset + 1]);
            Assert.Equal((byte)(z + 2), destination[offset + 2]);
            Assert.Equal((byte)0, destination[offset + 3]);
        }
    }

    [Fact]
    public void Write_DestinationTooSmall_Throws()
    {
        var map = new VoxelMap();
        map.SetSolid(0, 0, 0, true);
        byte[] destination = new byte[4];

        Assert.Throws<ArgumentException>(() =>
        {
            _ = VxlWriter.Write(map, destination, 0, 1);
        });
    }

    [Fact]
    public void Write_ColumnRange_WritesOnlyRequestedColumns()
    {
        var map = new VoxelMap();
        map.SetSolid(1, 0, 0, true);
        map.SetColor(1, 0, 0, new VoxelColor(10, 20, 30));
        byte[] destination = new byte[VxlWriter.GetMaxSize(1)];

        int written = VxlWriter.Write(map, destination, 1, 1);

        byte[] expected =
        [
            2, 0, 0, 0,
            10, 20, 30, 0,
            0, 64, 63, 1,
        ];
        Assert.Equal(expected, destination[..written]);
    }

    [Fact]
    public void Write_MultipleColumns_WritesEachColumnInOrder()
    {
        var map = new VoxelMap();
        map.SetSolid(1, 0, 0, true);
        map.SetColor(1, 0, 0, new VoxelColor(10, 20, 30));
        byte[] destination = new byte[VxlWriter.GetMaxSize(2)];

        int written = VxlWriter.Write(map, destination, 0, 2);

        byte[] expected =
        [
            0, 64, 63, 0,       // column 0 is empty
            2, 0, 0, 0,         // column 1 span header
            10, 20, 30, 0,      // column 1 top color
            0, 64, 63, 1,       // column 1 final span
        ];
        Assert.Equal(expected, destination[..written]);
    }

    [Fact]
    public void Write_SurroundedVoxel_IsOmittedAndReconstructedAsDirt()
    {
        var map = new VoxelMap();
        for (int x = 100; x <= 102; x++)
        {
            for (int y = 100; y <= 102; y++)
            {
                for (int z = 0; z <= 2; z++)
                {
                    map.SetSolid(x, y, z, true);
                    map.SetColor(x, y, z, new VoxelColor(1, 2, 3));
                }
            }
        }

        byte[] encoded = VxlTestHelpers.WriteMap(map);
        VoxelMap decoded = VxlReader.Read(encoded);

        Assert.True(decoded.IsSolid(101, 101, 1));
        Assert.Equal(new VoxelColor(40, 64, 103), decoded.GetColor(101, 101, 1));
        Assert.Equal(new VoxelColor(1, 2, 3), decoded.GetColor(101, 101, 0));
        Assert.Equal(new VoxelColor(1, 2, 3), decoded.GetColor(101, 101, 2));
    }
}
