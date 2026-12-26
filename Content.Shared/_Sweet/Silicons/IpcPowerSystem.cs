// SPDX-License-Identifier: AGPL-3.0-or-later

using Content.Shared.Alert;
using Content.Shared.APC;
using Content.Shared.Cloning.Events;
using Content.Shared.Damage;
using Content.Shared.Damage.Components;
using Content.Shared.Damage.Prototypes;
using Content.Shared.Damage.Systems;
using Content.Shared.DoAfter;
using Content.Shared.Emp;
using Content.Shared.Examine;
using Content.Shared.GameTicking;
using Content.Shared.Mind;
using Content.Shared.Mind.Components;
using Content.Shared.Mobs.Systems;
using Content.Shared.Movement.Systems;
using Content.Shared.Popups;
using Content.Shared.Power.Components;
using Content.Shared.Power.EntitySystems;
using Content.Shared.Roles;
using Content.Shared.Silicons.Laws;
using Content.Shared.Standing;
using Content.Shared.Stunnable;
using Content.Shared.Verbs;
using Robust.Shared.Network;
using Robust.Shared.Prototypes;
using Robust.Shared.Serialization;
using Robust.Shared.Timing;

namespace Content.Shared._Sweet.Silicons;

public sealed partial class IpcPowerSystem : EntitySystem
{
    [Dependency] private AlertsSystem _alerts = default!;
    [Dependency] private DamageableSystem _damageable = default!;
    [Dependency] private IGameTiming _timing = default!;
    [Dependency] private INetManager _net = default!;
    [Dependency] private MobStateSystem _mobState = default!;
    [Dependency] private MovementSpeedModifierSystem _speed = default!;
    [Dependency] private SharedBatterySystem _battery = default!;
    [Dependency] private SharedDoAfterSystem _doAfter = default!;
    [Dependency] private SharedMindSystem _mind = default!;
    [Dependency] private SharedPopupSystem _popup = default!;
    [Dependency] private SharedRoleSystem _roles = default!;
    [Dependency] private SharedStunSystem _stun = default!;
    [Dependency] private StandingStateSystem _standing = default!;

    private static readonly ProtoId<AlertPrototype> BatteryAlert = "AiBattery";
    private static readonly EntProtoId MindRoleIpc = "MindRoleIPC";
    private static readonly ProtoId<DamageTypePrototype> ShockDamageType = "Shock";

    private static readonly TimeSpan DrainInterval = TimeSpan.FromSeconds(1);
    private static readonly TimeSpan WarningCooldown = TimeSpan.FromSeconds(25);

    private const float LowThreshold = 0.20f;
    private const float CriticalThreshold = 0.05f;

    private const float LowSpeedMult = 0.80f;
    private const float CriticalSpeedMult = 0.55f;
    private const float EmptySpeedMult = 0.25f;

    private const float ChargePerTick = 45f;
    private const float ChargeTickDelay = 1.0f;

    private const float EmpBatteryDrain = 250f;
    private const float EmpShockDamage = 10f;
    private static readonly TimeSpan EmpKnockdownTime = TimeSpan.FromSeconds(3);

    public override void Initialize()
    {
        base.Initialize();

        SubscribeLocalEvent<IpcChassisComponent, MapInitEvent>(OnMapInit);
        SubscribeLocalEvent<IpcChassisComponent, MindAddedMessage>(OnMindAdded);
        SubscribeLocalEvent<IpcChassisComponent, PlayerSpawnCompleteEvent>(OnPlayerSpawnComplete);
        SubscribeLocalEvent<IpcChassisComponent, ExaminedEvent>(OnExamined);
        SubscribeLocalEvent<IpcChassisComponent, StandAttemptEvent>(OnStandAttempt);
        SubscribeLocalEvent<IpcChassisComponent, RefreshMovementSpeedModifiersEvent>(OnRefreshMovementSpeed);
        SubscribeLocalEvent<IpcChassisComponent, EmpPulseEvent>(OnEmpPulse);
        SubscribeLocalEvent<IpcChassisComponent, SiliconEmaggedEvent>(OnSiliconEmagged);
        SubscribeLocalEvent<IpcChassisComponent, CloningAttemptEvent>(OnCloningAttempt);
        SubscribeLocalEvent<IpcChassisComponent, IpcChargeDoAfterEvent>(OnChargeDoAfter);

        SubscribeLocalEvent<ApcComponent, GetVerbsEvent<AlternativeVerb>>(OnApcGetAltVerbs);
    }

