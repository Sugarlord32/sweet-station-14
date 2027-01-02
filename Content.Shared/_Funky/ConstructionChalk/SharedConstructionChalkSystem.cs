// SPDX-License-Identifier: AGPL-3.0-or-later
// Adapted from Funky Station's MIT-licensed ConstructionChalk.

using Content.Shared.Examine;
using Content.Shared.Verbs;
using Robust.Shared.Audio.Systems;
using Robust.Shared.Network;
using Robust.Shared.Prototypes;

namespace Content.Shared._Funky.ConstructionChalk;

public abstract partial class SharedConstructionChalkSystem : EntitySystem
{
    [Dependency] private INetManager _net = default!;
    [Dependency] private IPrototypeManager _proto = default!;
    [Dependency] private SharedAudioSystem _audio = default!;

    public override void Initialize()
    {
        base.Initialize();

        SubscribeLocalEvent<ConstructionChalkMarkComponent, GetVerbsEvent<AlternativeVerb>>(OnGetMarkVerbs);
        SubscribeLocalEvent<ConstructionChalkMarkComponent, ExaminedEvent>(OnExamine);
    }

    private void OnExamine(Entity<ConstructionChalkMarkComponent> ent, ref ExaminedEvent args)
    {
        if (ent.Comp.ConstructionPrototype is not { } recipeId)
            return;

        if (!_proto.TryIndex(recipeId, out var recipe))
            return;

        if (!_proto.TryIndex(recipe.Graph, out var graph))
            return;

        var startNode = graph.Nodes[recipe.StartNode];
        var targetNode = graph.Nodes[recipe.TargetNode];
        var path = graph.Path(startNode.Name, targetNode.Name);

        if (path == null || path.Length == 0)
            return;

        var edge = startNode.GetEdge(path[0].Name);
        if (edge == null || edge.Steps.Count == 0)
            return;

        edge.Steps[0].DoExamine(args);
    }

    private void OnGetMarkVerbs(Entity<ConstructionChalkMarkComponent> ent, ref GetVerbsEvent<AlternativeVerb> args)
    {
        if (!args.CanInteract || !args.CanAccess)
            return;

        var mark = ent;
        args.Verbs.Add(new AlternativeVerb
        {
            Text = Loc.GetString("chalk-mark-erase-verb"),
            Act = () => EraseMark(mark),
        });
    }

    private void EraseMark(Entity<ConstructionChalkMarkComponent> mark)
    {
        if (_net.IsClient || Deleted(mark.Owner))
            return;

        _audio.PlayPvs(mark.Comp.EraseSound, Transform(mark.Owner).Coordinates);
        QueueDel(mark.Owner);
    }
}
