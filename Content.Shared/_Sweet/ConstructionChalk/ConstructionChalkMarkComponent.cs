// SPDX-License-Identifier: AGPL-3.0-or-later
// Adapted from Funky Station's MIT-licensed ConstructionChalk.

using Content.Shared.Construction.Prototypes;
using Robust.Shared.Audio;
using Robust.Shared.GameStates;
using Robust.Shared.Prototypes;

namespace Content.Shared._Sweet.ConstructionChalk;

/// <summary>
/// A placed translucent blueprint mark showing Engineers what to construct on this tile.
/// </summary>
[RegisterComponent, NetworkedComponent, AutoGenerateComponentState(true)]
public sealed partial class ConstructionChalkMarkComponent : Component
{
    [DataField, AutoNetworkedField]
    public ProtoId<ConstructionPrototype>? ConstructionPrototype;

    [DataField, AutoNetworkedField]
    public Angle Rotation = Angle.Zero;

    [DataField]
    public SoundSpecifier EraseSound = new SoundPathSpecifier("/Audio/Items/wirebrushing.ogg");

    [ViewVariables]
    public bool IsBuilding;
}
