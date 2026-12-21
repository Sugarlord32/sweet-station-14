// SPDX-License-Identifier: AGPL-3.0-or-later

using Content.Shared.Damage;
using Content.Shared.Damage.Components;
using Content.Shared.Damage.Prototypes;
using Content.Shared.Damage.Systems;
using Content.Shared.DoAfter;
using Content.Shared.Eye.Blinding.Components;
using Content.Shared.Eye.Blinding.Systems;
using Content.Shared.Interaction;
using Content.Shared.Popups;
using Content.Shared.Stacks;
using Content.Shared.Tools;
using Content.Shared.Tools.Components;
using Content.Shared.Tools.Systems;
using Robust.Shared.Prototypes;
using Robust.Shared.Serialization;

namespace Content.Shared._Sweet.Silicons;

public sealed partial class IpcRepairSystem : EntitySystem
{
    [Dependency] private BlindableSystem _blindable = default!;
    [Dependency] private DamageableSystem _damageable = default!;
    [Dependency] private SharedDoAfterSystem _doAfter = default!;
    [Dependency] private SharedPopupSystem _popup = default!;
    [Dependency] private SharedStackSystem _stacks = default!;
    [Dependency] private SharedToolSystem _tool = default!;

    private static readonly ProtoId<ToolQualityPrototype> WeldingQuality = "Welding";
    private static readonly ProtoId<StackPrototype> CableLvStack = "Cable";
    private static readonly ProtoId<StackPrototype> CableMvStack = "CableMV";
    private static readonly ProtoId<StackPrototype> CableHvStack = "CableHV";
    private static readonly ProtoId<StackPrototype> GlassStack = "Glass";
    private static readonly ProtoId<StackPrototype> PlasmaStack = "Plasma";

    private static readonly ProtoId<DamageTypePrototype>[] BruteTypes = ["Blunt", "Piercing", "Slash"];
    private static readonly ProtoId<DamageTypePrototype>[] BurnTypes = ["Heat", "Shock"];
    private static readonly ProtoId<DamageTypePrototype>[] PlasmaHealTypes = ["Radiation", "Poison", "Cellular"];

    private const float WelderHealAmount = 10f;
    private const float WelderFuelCost = 0.5f;
    private const float WelderDelay = 3.0f;

    private const float CableLvHealAmount = 6f;
    private const float CableMvHealAmount = 12f;
    private const float CableHvHealAmount = 20f;
    private const float CableLvDelay = 3.0f;
    private const float CableMvDelay = 2.5f;
    private const float CableHvDelay = 2.0f;

    private const int GlassEyeHealAmount = 1;
    private const float GlassDelay = 3.0f;

    private const float PlasmaHealAmount = 10f;
    private const float PlasmaDelay = 3.0f;

    public override void Initialize()
    {
        base.Initialize();

        SubscribeLocalEvent<IpcChassisComponent, InteractUsingEvent>(OnInteractUsing);
        SubscribeLocalEvent<IpcChassisComponent, IpcRepairDoAfterEvent>(OnRepairDoAfter);
    }

    private void OnInteractUsing(Entity<IpcChassisComponent> ent, ref InteractUsingEvent args)
    {
        if (args.Handled)
            return;

        if (!TryComp<DamageableComponent>(ent.Owner, out var damageable))
            return;

        var kind = GetRepairKind(args.Used);
        if (kind == null)
            return;

        if (kind == IpcRepairKind.Welder && args.User == ent.Owner)
        {
            _popup.PopupEntity(Loc.GetString("ipc-repair-cant-self-weld"), ent.Owner, args.User);
            args.Handled = true;
            return;
        }

        if (!NeedsRepair(ent.Owner, damageable, kind.Value))
        {
            _popup.PopupEntity(Loc.GetString("ipc-repair-no-damage", ("target", ent.Owner)), ent.Owner, args.User);
            args.Handled = true;
            return;
        }

        var ev = new IpcRepairDoAfterEvent(kind.Value);

        if (kind == IpcRepairKind.Welder)
        {
            args.Handled = _tool.UseTool(
                args.Used,
                args.User,
                ent.Owner,
                WelderDelay,
                [WeldingQuality],
                ev,
                fuel: WelderFuelCost);
            return;
        }

        var delay = kind.Value switch
        {
            IpcRepairKind.CableLv => CableLvDelay,
            IpcRepairKind.CableMv => CableMvDelay,
            IpcRepairKind.CableHv => CableHvDelay,
            IpcRepairKind.Glass => GlassDelay,
            IpcRepairKind.Plasma => PlasmaDelay,
            _ => 3.0f,
        };

        var doAfterArgs = new DoAfterArgs(EntityManager, args.User, delay, ev, ent.Owner, ent.Owner, args.Used)
        {
            BreakOnMove = true,
            BreakOnDamage = true,
            NeedHand = true,
        };

        args.Handled = _doAfter.TryStartDoAfter(doAfterArgs);
    }

