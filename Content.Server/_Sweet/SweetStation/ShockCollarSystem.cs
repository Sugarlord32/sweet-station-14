// SPDX-License-Identifier: AGPL-3.0-or-later

using Content.Server.Electrocution;
using Content.Server.Popups;
using Content.Shared.Damage.Systems;
using Content.Shared.Interaction;
using Content.Shared.Interaction.Components;
using Content.Shared.Inventory;
using Content.Shared.Inventory.Events;
using Content.Shared.Popups;
using Content.Shared._Sweet.SweetStation;
using Robust.Shared.Timing;

namespace Content.Server._Sweet.SweetStation;

/// <summary>
/// Manages Tider shock collars: locking on equip, bypassing via <see cref="CollarBypassKeyComponent"/>,
/// and targeted remote activation by the Warden via <see cref="ShockCollarRemoteComponent"/>.
/// </summary>
public sealed class ShockCollarSystem : EntitySystem
{
    [Dependency] private readonly ElectrocutionSystem _electrocution = default!;
    [Dependency] private readonly InventorySystem _inventory = default!;
    [Dependency] private readonly PopupSystem _popup = default!;
    [Dependency] private readonly SharedStaminaSystem _stamina = default!;
    [Dependency] private readonly SharedTransformSystem _xform = default!;
    [Dependency] private readonly IGameTiming _timing = default!;

    private const float MaxRemoteRange = 15f;

    public override void Initialize()
    {
        base.Initialize();
        SubscribeLocalEvent<ShockCollarComponent, GotEquippedEvent>(OnCollarEquipped);
        SubscribeLocalEvent<ShockCollarComponent, InteractUsingEvent>(OnCollarInteractUsing);
        SubscribeLocalEvent<ShockCollarRemoteComponent, AfterInteractEvent>(OnRemoteAfterInteract);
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

    private void OnRemoteAfterInteract(Entity<ShockCollarRemoteComponent> ent, ref AfterInteractEvent args)
    {
        if (args.Handled || args.Target is not { } target)
            return;

        args.Handled = true;

        if (!_xform.InRange(Transform(args.User).Coordinates, Transform(target).Coordinates, MaxRemoteRange))
        {
            _popup.PopupEntity(Loc.GetString("shock-collar-remote-out-of-range"), args.User, args.User, PopupType.Medium);
            return;
        }

        EntityUid collarUid = default;
        ShockCollarComponent? collar = null;
        var wearer = target;

        if (_inventory.TryGetSlotEntity(target, "neck", out var neckUid) &&
            TryComp<ShockCollarComponent>(neckUid, out var neckCollar))
        {
            collarUid = neckUid.Value;
            collar = neckCollar;
        }
        else if (TryComp<ShockCollarComponent>(target, out var directCollar))
        {
            collarUid = target;
            collar = directCollar;
            var parent = Transform(target).ParentUid;
            wearer = parent.IsValid() && parent != target ? parent : target;
        }

        if (collar == null || collar.Bypassed)
        {
            _popup.PopupEntity(Loc.GetString("shock-collar-remote-no-collar", ("target", target)), args.User, args.User, PopupType.Medium);
            return;
        }

        if (_timing.CurTime < collar.NextShockTime)
        {
            _popup.PopupEntity(Loc.GetString("shock-collar-remote-cooldown"), args.User, args.User, PopupType.Medium);
            return;
        }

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
        _popup.PopupEntity(Loc.GetString("shock-collar-remote-sent", ("target", wearer)), args.User, args.User, PopupType.Medium);
    }
}
