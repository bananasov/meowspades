using MeowSpades.Vxl.Models;

namespace MeowSpades.Vxl.Tests;

public sealed class VxlReaderTests
{
    private static readonly byte[] EmptyColumn = [0, 64, 63, 0];

    public static TheoryData<byte[], string> InvalidPayloads => new()
    {
        { [0, 0, 64, 0], "invalid top range" },
        { [0, 2, 0, 0], "invalid top range" },
        { [66, 0, 0, 0], "invalid span length" },
        { [2, 0, 0, 0], "truncated span body or following header" },
        { [0, 0, 63, 0], "truncated final span colors" },
        { [2, 0, 0, 0, 1, 2, 3, 0, 0, 64, 63, 65], "invalid bottom range" },
        { [2, 0, 0, 0, 1, 2, 3, 0, 0, 64, 63, 0], "invalid bottom range" },
    };

    [Fact]
    public void Read_EmptyMap_ReturnsNoSolidVoxels()
    {
        VoxelMap map = VxlReader.Read(BuildVxl());

        Assert.Equal(0UL, map.GetSolidColumn(0, 0));
        Assert.Equal(0UL, map.GetSolidColumn(VoxelMap.SizeX - 1, VoxelMap.SizeY - 1));
    }

    [Fact]
    public void Read_SingleVoxel_DecodesSolidityAndColor()
    {
        byte[] column =
        [
            2, 0, 0, 0,       // span_len = 2, top_start = 0, top_end = 0, air_start = 0
            10, 20, 30, 0,    // top color record
            0, 64, 63, 1,     // final span, air_start = 1
        ];

        VoxelMap map = VxlReader.Read(BuildVxl((0, column)));

        Assert.True(map.IsSolid(0, 0, 0));
        Assert.Equal(new VoxelColor(10, 20, 30), map.GetColor(0, 0, 0));
        Assert.False(map.IsSolid(0, 0, 1));
        Assert.Equal(0UL, map.GetSolidColumn(1, 0));
    }

    [Fact]
    public void Read_FullySolidColumn_MarksEveryVoxelSolid()
    {
        byte[] column = new byte[4 + VoxelMap.SizeZ * 4];
        column[0] = 0;
        column[1] = 0;
        column[2] = VoxelMap.SizeZ - 1;
        column[3] = 0;
        for (int z = 0; z < VoxelMap.SizeZ; z++)
        {
            int offset = 4 + z * 4;
            column[offset] = (byte)z;
            column[offset + 1] = (byte)(z + 1);
            column[offset + 2] = (byte)(z + 2);
        }

        VoxelMap map = VxlReader.Read(BuildVxl((0, column)));

        Assert.Equal(ulong.MaxValue, map.GetSolidColumn(0, 0));
        for (int z = 0; z < VoxelMap.SizeZ; z++)
        {
            Assert.Equal(new VoxelColor((byte)z, (byte)(z + 1), (byte)(z + 2)), map.GetColor(0, 0, z));
        }
    }

    [Fact]
    public void Read_FinalSpan_FillsInteriorWithDirtColor()
    {
        byte[] column =
        [
            0, 1, 1, 0,       // final span, top_start = 1, top_end = 1
            10, 20, 30, 0,    // top color record
        ];

        VoxelMap map = VxlReader.Read(BuildVxl((0, column)));

        Assert.False(map.IsSolid(0, 0, 0));
        Assert.True(map.IsSolid(0, 0, 1));
        Assert.Equal(new VoxelColor(10, 20, 30), map.GetColor(0, 0, 1));

        for (int z = 2; z < VoxelMap.SizeZ; z++)
        {
            Assert.True(map.IsSolid(0, 0, z));
            Assert.Equal(new VoxelColor(40, 64, 103), map.GetColor(0, 0, z));
        }
    }