    private void OnRepairDoAfter(Entity<IpcChassisComponent> ent, ref IpcRepairDoAfterEvent args)
    {
        if (args.Cancelled || args.Handled || args.Used == null)
            return;

        if (!TryComp<DamageableComponent>(ent.Owner, out var damageable))
            return;

        if (!NeedsRepair(ent.Owner, damageable, args.Kind))
            return;

        if (args.Kind != IpcRepairKind.Welder && !_stacks.TryUse(args.Used.Value, 1))
            return;

        switch (args.Kind)
        {
            case IpcRepairKind.Welder:
                ApplyTypeHealing((ent.Owner, damageable), BruteTypes, WelderHealAmount, args.User);
                break;

            case IpcRepairKind.CableLv:
                ApplyTypeHealing((ent.Owner, damageable), BurnTypes, CableLvHealAmount, args.User);
                break;

            case IpcRepairKind.CableMv:
                ApplyTypeHealing((ent.Owner, damageable), BurnTypes, CableMvHealAmount, args.User);
                break;

            case IpcRepairKind.CableHv:
                ApplyTypeHealing((ent.Owner, damageable), BurnTypes, CableHvHealAmount, args.User);
                break;

            case IpcRepairKind.Glass:
                if (TryComp<BlindableComponent>(ent.Owner, out var blindable) && blindable.EyeDamage > 0)
                    _blindable.AdjustEyeDamage((ent.Owner, blindable), -GlassEyeHealAmount);
                break;

            case IpcRepairKind.Plasma:
                ApplyTypeHealing((ent.Owner, damageable), PlasmaHealTypes, PlasmaHealAmount, args.User);
                break;
        }

        var hasItemLeft = args.Kind == IpcRepairKind.Welder
            || (!Deleted(args.Used.Value) && TryComp<StackComponent>(args.Used.Value, out var stack) && stack.Count > 0);

        args.Repeat = hasItemLeft && NeedsRepair(ent.Owner, damageable, args.Kind);

        if (!args.Repeat)
        {
            _popup.PopupEntity(
                Loc.GetString("ipc-repair-complete", ("target", ent.Owner), ("tool", args.Used.Value)),
                ent.Owner,
                args.User);
        }

        args.Handled = true;
    }

    private IpcRepairKind? GetRepairKind(EntityUid used)
    {
        if (HasComp<ToolComponent>(used) && _tool.HasQuality(used, WeldingQuality))
            return IpcRepairKind.Welder;

        if (!TryComp<StackComponent>(used, out var stack))
            return null;

        var stackId = stack.StackTypeId;
        if (stackId == CableLvStack)
            return IpcRepairKind.CableLv;
        if (stackId == CableMvStack)
            return IpcRepairKind.CableMv;
        if (stackId == CableHvStack)
            return IpcRepairKind.CableHv;
        if (stackId == GlassStack)
            return IpcRepairKind.Glass;
        if (stackId == PlasmaStack)
            return IpcRepairKind.Plasma;

        return null;
    }

    private bool NeedsRepair(EntityUid target, DamageableComponent damageable, IpcRepairKind kind)
    {
        return kind switch
        {
            IpcRepairKind.Welder => HasDamageOfTypes((target, damageable), BruteTypes),
            IpcRepairKind.CableLv or IpcRepairKind.CableMv or IpcRepairKind.CableHv =>
                HasDamageOfTypes((target, damageable), BurnTypes),
            IpcRepairKind.Glass => TryComp<BlindableComponent>(target, out var blindable) && blindable.EyeDamage > 0,
            IpcRepairKind.Plasma => HasDamageOfTypes((target, damageable), PlasmaHealTypes),
            _ => false,
        };
    }

    private bool HasDamageOfTypes(Entity<DamageableComponent> ent, ProtoId<DamageTypePrototype>[] types)
    {
        var all = _damageable.GetAllDamage((ent.Owner, ent.Comp));
        foreach (var type in types)
        {
            if (all.DamageDict.TryGetValue(type, out var val) && val > 0)
                return true;
        }

        return false;
    }

    private void ApplyTypeHealing(
        Entity<DamageableComponent> ent,
        ProtoId<DamageTypePrototype>[] types,
        float budget,
        EntityUid user)
    {
        var all = _damageable.GetAllDamage((ent.Owner, ent.Comp));
        var total = 0f;
        foreach (var type in types)
        {
            if (all.DamageDict.TryGetValue(type, out var val) && val > 0)
                total += val.Float();
        }

        if (total <= 0f)
            return;

        var scale = MathF.Min(1f, budget / total);
        var healSpec = new DamageSpecifier();
        foreach (var type in types)
        {
            if (!all.DamageDict.TryGetValue(type, out var val) || val <= 0)
                continue;

            var heal = MathF.Min(val.Float(), val.Float() * scale);
            if (heal > 0f)
                healSpec.DamageDict[type] = -heal;
        }

        if (!healSpec.Empty)
            _damageable.ChangeDamage((ent.Owner, ent.Comp), healSpec, ignoreResistances: true, interruptsDoAfters: false, origin: user);
    }
}

[Serializable, NetSerializable]
public enum IpcRepairKind : byte
{
    Welder,
    CableLv,
    CableMv,
    CableHv,
    Glass,
    Plasma,
}

[Serializable, NetSerializable]
public sealed partial class IpcRepairDoAfterEvent : DoAfterEvent
{
    [DataField(required: true)]
    public IpcRepairKind Kind;

    public IpcRepairDoAfterEvent(IpcRepairKind kind)
    {
        Kind = kind;
    }

    public override DoAfterEvent Clone() => this;
}
