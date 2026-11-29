using System.Buffers;
using System.IO.Compression;
using MeowSpades.Vxl;
using MeowSpades.Vxl.Models;

namespace MeowSpades.Game.Maps;

/// <summary>Loads voxel maps and prepares their compressed network representation.</summary>
public static class MapLoader
{
    /// <summary>The default number of compressed bytes carried by each map chunk.</summary>
    public const int DefaultChunkSize = 8 * 1024;

    /// <summary>Loads a VXL map from disk and prepares it for transfer.</summary>
    /// <param name="path">The path to the VXL file.</param>
    /// <param name="chunkSize">The number of compressed bytes per transfer chunk.</param>
    /// <returns>The prepared map asset.</returns>
    /// <exception cref="IOException">The file could not be read.</exception>
    /// <exception cref="InvalidDataException">The file is not a valid VXL map.</exception>
    public static MapAsset Load(string path, int chunkSize = DefaultChunkSize)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(path);
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(chunkSize);

        byte[] vxl = File.ReadAllBytes(path);
        VoxelMap map = VxlReader.Read(vxl);

        string name = Path.GetFileNameWithoutExtension(path);
        if (string.IsNullOrWhiteSpace(name))
        {
            name = "map";
        }

        return Create(name, map, chunkSize);
    }

    /// <summary>Creates a transferable map asset for an empty voxel map.</summary>
    /// <param name="name">The map's display name.</param>
    /// <param name="chunkSize">The number of compressed bytes per transfer chunk.</param>
    /// <returns>The prepared map asset.</returns>
    public static MapAsset CreateEmpty(string name = "empty", int chunkSize = DefaultChunkSize)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(name);
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(chunkSize);

        return Create(name, new VoxelMap(), chunkSize);
    }

    private static MapAsset Create(string name, VoxelMap map, int chunkSize)
    {
        (byte[] compressedVxl, uint uncompressedSize) = Compress(map);
        ReadOnlyMemory<byte>[] chunks = Split(compressedVxl, chunkSize);

        return new MapAsset(name, map, compressedVxl, chunks, uncompressedSize);
    }

    private static (byte[] CompressedVxl, uint UncompressedSize) Compress(VoxelMap map)
    {
        using var output = new MemoryStream();
        uint uncompressedSize = 0;
        byte[] buffer = ArrayPool<byte>.Shared.Rent(VxlWriter.GetMaxSize(VoxelMap.SizeX));

        try
        {
            using var zlib = new ZLibStream(output, CompressionLevel.SmallestSize, leaveOpen: true);

            for (int startColumn = 0; startColumn < VoxelMap.ColumnCount; startColumn += VoxelMap.SizeX)
            {
                int written = VxlWriter.Write(map, buffer, startColumn, VoxelMap.SizeX);
                zlib.Write(buffer.AsSpan(0, written));
                uncompressedSize = checked(uncompressedSize + (uint)written);
            }
        }
        finally
        {
            ArrayPool<byte>.Shared.Return(buffer);
        }

        return (output.ToArray(), uncompressedSize);
    }

    private static ReadOnlyMemory<byte>[] Split(byte[] compressedVxl, int chunkSize)
    {
        int chunkCount = (compressedVxl.Length + chunkSize - 1) / chunkSize;
        var chunks = new ReadOnlyMemory<byte>[chunkCount];

        for (int i = 0; i < chunks.Length; i++)
        {
            int offset = i * chunkSize;
            chunks[i] = compressedVxl.AsMemory(offset, Math.Min(chunkSize, compressedVxl.Length - offset));
        }

        return chunks;
    }
}
