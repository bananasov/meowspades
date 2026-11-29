namespace MeowSpades.Game.Components;

/// <summary>Stores a player's accumulated score.</summary>
public record struct Score
{
    /// <summary>Gets or sets the player's score.</summary>
    public uint Value { get; set; }
}
