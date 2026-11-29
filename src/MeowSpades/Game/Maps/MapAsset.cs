using MeowSpades.Vxl.Models;

namespace MeowSpades.Game.Maps;

/// <summary>Contains a loaded voxel map and its precomputed network transfer data.</summary>
public sealed class MapAsset
{
    private readonly ReadOnlyMemory<byte>[] _chunks;

    /// <summary>Initializes a map asset.</summary>
    /// <param name="name">The map's display name.</param>
    /// <param name="map">The decoded voxel map.</param>
    /// <param name="compressedVxl">The map encoded as one zlib stream.</param>
    /// <param name="chunks">The compressed stream split into transfer chunks.</param>
    /// <param name="uncompressedSize">The number of uncompressed VXL bytes.</param>
    public MapAsset(
        string name,
        VoxelMap map,
        ReadOnlyMemory<byte> compressedVxl,
        ReadOnlyMemory<byte>[] chunks,
        uint uncompressedSize)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(name);
        ArgumentNullException.ThrowIfNull(map);
        ArgumentNullException.ThrowIfNull(chunks);

        Name = name;
        Map = map;
        CompressedVxl = compressedVxl;
        _chunks = chunks;
        UncompressedSize = uncompressedSize;
    }

    /// <summary>Gets the map's display name.</summary>
    public string Name { get; }

    /// <summary>Gets the decoded voxel map used by gameplay systems.</summary>
    public VoxelMap Map { get; }

    /// <summary>Gets the map encoded as a single zlib stream.</summary>
    public ReadOnlyMemory<byte> CompressedVxl { get; }

    /// <summary>Gets the compressed stream split into ordered transfer chunks.</summary>
    public IReadOnlyList<ReadOnlyMemory<byte>> Chunks => _chunks;

    /// <summary>Gets the number of uncompressed VXL bytes.</summary>
    public uint UncompressedSize { get; }
}