    public override void Update(float frameTime)
    {
        base.Update(frameTime);

        if (_net.IsClient)
            return;

        var now = _timing.CurTime;
        var query = EntityQueryEnumerator<IpcChassisComponent, BatteryComponent>();
        while (query.MoveNext(out var uid, out var ipc, out var battery))
        {
            if (now < ipc.NextDrainTime)
                continue;

            ipc.NextDrainTime = now + DrainInterval;

            if (!_mobState.IsAlive(uid))
                continue;

            if (ipc.PassiveDrainPerSecond > 0f)
                _battery.UseCharge((uid, battery), ipc.PassiveDrainPerSecond * (float)DrainInterval.TotalSeconds);

            UpdateBatteryState((uid, ipc), now);
        }
    }

    private void OnMapInit(Entity<IpcChassisComponent> ent, ref MapInitEvent args)
    {
        if (_net.IsClient)
            return;

        UpdateBatteryState(ent, _timing.CurTime);
    }

    private void OnMindAdded(Entity<IpcChassisComponent> ent, ref MindAddedMessage args)
    {
        EnsureIpcMindRole(args.Mind.Owner, args.Mind.Comp);
    }

    private void OnPlayerSpawnComplete(Entity<IpcChassisComponent> ent, ref PlayerSpawnCompleteEvent args)
    {
        if (!_mind.TryGetMind(ent.Owner, out var mindId, out var mind))
            return;

        EnsureIpcMindRole(mindId, mind);
    }

    private void EnsureIpcMindRole(EntityUid mindId, MindComponent mind)
    {
        if (_net.IsClient)
            return;

        // SWEET: SharedRoleSystem picks the last-added MindRole for U menu RoleType (ignores sortWeight).
        // Ensure MindRoleIPC exists on spawn AND on mind transfer / sandbox possess.
        foreach (var role in mind.MindRoleContainer.ContainedEntities)
        {
            if (MetaData(role).EntityPrototype?.ID == MindRoleIpc.Id)
                return;
        }

        _roles.MindAddRole(mindId, MindRoleIpc, mind: mind, silent: true);
    }

    private void OnExamined(Entity<IpcChassisComponent> ent, ref ExaminedEvent args)
    {
        if (!TryComp<BatteryComponent>(ent.Owner, out _))
            return;

        var (charge, maxCharge) = _battery.GetCharge(ent.Owner);
        var ratio = maxCharge > 0f ? Math.Clamp(charge / maxCharge, 0f, 1f) : 0f;
        var percent = (int)MathF.Round(ratio * 100f);
        var color = ratio <= CriticalThreshold
            ? "red"
            : ratio <= LowThreshold
                ? "yellow"
                : "green";

        args.PushMarkup(Loc.GetString("ipc-examine-charge", ("percent", percent), ("color", color)));
    }

