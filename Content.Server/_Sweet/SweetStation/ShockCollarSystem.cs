// SPDX-License-Identifier: AGPL-3.0-or-later

using Content.Server.Electrocution;
using Content.Server.Popups;
using Content.Shared.Damage.Systems;
using Content.Shared.Interaction;
using Content.Shared.Interaction.Components;
using Content.Shared.Interaction.Events;
using Content.Shared.Inventory.Events;
using Content.Shared.Popups;
using Content.Shared._Sweet.SweetStation;
using Robust.Shared.Timing;

namespace Content.Server._Sweet.SweetStation;

/// <summary>
/// Manages Tider shock collars: locking on equip, bypassing via <see cref="CollarBypassKeyComponent"/>,
/// and remote activation by the Warden via <see cref="ShockCollarRemoteComponent"/>.
/// </summary>
public sealed class ShockCollarSystem : EntitySystem
{
    [Dependency] private readonly ElectrocutionSystem _electrocution = default!;
    [Dependency] private readonly SharedStaminaSystem _stamina = default!;
    [Dependency] private readonly PopupSystem _popup = default!;
    [Dependency] private readonly IGameTiming _timing = default!;

    public override void Initialize()
    {
        base.Initialize();
        SubscribeLocalEvent<ShockCollarComponent, GotEquippedEvent>(OnCollarEquipped);
        SubscribeLocalEvent<ShockCollarComponent, InteractUsingEvent>(OnCollarInteractUsing);
        SubscribeLocalEvent<ShockCollarRemoteComponent, UseInHandEvent>(OnRemoteUseInHand);
    }

    private void OnCollarEquipped(Entity<ShockCollarComponent> ent, ref GotEquippedEvent args)
    {
        if (ent.Comp.Bypassed)
            return;

        EnsureComp<UnremoveableComponent>(ent.Owner);
    }

    private void OnCollarInteractUsing(Entity<ShockCollarComponent> ent, ref InteractUsingEvent args)
    {
        if (args.Handled || ent.Comp.Bypassed)
            return;

        if (!HasComp<CollarBypassKeyComponent>(args.Used))
            return;

        args.Handled = true;
        ent.Comp.Bypassed = true;
        RemCompDeferred<UnremoveableComponent>(ent.Owner);

        _popup.PopupEntity(Loc.GetString("shock-collar-bypassed"), ent.Owner, args.User, PopupType.Medium);
    }

    private void OnRemoteUseInHand(Entity<ShockCollarRemoteComponent> ent, ref UseInHandEvent args)
    {
        if (args.Handled)
            return;

        args.Handled = true;
        var shocked = 0;
        var query = EntityQueryEnumerator<ShockCollarComponent, TransformComponent>();
        while (query.MoveNext(out var collarUid, out var collar, out var xform))
        {
            if (collar.Bypassed)
                continue;

            var wearer = xform.ParentUid;
            if (!wearer.IsValid() || wearer == collarUid)
                continue;

            if (_timing.CurTime < collar.NextShockTime)
                continue;

            collar.NextShockTime = _timing.CurTime + collar.Cooldown;

            _electrocution.TryDoElectrocution(
                wearer,
                collarUid,
                collar.ShockDamage,
                collar.ShockDuration,
                refresh: true,
                ignoreInsulation: true);
            _stamina.TakeStaminaDamage(wearer, collar.StaminaDamage, source: collarUid);
            _popup.PopupEntity(Loc.GetString("shock-collar-triggered"), wearer, PopupType.LargeCaution);
            shocked++;
        }

        var msg = shocked > 0
            ? Loc.GetString("shock-collar-remote-sent", ("count", shocked))
            : Loc.GetString("shock-collar-remote-none");
        _popup.PopupEntity(msg, args.User, args.User, PopupType.Medium);
    }
}
