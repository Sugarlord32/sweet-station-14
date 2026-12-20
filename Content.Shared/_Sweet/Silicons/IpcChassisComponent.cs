// SPDX-License-Identifier: AGPL-3.0-or-later

namespace Content.Shared._Sweet.Silicons;

/// <summary>
/// Marker and tuning component for Sweet Station 14 IPCs ("Autonomous Leased Assets"):
/// budget desktop-grade positronics with poor microreactor efficiency, cheap pressure seals,
/// and software EULA firmware (emag-able / Malf-controllable).
/// </summary>
[RegisterComponent]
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
    [DataField]
    public bool FirmwareCompromised;
}
