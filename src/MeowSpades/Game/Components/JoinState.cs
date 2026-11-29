using MeowSpades.Protocol.Enums;

namespace MeowSpades.Game.Components;

/// <summary>Tracks a player's progress through the initial join handshake.</summary>
public record struct JoinState
{
    /// <summary>The default number of seconds a client has to finish joining.</summary>
    public const float DefaultTimeoutSeconds = 30f;

    /// <summary>Gets or sets whether the client has sent its initial identity data.</summary>
    public bool IdentityReceived { get; set; }

    /// <summary>Gets or sets whether the existing-player roster has been sent to the client.</summary>
    public bool RosterSent { get; set; }

    /// <summary>Gets or sets the team selected by the client, or <see langword="null"/> when no selection has been made.</summary>
    public TeamId? DesiredTeam { get; set; }

    /// <summary>Gets or sets the weapon selected by the client, or <see langword="null"/> when no selection has been made.</summary>
    public WeaponType? DesiredWeapon { get; set; }

    /// <summary>Gets or sets the seconds remaining before the join attempt times out.</summary>
    public float TimeoutSeconds { get; set; }

    /// <summary>Gets a value indicating whether the client has selected both a team and a weapon.</summary>
    public readonly bool HasSelectedLoadout => DesiredTeam is not null && DesiredWeapon is not null;

    /// <summary>Creates a join state with the default timeout.</summary>
    /// <returns>A new join state.</returns>
    public static JoinState CreateDefault() => new() { TimeoutSeconds = DefaultTimeoutSeconds };
}
