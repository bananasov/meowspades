using Arch.Core;
using MeowSpades.Game.Models;

namespace MeowSpades.Game.Network;

/// <summary>Describes the server state available to an inbound packet handler.</summary>
/// <param name="Server">The shared server context.</param>
/// <param name="World">The ECS world that owns the sending player.</param>
/// <param name="PlayerId">The sending player's slot identifier.</param>
/// <param name="Slot">The sending player's slot.</param>
public readonly record struct InboundPacketContext(
    ServerContext Server,
    World World,
    byte PlayerId,
    PlayerSlot Slot
);
