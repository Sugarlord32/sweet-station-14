// SPDX-License-Identifier: AGPL-3.0-or-later

namespace Content.Shared._Sweet.SweetStation;

/// <summary>
/// Marker component placed on Death Squad operatives.
/// When the first operative initializes in a round, station-wide containment lockdown activates.
/// </summary>
[RegisterComponent]
public sealed partial class DeathSquadOperativeComponent : Component;
