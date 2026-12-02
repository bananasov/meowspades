using System.Numerics;
using MeowSpades.Protocol.Enums;
using MeowSpades.Protocol.Models;
using MeowSpades.Protocol.State;

namespace MeowSpades.Game.State;

/// <summary>Stores the shared match configuration and mode-specific state.</summary>
public sealed class MatchState
{
    /// <summary>Gets or sets the fog color.</summary>
    public Color FogColor { get; set; }

    /// <summary>Gets or sets the first team's color.</summary>
    public Color Team1Color { get; set; }

    /// <summary>Gets or sets the second team's color.</summary>
    public Color Team2Color { get; set; }

    /// <summary>Gets or sets the first team's name.</summary>
    public string Team1Name { get; set; } = string.Empty;

    /// <summary>Gets or sets the second team's name.</summary>
    public string Team2Name { get; set; } = string.Empty;

    /// <summary>Gets or sets the game mode.</summary>
    public GameMode Mode { get; set; }

    /// <summary>Gets or sets the Capture the Flag state when <see cref="Mode"/> is CTF.</summary>
    public CaptureTheFlagState? CaptureTheFlag { get; set; }

    /// <summary>Gets or sets the Territory Control territories when <see cref="Mode"/> is TC.</summary>
    public ReadOnlyMemory<TerritoryState> Territories { get; set; } = ReadOnlyMemory<TerritoryState>.Empty;

    /// <summary>Creates the default Capture the Flag match state.</summary>
    /// <returns>A new match state with the default teams and bases.</returns>
    public static MatchState CreateDefault()
    {
        var team1Base = new Vector3(128, 128, 32);
        var team2Base = new Vector3(384, 384, 32);

        return new MatchState
        {
            FogColor = new Color(Blue: 128, Green: 128, Red: 128),
            Team1Color = new Color(Blue: 255, Green: 0, Red: 0),
            Team2Color = new Color(Blue: 0, Green: 255, Red: 0),
            Team1Name = "Blue",
            Team2Name = "Green",
            Mode = GameMode.CaptureTheFlag,
            CaptureTheFlag = new CaptureTheFlagState(
                Team1Score: 0,
                Team2Score: 0,
                CaptureLimit: 10,
                IntelFlags: 0,
                Team1Intel: new IntelLocationData(
                    IsHeld: false,
                    HoldingPlayerId: 0,
                    GroundPosition: team1Base),
                Team2Intel: new IntelLocationData(
                    IsHeld: false,
                    HoldingPlayerId: 0,
                    GroundPosition: team2Base),
                Team1Base: team1Base,
                Team2Base: team2Base),
        };
    }

    /// <summary>Creates the state packet sent after map transfer.</summary>
    /// <param name="playerId">The local player's identifier.</param>
    /// <returns>The state packet for the current match state.</returns>
    public StateDataPacket CreateStatePacket(byte playerId) => new(
        PlayerId: playerId,
        FogColor: FogColor,
        Team1Color: Team1Color,
        Team2Color: Team2Color,
        Team1Name: Team1Name,
        Team2Name: Team2Name,
        Mode: Mode,
        CaptureTheFlag: CaptureTheFlag,
        Territories: Territories);

    /// <summary>Gets a spawn position for a player on the specified team.</summary>
    /// <param name="team">The player's team.</param>
    /// <returns>The spawn position.</returns>
    public Vector3 GetSpawnPosition(TeamId team) => team switch
    {
        TeamId.Blue => CaptureTheFlag?.Team1Base ?? new Vector3(128, 128, 32),
        TeamId.Green => CaptureTheFlag?.Team2Base ?? new Vector3(384, 384, 32),
        _ => new Vector3(256, 256, 32),
    };
}
