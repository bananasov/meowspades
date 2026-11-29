using MeowSpades.Protocol.Enums;
using MeowSpades.Protocol.Models;

namespace MeowSpades.Game.Components;

/// <summary>Describes a player's stable identity and team appearance.</summary>
public record struct Identity
{
    /// <summary>Gets or sets the player's display name.</summary>
    public string Name { get; set; }

    /// <summary>Gets or sets the player's team.</summary>
    public TeamId Team { get; set; }

    /// <summary>Gets or sets the player's held block color.</summary>
    public Color BlockColor { get; set; }

    /// <summary>Creates an identity for a player that has not sent its identity packet yet.</summary>
    /// <returns>A new identity with spectator defaults.</returns>
    public static Identity CreateDefault() => new()
    {
        Name = string.Empty,
        Team = TeamId.Spectator,
        BlockColor = new Color(Blue: 111, Green: 111, Red: 111),
    };
}
