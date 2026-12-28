// SPDX-License-Identifier: AGPL-3.0-or-later
// Adapted from Funky Station's MIT-licensed ConstructionChalk.

using System.Linq;
using Content.Client.Construction;
using Content.Client.UserInterface.Controls;
using Content.Shared._Sweet.ConstructionChalk;
using Content.Shared.Construction.Prototypes;
using Content.Shared.Interaction.Events;
using Robust.Client.GameObjects;
using Robust.Client.Placement;
using Robust.Client.Placement.Modes;
using Robust.Shared.Enums;
using Robust.Shared.Map;
using Robust.Shared.Prototypes;
using Robust.Shared.Timing;

namespace Content.Client._Sweet.ConstructionChalk;

public sealed partial class ConstructionChalkSystem : SharedConstructionChalkSystem
{
    [Dependency] private IEntityManager _entMan = default!;
    [Dependency] private IPrototypeManager _proto = default!;
    [Dependency] private PlacementSystem _placement = default!;
    [Dependency] private ConstructionSystem _construction = default!;
    [Dependency] private SpriteSystem _sprite = default!;
    [Dependency] private IGameTiming _timing = default!;

    private SimpleRadialMenu? _menu;

    public override void Initialize()
    {
        base.Initialize();

        SubscribeLocalEvent<ConstructionChalkComponent, UseInHandEvent>(OnUseInHand);
        SubscribeLocalEvent<ConstructionChalkComponent, EntParentChangedMessage>(OnParentChanged);
        SubscribeLocalEvent<ConstructionChalkMarkComponent, AfterAutoHandleStateEvent>(OnMarkState);
        SubscribeLocalEvent<ConstructionChalkMarkComponent, ComponentStartup>(OnMarkStartup);
    }

    private void OnParentChanged(Entity<ConstructionChalkComponent> ent, ref EntParentChangedMessage args)
    {
        if (_placement.Hijack is ChalkPlacementHijack hijack
            && hijack.Chalk == ent.Owner)
        {
            _placement.Clear();
        }
    }

    private void OnUseInHand(Entity<ConstructionChalkComponent> ent, ref UseInHandEvent args)
    {
        if (args.Handled)
            return;

        args.Handled = true;

        if (!_timing.IsFirstTimePredicted)
            return;

        OpenMenu(ent);
    }

    private void OpenMenu(Entity<ConstructionChalkComponent> chalk)
    {
        _menu?.Close();
        _menu = new SimpleRadialMenu();

        var options = new List<RadialMenuOptionBase>();

        foreach (var category in _proto.EnumeratePrototypes<ChalkCategoryPrototype>())
        {
            var entries = new List<RadialMenuOptionBase>();

            foreach (var entry in category.Entries)
            {
                var protoId = entry.ConstructionPrototype.Id;
                entries.Add(new RadialMenuActionOption<string>(
                    s => OnEntrySelected(chalk, s),
                    protoId)
                {
                    ToolTip = Loc.GetString(entry.Name),
                    IconSpecifier = RadialMenuIconSpecifier.With(entry.Icon),
                });
            }

            if (entries.Count == 0)
                continue;

            options.Add(new RadialMenuNestedLayerOption(entries)
            {
                ToolTip = Loc.GetString(category.Name),
                IconSpecifier = RadialMenuIconSpecifier.With(category.Icon),
            });
        }

        _menu.SetButtons(options);
        _menu.OpenOverMouseScreenPosition();
    }

    private void OnEntrySelected(Entity<ConstructionChalkComponent> chalk, string constructionPrototype)
    {
        if (!_proto.TryIndex<ConstructionPrototype>(constructionPrototype, out var recipe))
            return;

        var hijack = new ChalkPlacementHijack(_entMan, _proto, chalk.Owner, recipe, RequestPlaceMark);
        var placementMode = recipe.PlacementMode == nameof(SnapgridCenter)
            ? nameof(ChalkSnapgridCenter)
            : recipe.PlacementMode;

        _placement.BeginPlacing(new PlacementInformation
        {
            IsTile = false,
            PlacementOption = placementMode,
        }, hijack);
    }

    private void RequestPlaceMark(EntityUid chalk, string constructionPrototype, EntityCoordinates coordinates, Angle rotation)
    {
        RaisePredictiveEvent(new ChalkPlaceMarkEvent(
            GetNetEntity(chalk),
            GetNetCoordinates(coordinates),
            constructionPrototype,
            rotation));
    }

    private void OnMarkStartup(Entity<ConstructionChalkMarkComponent> ent, ref ComponentStartup args)
    {
        UpdateMarkVisuals(ent);
    }

    private void OnMarkState(Entity<ConstructionChalkMarkComponent> ent, ref AfterAutoHandleStateEvent args)
    {
        UpdateMarkVisuals(ent);
    }

    private void UpdateMarkVisuals(Entity<ConstructionChalkMarkComponent> ent)
    {
        if (ent.Comp.ConstructionPrototype is not { } protoId)
            return;

        if (!_construction.TryGetRecipePrototype(protoId, out var targetProtoId)
            || !_proto.TryIndex(targetProtoId, out var targetProto))
        {
            return;
        }

        if (!TryComp<SpriteComponent>(ent.Owner, out var sprite))
            return;

        if (targetProto.TryComp(out IconComponent? icon, EntityManager.ComponentFactory))
        {
            _sprite.AddBlankLayer((ent.Owner, sprite), 0);
            _sprite.LayerSetSprite((ent.Owner, sprite), 0, icon.Icon);
            sprite.LayerSetShader(0, "unshaded");
            _sprite.LayerSetVisible((ent.Owner, sprite), 0, true);
        }
        else if (targetProto.Components.ContainsKey("Sprite"))
        {
            var dummy = _entMan.SpawnEntity(targetProtoId, MapCoordinates.Nullspace);
            try
            {
                var targetSprite = EnsureComp<SpriteComponent>(dummy);
                _entMan.System<AppearanceSystem>().OnChangeData(dummy, targetSprite);
                var markDrawDepth = sprite.DrawDepth;
                _sprite.CopySprite((dummy, targetSprite), (ent.Owner, sprite));
                _sprite.SetDrawDepth((ent.Owner, sprite), markDrawDepth);

                for (var i = 0; i < sprite.AllLayers.Count(); i++)
                {
                    sprite.LayerSetShader(i, "unshaded");
                }
            }
            finally
            {
                QueueDel(dummy);
            }
        }
        else
        {
            return;
        }

        _sprite.SetColor((ent.Owner, sprite), new Color(130, 210, 255, 150));
    }
}
