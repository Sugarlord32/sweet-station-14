// SPDX-License-Identifier: AGPL-3.0-or-later
// Adapted from Funky Station's MIT-licensed ConstructionChalk.

using Content.Client.Construction;
using Content.Shared.Construction.Prototypes;
using Robust.Client.GameObjects;
using Robust.Client.Placement;
using Robust.Shared.Map;
using Robust.Shared.Prototypes;

namespace Content.Client._Funky.ConstructionChalk;

public sealed class ChalkPlacementHijack(
    IEntityManager entMan,
    IPrototypeManager protoMan,
    EntityUid chalk,
    ConstructionPrototype prototype,
    Action<EntityUid, string, EntityCoordinates, Angle> onPlace)
    : PlacementHijack
{
    private readonly ConstructionSystem _constructionSystem = entMan.System<ConstructionSystem>();

    public override bool CanRotate { get; } = prototype.CanRotate;

    public EntityUid Chalk => chalk;

    public override bool HijackPlacementRequest(EntityCoordinates coordinates)
    {
        onPlace(chalk, prototype.ID, coordinates, Manager.Direction.ToAngle());
        return true;
    }

    public override bool HijackDeletion(EntityUid entity) => true;

    public override void StartHijack(PlacementSystem manager)
    {
        base.StartHijack(manager);

        if (!_constructionSystem.TryGetRecipePrototype(prototype.ID, out var targetProtoId))
            return;

        if (!protoMan.HasIndex(targetProtoId))
            return;

        var targetUid = entMan.Spawn(targetProtoId);
        try
        {
            if (entMan.TryGetComponent<SpriteComponent>(targetUid, out var sprite))
            {
                entMan.System<AppearanceSystem>().OnChangeData(targetUid, sprite);
                manager.PreparePlacementSprite((targetUid, sprite));
            }
        }
        finally
        {
            entMan.DeleteEntity(targetUid);
        }
    }
}
