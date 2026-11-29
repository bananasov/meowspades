namespace MeowSpades.Game.Network;

/// <summary>Identifies why the server disconnected a client.</summary>
/// <remarks>Handling of values that are not listed here is not specified. The software MUST handle unknown values safely.</remarks>
public enum DisconnectReason
{
    /// <summary>The client timed out.</summary>
    TimedOut = 0,

    /// <summary>The client was banned.</summary>
    Banned = 1,

    /// <summary>The client was kicked during map transfer.</summary>
    Kicked = 2,

    /// <summary>The client used an unsupported protocol version during map transfer.</summary>
    WrongVersion = 3,

    /// <summary>The server was full during map transfer.</summary>
    ServerFull = 4,

    /// <summary>The server shut down during map transfer.</summary>
    ServerShutdown = 5,

    /// <summary>The client was banned while in-game.</summary>
    BannedInGame = 8,

    /// <summary>The server was full while the client was in-game.</summary>
    ServerFullInGame = 9,

    /// <summary>The client was kicked while in-game.</summary>
    KickedInGame = 10,

    /// <summary>The client used an unsupported protocol version while in-game.</summary>
    WrongVersionInGame = 11,

    /// <summary>The client used an invalid name.</summary>
    InvalidName = 20,

    /// <summary>The server shut down using the alternate shutdown code.</summary>
    ServerShutdownAlternate = 61,
}
