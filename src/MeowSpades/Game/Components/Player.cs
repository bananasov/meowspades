using MeowSpades.Game.Network;

namespace MeowSpades.Game.Components;

/// <summary>Identifies the player associated with an entity.</summary>
public record struct Player
{
    public uint EnetPeerId { get; set; }

    /// <summary>The unique identifier of the player's current ENet connection.</summary>
    public uint ConnectId { get; set; }

    /// <summary>The player's identifier.</summary>
    public byte PlayerID { get; set; }

    /// <summary>The player's current game state.</summary>
    public PlayerState State { get; set; }
}