    [Fact]
    public void Read_NonFinalSpan_DecodesTopBottomAndInterior()
    {
        byte[] column =
        [
            3, 0, 0, 0,       // span_len = 3, top_start = 0, top_end = 0, air_start = 0
            10, 20, 30, 0,    // top color at z = 0
            40, 50, 60, 0,    // bottom color at z = 3
            0, 5, 5, 4,       // final span, top_start = 5, top_end = 5, air_start = 4
            70, 80, 90, 0,    // top color at z = 5
        ];

        VoxelMap map = VxlReader.Read(BuildVxl((0, column)));

        Assert.True(map.IsSolid(0, 0, 0));
        Assert.Equal(new VoxelColor(10, 20, 30), map.GetColor(0, 0, 0));

        Assert.True(map.IsSolid(0, 0, 1));
        Assert.Equal(new VoxelColor(40, 64, 103), map.GetColor(0, 0, 1));
        Assert.True(map.IsSolid(0, 0, 2));
        Assert.Equal(new VoxelColor(40, 64, 103), map.GetColor(0, 0, 2));

        Assert.True(map.IsSolid(0, 0, 3));
        Assert.Equal(new VoxelColor(40, 50, 60), map.GetColor(0, 0, 3));

        Assert.False(map.IsSolid(0, 0, 4));

        Assert.True(map.IsSolid(0, 0, 5));
        Assert.Equal(new VoxelColor(70, 80, 90), map.GetColor(0, 0, 5));

        for (int z = 6; z < VoxelMap.SizeZ; z++)
        {
            Assert.True(map.IsSolid(0, 0, z));
            Assert.Equal(new VoxelColor(40, 64, 103), map.GetColor(0, 0, z));
        }
    }

    [Fact]
    public void Read_NonFinalSpanWithEmptyTopSection_DecodesBottom()
    {
        byte[] column =
        [
            2, 1, 0, 0,       // span_len = 2, top_start = 1, top_end = 0 (empty top), air_start = 0
            40, 50, 60, 0,    // bottom color at z = 1
            0, 64, 63, 2,     // final span, air_start = 2
        ];

        VoxelMap map = VxlReader.Read(BuildVxl((0, column)));

        Assert.False(map.IsSolid(0, 0, 0));
        Assert.True(map.IsSolid(0, 0, 1));
        Assert.Equal(new VoxelColor(40, 50, 60), map.GetColor(0, 0, 1));
        Assert.False(map.IsSolid(0, 0, 2));
    }

    [Fact]
    public void Read_TruncatedSpanHeader_Throws()
    {
        InvalidDataException exception = AssertInvalid([]);

        Assert.Contains("column 0", exception.Message);
        Assert.Contains("truncated span header", exception.Message);
    }

    [Fact]
    public void Read_TruncatedSpanHeaderAfterFirstColumn_Throws()
    {
        InvalidDataException exception = AssertInvalid(EmptyColumn);

        Assert.Contains("column 1", exception.Message);
        Assert.Contains("truncated span header", exception.Message);
    }

    [Theory]
    [MemberData(nameof(InvalidPayloads))]
    public void Read_InvalidData_ThrowsWithReason(byte[] data, string reason)
    {
        InvalidDataException exception = AssertInvalid(data);

        Assert.Contains("column 0", exception.Message);
        Assert.Contains(reason, exception.Message);
    }

    [Fact]
    public void Read_TrailingBytes_AreIgnored()
    {
        byte[] data = [.. BuildVxl(), 1, 2, 3, 4];

        VoxelMap map = VxlReader.Read(data);

        Assert.Equal(0UL, map.GetSolidColumn(0, 0));
    }

    [Theory]
    [InlineData(VxlTestData.Hallway)]
    [InlineData(VxlTestData.Remus)]
    public void Read_RealMap_ProducesSolidVoxels(string fileName)
    {
        byte[] data = VxlTestData.Read(fileName);

        VoxelMap map = VxlReader.Read(data);

        Assert.True(VxlTestHelpers.CountSolidVoxels(map) > 0);
    }

    private static InvalidDataException AssertInvalid(byte[] data) =>
        Assert.Throws<InvalidDataException>(() =>
        {
            _ = VxlReader.Read(data);
        });

    /// <summary>Builds a full VXL payload, filling every unspecified column with the empty sentinel.</summary>
    private static byte[] BuildVxl(params (int Column, byte[] Data)[] columns)
    {
        using var stream = new MemoryStream();
        int next = 0;

        foreach ((int column, byte[] data) in columns.OrderBy(entry => entry.Column))
        {
            while (next < column)
            {
                stream.Write(EmptyColumn);
                next++;
            }

            stream.Write(data);
            next++;
        }

        while (next < VoxelMap.ColumnCount)
        {
            stream.Write(EmptyColumn);
            next++;
        }

        return stream.ToArray();
    }
}
