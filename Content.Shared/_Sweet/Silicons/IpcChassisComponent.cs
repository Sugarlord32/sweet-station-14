// SPDX-License-Identifier: AGPL-3.0-or-later

using Robust.Shared.GameStates;

namespace Content.Shared._Sweet.Silicons;

/// <summary>
/// Marker and tuning component for Sweet Station 14 IPCs ("Autonomous Leased Assets"):
/// budget desktop-grade positronics with poor microreactor efficiency, cheap pressure seals,
/// and software EULA firmware (emag-able / Malf-controllable).
/// </summary>
[RegisterComponent, NetworkedComponent, AutoGenerateComponentState]
public sealed partial class IpcChassisComponent : Component
{
    /// <summary>
    /// Passive battery drain per second (higher = more charging anxiety).
    /// </summary>
    [DataField]
    public float PassiveDrainPerSecond = 1.5f;

    /// <summary>
    /// Whether this IPC's firmware has been emagged or overridden.
    /// </summary>
    [DataField, AutoNetworkedField]
    public bool FirmwareCompromised;

    /// <summary>
    /// Cached battery tier so movement speed and warnings only update on transitions.
    /// </summary>
    [DataField, AutoNetworkedField]
    public IpcBatteryState BatteryState = IpcBatteryState.Normal;

    /// <summary>
    /// Next time passive battery drain will tick on the server.
    /// </summary>
    public TimeSpan NextDrainTime;

    /// <summary>
    /// Next time a low-battery warning popup can be shown to the IPC.
    /// </summary>
    public TimeSpan NextWarningTime;
}

public enum IpcBatteryState : byte
{
    Normal,
    Low,
    Critical,
    Empty,
}
