using System.Numerics;

namespace MeowSpades.Config;

/// <summary>Defines a spawn line segment between two points.</summary>
/// <param name="Start">The first endpoint of the spawn segment.</param>
/// <param name="End">The second endpoint of the spawn segment.</param>
public readonly record struct SpawnArea(Vector3 Start, Vector3 End)
{
    /// <summary>Gets the midpoint of the spawn segment.</summary>
    public Vector3 Center => (Start + End) * 0.5f;

    /// <summary>Gets a random point along the spawn segment.</summary>
    /// <returns>A point between <see cref="Start"/> and <see cref="End"/>.</returns>
    public Vector3 GetSpawnPosition() => Vector3.Lerp(Start, End, Random.Shared.NextSingle());
}
