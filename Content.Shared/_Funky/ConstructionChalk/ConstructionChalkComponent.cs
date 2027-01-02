// SPDX-License-Identifier: AGPL-3.0-or-later
// Adapted from Funky Station's MIT-licensed ConstructionChalk.

using Robust.Shared.Audio;
using Robust.Shared.GameStates;

namespace Content.Shared._Funky.ConstructionChalk;

/// <summary>
/// Tool that places translucent blueprint marks on floor tiles for Engineers to build.
/// </summary>
[RegisterComponent, NetworkedComponent]
public sealed partial class ConstructionChalkComponent : Component
{
    [DataField]
    public SoundSpecifier PlaceSound = new SoundPathSpecifier("/Audio/Items/pen_click.ogg");
}
