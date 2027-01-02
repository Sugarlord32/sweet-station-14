// SPDX-License-Identifier: AGPL-3.0-or-later
// Adapted from Funky Station's MIT-licensed ConstructionChalk.

using System.Linq;
using System.Threading.Tasks;
using Content.Server.Construction;
using Content.Server.Hands.Systems;
using Content.Shared._Funky.ConstructionChalk;
using Content.Shared.Construction.Prototypes;
using Content.Shared.Interaction;
using Content.Shared.Interaction.Events;
using Robust.Shared.Audio.Systems;
using Robust.Shared.Map;
using Robust.Shared.Physics;
using Robust.Shared.Physics.Systems;
using Robust.Shared.Prototypes;

namespace Content.Server._Funky.ConstructionChalk;

public sealed partial class ConstructionChalkSystem : SharedConstructionChalkSystem
{
    [Dependency] private IPrototypeManager _proto = default!;
    [Dependency] private ConstructionSystem _construction = default!;
    [Dependency] private HandsSystem _hands = default!;
    [Dependency] private SharedInteractionSystem _interaction = default!;
    [Dependency] private SharedTransformSystem _transform = default!;
    [Dependency] private SharedAudioSystem _audio = default!;
    [Dependency] private SharedPhysicsSystem _physics = default!;
    [Dependency] private EntityLookupSystem _lookup = default!;

    private static readonly EntProtoId ChalkMarkPrototype = "ConstructionChalkMark";

    public override void Initialize()
    {
        base.Initialize();

        SubscribeNetworkEvent<ChalkPlaceMarkEvent>(OnPlaceMark);
        SubscribeLocalEvent<ConstructionChalkMarkComponent, InteractUsingEvent>(OnMarkInteractUsing);
        SubscribeLocalEvent<ConstructionChalkComponent, UseInHandEvent>(OnUseInHand);
    }

    private void OnUseInHand(Entity<ConstructionChalkComponent> ent, ref UseInHandEvent args)
    {
        if (args.Handled)
            return;

        args.Handled = true;
    }

    private void OnPlaceMark(ChalkPlaceMarkEvent ev, EntitySessionEventArgs args)
    {
        if (args.SenderSession.AttachedEntity is not { Valid: true } user)
            return;

        if (!double.IsFinite(ev.Rotation.Theta))
            return;

        var chalk = GetEntity(ev.Chalk);
        if (!TryComp<ConstructionChalkComponent>(chalk, out var chalkComp))
            return;

        // SWEET: Verify the sender is actually holding the chalk item before accepting placement.
        if (!_hands.IsHolding(user, chalk))
            return;

        var coords = GetCoordinates(ev.Coordinates);
        if (!coords.IsValid(EntityManager))
            return;

        var mapPos = _transform.ToMapCoordinates(coords);

        if (!IsChalkableRecipe(ev.ConstructionPrototype)
            || !_proto.TryIndex<ConstructionPrototype>(ev.ConstructionPrototype, out var recipe))
        {
            return;
        }

        if (MarkAlreadyPresent(mapPos, ev.ConstructionPrototype))
            return;

        bool IgnoreOccupied(EntityUid e)
        {
            if (!TryComp<FixturesComponent>(e, out var fixtures))
                return false;

            var aabb = _physics.GetWorldAABB(e, fixtures);
            return aabb.Contains(mapPos.Position);
        }

        if (!_interaction.InRangeUnobstructed(user, mapPos, predicate: IgnoreOccupied))
            return;

        if (recipe.Conditions.Any(condition => !condition.Condition(user, coords, ev.Rotation.GetCardinalDir())))
            return;

        var mark = Spawn(ChalkMarkPrototype, coords);
        var comp = EnsureComp<ConstructionChalkMarkComponent>(mark);
        comp.ConstructionPrototype = ev.ConstructionPrototype;
        comp.Rotation = recipe.CanRotate ? ev.Rotation : Angle.Zero;
        Dirty(mark, comp);
        _transform.SetLocalRotation(mark, comp.Rotation);

        _audio.PlayPvs(chalkComp.PlaceSound, mark);
    }

    private void OnMarkInteractUsing(Entity<ConstructionChalkMarkComponent> ent, ref InteractUsingEvent args)
    {
        if (args.Handled)
            return;

        args.Handled = true;
        _ = TryBuildFromMarkAsync(ent, args.User);
    }

    private async Task TryBuildFromMarkAsync(Entity<ConstructionChalkMarkComponent> mark, EntityUid user)
    {
        if (mark.Comp.IsBuilding || Deleted(mark.Owner))
            return;

        if (mark.Comp.ConstructionPrototype is not { } protoId)
        {
            QueueDel(mark.Owner);
            return;
        }

        mark.Comp.IsBuilding = true;
        var built = false;

        try
        {
            if (!_proto.TryIndex(protoId, out var recipe))
            {
                QueueDel(mark.Owner);
                return;
            }

            var coords = Transform(mark.Owner).Coordinates;
            var rotation = mark.Comp.Rotation;

            var structure = await _construction.TryStartStructureConstructionAt(user, recipe, coords, rotation);
            built = structure is { Valid: true };
        }
        catch (Exception e)
        {
            Log.Error($"Error while building from chalk mark: {e}");
        }
        finally
        {
            if (!Deleted(mark.Owner))
            {
                if (built)
                    QueueDel(mark.Owner);
                else
                    mark.Comp.IsBuilding = false;
            }
        }
    }

    private bool IsChalkableRecipe(string constructionPrototype)
    {
        foreach (var category in _proto.EnumeratePrototypes<ChalkCategoryPrototype>())
        {
            foreach (var entry in category.Entries)
            {
                if (entry.ConstructionPrototype.Id == constructionPrototype)
                    return true;
            }
        }

        return false;
    }

    private bool MarkAlreadyPresent(MapCoordinates mapPos, string constructionPrototype)
    {
        foreach (var existing in _lookup.GetEntitiesInRange<ConstructionChalkMarkComponent>(mapPos, 0.1f))
        {
            if (existing.Comp.ConstructionPrototype?.Id == constructionPrototype)
                return true;
        }

        return false;
    }
}