    private void UpdateBatteryState(Entity<IpcChassisComponent> ent, TimeSpan now)
    {
        var (charge, maxCharge) = _battery.GetCharge(ent.Owner);
        var ratio = maxCharge > 0f ? Math.Clamp(charge / maxCharge, 0f, 1f) : 0f;
        var severity = (short)Math.Clamp((int)MathF.Round(ratio * 10f), 0, 10);
        if (charge > 0f && severity == 0)
            severity = 1;

        // SWEET: Reuse vanilla server-sent AiBattery alert (battery0-battery10) so IPCs can see charge state.
        _alerts.ShowAlert(ent.Owner, BatteryAlert, severity);

        var newState = ratio <= 0f
            ? IpcBatteryState.Empty
            : ratio <= CriticalThreshold
                ? IpcBatteryState.Critical
                : ratio <= LowThreshold
                    ? IpcBatteryState.Low
                    : IpcBatteryState.Normal;

        var stateChanged = newState != ent.Comp.BatteryState;
        if (stateChanged)
        {
            ent.Comp.BatteryState = newState;
            Dirty(ent);
            _speed.RefreshMovementSpeedModifiers(ent.Owner);
        }

        // SWEET: Force empty IPCs down and keep them down until they recharge above 0%.
        if (newState == IpcBatteryState.Empty)
            _standing.Down(ent.Owner, dropHeldItems: false, force: true);

        if (newState != IpcBatteryState.Normal && (stateChanged || now >= ent.Comp.NextWarningTime))
        {
            ent.Comp.NextWarningTime = now + WarningCooldown;

            var msgKey = newState switch
            {
                IpcBatteryState.Empty => "ipc-battery-empty",
                IpcBatteryState.Critical => "ipc-battery-critical",
                _ => "ipc-battery-low",
            };

            _popup.PopupEntity(Loc.GetString(msgKey), ent.Owner, ent.Owner, PopupType.MediumCaution);
        }
    }

    private void OnStandAttempt(Entity<IpcChassisComponent> ent, ref StandAttemptEvent args)
    {
        if (ent.Comp.BatteryState != IpcBatteryState.Empty)
            return;

        args.Cancel();
        if (_net.IsServer)
            _popup.PopupEntity(Loc.GetString("ipc-battery-empty"), ent.Owner, ent.Owner, PopupType.MediumCaution);
    }

    private void OnRefreshMovementSpeed(Entity<IpcChassisComponent> ent, ref RefreshMovementSpeedModifiersEvent args)
    {
        var mult = ent.Comp.BatteryState switch
        {
            IpcBatteryState.Low => LowSpeedMult,
            IpcBatteryState.Critical => CriticalSpeedMult,
            IpcBatteryState.Empty => EmptySpeedMult,
            _ => 1f,
        };

        if (mult < 1f)
            args.ModifySpeed(mult, mult);
    }

    private void OnEmpPulse(Entity<IpcChassisComponent> ent, ref EmpPulseEvent args)
    {
        if (TryComp<BatteryComponent>(ent.Owner, out var battery))
            _battery.UseCharge((ent.Owner, battery), EmpBatteryDrain);

        if (TryComp<DamageableComponent>(ent.Owner, out _))
        {
            var shock = new DamageSpecifier();
            shock.DamageDict[ShockDamageType] = EmpShockDamage;
            _damageable.ChangeDamage(ent.Owner, shock, ignoreResistances: false, interruptsDoAfters: true, origin: args.User);
        }

        _stun.TryKnockdown(ent.Owner, EmpKnockdownTime);

        if (_net.IsServer)
        {
            UpdateBatteryState(ent, _timing.CurTime);
            _popup.PopupEntity(Loc.GetString("ipc-emp-hit"), ent.Owner, ent.Owner, PopupType.LargeCaution);
        }

        args.Affected = true;
        args.Disabled = true;
    }

    private void OnSiliconEmagged(Entity<IpcChassisComponent> ent, ref SiliconEmaggedEvent args)
    {
        // SWEET: Subscribe to SiliconEmaggedEvent instead of raw GotEmaggedEvent so self-emag
        // and invalid emag types rejected by SharedSiliconLawSystem cannot flip FirmwareCompromised.
        if (!ent.Comp.FirmwareCompromised)
        {
            ent.Comp.FirmwareCompromised = true;
            Dirty(ent);
            _popup.PopupEntity(Loc.GetString("ipc-emag-compromised"), ent.Owner, args.user, PopupType.MediumCaution);
        }
    }

    private void OnCloningAttempt(Entity<IpcChassisComponent> ent, ref CloningAttemptEvent args)
    {
        // SWEET: IPCs are synthetic frames and cannot be cloned from biological biomass.
        args.Cancelled = true;
    }

