// SPDX-License-Identifier: AGPL-3.0-or-later
// Adapted from Funky Station's MIT-licensed ConstructionChalk.

using Robust.Shared.Map;
using Robust.Shared.Serialization;

namespace Content.Shared._Funky.ConstructionChalk;

[Serializable, NetSerializable]
public sealed class ChalkPlaceMarkEvent(
    NetEntity chalk,
    NetCoordinates coordinates,
    string constructionPrototype,
    Angle rotation)
    : EntityEventArgs
{
    public NetEntity Chalk = chalk;
    public NetCoordinates Coordinates = coordinates;
    public string ConstructionPrototype = constructionPrototype;
    public Angle Rotation = rotation;
}
