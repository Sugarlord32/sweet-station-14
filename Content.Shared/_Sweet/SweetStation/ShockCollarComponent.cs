// SPDX-License-Identifier: AGPL-3.0-or-later

namespace Content.Shared._Sweet.SweetStation;

/// <summary>
/// Marks a neck item as a Tider shock collar. Locks on equip until bypassed with a <see cref="CollarBypassKeyComponent"/>.
/// </summary>
[RegisterComponent]
public sealed partial class ShockCollarComponent : Component
{
    /// <summary>
    /// Whether the collar has been bypassed and unlocked.
    /// </summary>
    [DataField]
    public bool Bypassed;

    /// <summary>
    /// Direct electrocution damage dealt on trigger.
    /// </summary>
    [DataField]
    public int ShockDamage = 8;

    /// <summary>
    /// Stamina damage dealt on trigger.
    /// </summary>
    [DataField]
    public float StaminaDamage = 55f;

    /// <summary>
    /// Electrocution stun/jitter duration.
    /// </summary>
    [DataField]
    public TimeSpan ShockDuration = TimeSpan.FromSeconds(2);

    /// <summary>
    /// Minimum time between shocks on the same collar.
    /// </summary>
    [DataField]
    public TimeSpan Cooldown = TimeSpan.FromSeconds(5);

    /// <summary>
    /// Earliest simulation time when this collar may shock again.
    /// </summary>
    [DataField]
    public TimeSpan NextShockTime;
}
