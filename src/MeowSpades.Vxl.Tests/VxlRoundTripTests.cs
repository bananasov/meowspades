using MeowSpades.Vxl.Models;

namespace MeowSpades.Vxl.Tests;

public sealed class VxlRoundTripTests
{
    [Theory]
    [InlineData(VxlTestData.Hallway)]
    [InlineData(VxlTestData.Remus)]
    public void ReadWriteRead_PreservesSolidityAndSurfaceColors(string fileName)
    {
        byte[] original = VxlTestData.Read(fileName);
        VoxelMap first = VxlReader.Read(original);

        byte[] encoded = VxlTestHelpers.WriteMap(first);
        VoxelMap second = VxlReader.Read(encoded);

        VxlTestHelpers.AssertMapsEqual(first, second);
    }

    [Theory]
    [InlineData(VxlTestData.Hallway)]
    [InlineData(VxlTestData.Remus)]
    public void Write_IsIdempotent(string fileName)
    {
        byte[] original = VxlTestData.Read(fileName);
        VoxelMap first = VxlReader.Read(original);
        byte[] encodedFirst = VxlTestHelpers.WriteMap(first);

        VoxelMap second = VxlReader.Read(encodedFirst);
        byte[] encodedSecond = VxlTestHelpers.WriteMap(second);

        Assert.Equal(encodedFirst, encodedSecond);
    }

    [Fact]
    public void ReadWriteRead_FullySolidMap_PreservesSolidity()
    {
        var map = new VoxelMap();
        for (int y = 0; y < VoxelMap.SizeY; y++)
        {
            for (int x = 0; x < VoxelMap.SizeX; x++)
            {
                map.SetSolidColumn(x, y, ulong.MaxValue);
            }
        }

        byte[] encoded = VxlTestHelpers.WriteMap(map);
        VoxelMap decoded = VxlReader.Read(encoded);

        for (int y = 0; y < VoxelMap.SizeY; y++)
        {
            for (int x = 0; x < VoxelMap.SizeX; x++)
            {
                Assert.Equal(ulong.MaxValue, decoded.GetSolidColumn(x, y));
            }
        }
    }

    [Fact]
    public void ReadWriteRead_PreservesSyntheticMap()
    {
        var map = new VoxelMap();
        for (int x = 100; x <= 101; x++)
        {
            for (int y = 100; y <= 101; y++)
            {
                for (int z = 0; z <= 1; z++)
                {
                    map.SetSolid(x, y, z, true);
                    map.SetColor(x, y, z, new VoxelColor((byte)(x + z), (byte)(y + z), (byte)(x + y + z)));
                }
            }
        }

        byte[] encoded = VxlTestHelpers.WriteMap(map);
        VoxelMap decoded = VxlReader.Read(encoded);

        VxlTestHelpers.AssertMapsEqual(map, decoded);
    }
}
