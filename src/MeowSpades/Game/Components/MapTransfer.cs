namespace MeowSpades.Game.Components;

/// <summary>Tracks a player's progress through an outbound map transfer.</summary>
public record struct MapTransfer
{
    /// <summary>The index of the next compressed map chunk to send.</summary>
    public int NextChunkIndex { get; set; }
}
