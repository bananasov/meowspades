using MeowSpades.Protocol.Enums;

namespace MeowSpades.Game.Components;

/// <summary>Describes a player's selected weapon and held tool.</summary>
public record struct Loadout
{
    /// <summary>Gets or sets the weapon identifier.</summary>
    public byte Weapon { get; set; }

    /// <summary>Gets or sets the currently held tool.</summary>
    public ToolType Tool { get; set; }
}
