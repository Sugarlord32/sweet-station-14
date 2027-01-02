// SPDX-License-Identifier: AGPL-3.0-or-later
// Adapted from Funky Station's MIT-licensed ConstructionChalk.

using Content.Shared.Construction.Prototypes;
using Robust.Shared.Prototypes;
using Robust.Shared.Utility;

namespace Content.Shared._Funky.ConstructionChalk;

[Prototype]
public sealed partial class ChalkCategoryPrototype : IPrototype
{
    [IdDataField]
    public string ID { get; private set; } = null!;

    [DataField(required: true)]
    public LocId Name { get; private set; }

    [DataField(required: true)]
    public SpriteSpecifier Icon { get; private set; } = null!;

    [DataField(required: true)]
    public List<ChalkEntry> Entries { get; private set; } = [];
}

[DataDefinition]
public sealed partial class ChalkEntry
{
    [DataField(required: true)]
    public LocId Name { get; private set; }

    [DataField(required: true)]
    public SpriteSpecifier Icon { get; private set; } = null!;

    [DataField(required: true)]
    public ProtoId<ConstructionPrototype> ConstructionPrototype { get; private set; }
}
