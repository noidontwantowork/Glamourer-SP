using Dalamud.Game.ClientState.Objects.Enums;
using Penumbra.GameData.Actors;
using Penumbra.GameData.Enums;

namespace Glamourer.State;

public static class HumanModelPolicy
{
    /// <summary> Mounts, companions and ornaments can be turned into humans as well in the SP version. </summary>
    public static bool AllowsHumanModelOverride(in ActorIdentifier identifier)
        => identifier.Kind is ObjectKind.Companion or ObjectKind.Mount or ObjectKind.Ornament
         || identifier is { Type: IdentifierType.Owned, Kind: ObjectKind.BattleNpc };
}