    private void OnApcGetAltVerbs(Entity<ApcComponent> ent, ref GetVerbsEvent<AlternativeVerb> args)
    {
        if (!args.CanAccess || !args.CanInteract)
            return;

        if (!HasComp<IpcChassisComponent>(args.User))
            return;

        var (charge, maxCharge) = _battery.GetCharge(args.User);
        if (maxCharge <= 0f || charge >= maxCharge)
            return;

        var user = args.User;
        var apc = ent.Owner;
        var verb = new AlternativeVerb
        {
            Text = Loc.GetString("ipc-charge-verb"),
            Priority = 10,
            Act = () => TryStartCharging(user, apc, ent.Comp),
        };

        args.Verbs.Add(verb);
    }

    private void TryStartCharging(EntityUid ipc, EntityUid apc, ApcComponent apcComp)
    {
        // SWEET: BaseAPC uses netsync: false on its Battery, so the client always reads 0 charge.
        // Validate and start charging server-side only so the DoAfter syncs cleanly.
        if (_net.IsClient)
            return;

        if (!apcComp.MainBreakerEnabled)
        {
            _popup.PopupEntity(Loc.GetString("ipc-charge-apc-off"), apc, ipc);
            return;
        }

        var (apcCharge, _) = _battery.GetCharge(apc);
        if (apcCharge <= 0f)
        {
            _popup.PopupEntity(Loc.GetString("ipc-charge-apc-empty"), apc, ipc);
            return;
        }

        var doAfterArgs = new DoAfterArgs(
            EntityManager,
            ipc,
            ChargeTickDelay,
            new IpcChargeDoAfterEvent(),
            eventTarget: ipc,
            target: apc)
        {
            BreakOnMove = true,
            BreakOnDamage = true,
            NeedHand = false,
            DuplicateCondition = DuplicateConditions.SameTarget,
        };

        if (_doAfter.TryStartDoAfter(doAfterArgs))
        {
            var (ipcCharge, ipcMax) = _battery.GetCharge(ipc);
            var ratio = ipcMax > 0f ? Math.Clamp(ipcCharge / ipcMax, 0f, 1f) : 0f;
            var percent = (int)MathF.Round(ratio * 100f);
            _popup.PopupEntity(Loc.GetString("ipc-charge-started", ("percent", percent)), apc, ipc);
        }
    }

    private void OnChargeDoAfter(Entity<IpcChassisComponent> ent, ref IpcChargeDoAfterEvent args)
    {
        if (args.Cancelled || args.Handled || args.Target == null)
            return;

        if (_net.IsClient)
            return;

        var apc = args.Target.Value;
        if (!TryComp<ApcComponent>(apc, out var apcComp) || !TryComp<BatteryComponent>(apc, out var apcBattery))
            return;

        if (!TryComp<BatteryComponent>(ent.Owner, out var ipcBattery))
            return;

        if (!apcComp.MainBreakerEnabled)
        {
            _popup.PopupEntity(Loc.GetString("ipc-charge-apc-off"), apc, ent.Owner);
            args.Handled = true;
            return;
        }

        var (charge, maxCharge) = _battery.GetCharge(ent.Owner);
        var needed = maxCharge - charge;
        if (needed <= 0f)
        {
            _popup.PopupEntity(Loc.GetString("ipc-charge-full"), ent.Owner, ent.Owner);
            args.Handled = true;
            return;
        }

        // SWEET: SharedBatterySystem.UseCharge returns a negative delta (amount removed), so negate it.
        var drawn = -_battery.UseCharge((apc, apcBattery), MathF.Min(ChargePerTick, needed));
        if (drawn <= 0f)
        {
            _popup.PopupEntity(Loc.GetString("ipc-charge-apc-empty"), apc, ent.Owner);
            args.Handled = true;
            return;
        }

        _battery.ChangeCharge((ent.Owner, ipcBattery), drawn);
        UpdateBatteryState(ent, _timing.CurTime);

        var (newCharge, newMax) = _battery.GetCharge(ent.Owner);
        if (newCharge >= newMax)
        {
            _popup.PopupEntity(Loc.GetString("ipc-charge-full"), ent.Owner, ent.Owner);
            args.Repeat = false;
        }
        else
        {
            args.Repeat = true;
        }

        args.Handled = true;
    }
}

[Serializable, NetSerializable]
public sealed partial class IpcChargeDoAfterEvent : DoAfterEvent
{
    public override DoAfterEvent Clone() => this;
}
