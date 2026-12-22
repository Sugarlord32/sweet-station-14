// SPDX-License-Identifier: AGPL-3.0-or-later

using Content.Server.Chat.Systems;
using Content.Server.RoundEnd;
using Content.Shared.GameTicking;
using Content.Shared._Sweet.SweetStation;

namespace Content.Server._Sweet.SweetStation;

/// <summary>
/// Handles the Sweet Station 14 Death Squad containment failure lockdown:
/// announces liquidation protocol once, cancels the emergency shuttle, and blocks faxes, prayers, and evac calls.
/// </summary>
public sealed class DeathSquadLockdownSystem : EntitySystem
{
    [Dependency] private readonly ChatSystem _chat = default!;
    [Dependency] private readonly RoundEndSystem _roundEnd = default!;

    /// <summary>
    /// True once a Death Squad has entered the station this round.
    /// </summary>
    public bool IsLockedDown { get; private set; }

    public override void Initialize()
    {
        base.Initialize();
        SubscribeLocalEvent<DeathSquadOperativeComponent, MapInitEvent>(OnOperativeInit);
        SubscribeLocalEvent<RoundRestartCleanupEvent>(OnRoundRestart);
    }

    private void OnOperativeInit(Entity<DeathSquadOperativeComponent> ent, ref MapInitEvent args)
    {
        ActivateLockdown();
    }

    private void OnRoundRestart(RoundRestartCleanupEvent ev)
    {
        IsLockedDown = false;
        _roundEnd.RoundEndLocked = false;
    }

    /// <summary>
    /// Triggers the station-wide containment lockdown if it is not already active.
    /// </summary>
    public void ActivateLockdown()
    {
        if (IsLockedDown)
            return;

        IsLockedDown = true;

        _chat.DispatchGlobalAnnouncement(
            Loc.GetString("deathsquad-announcement-body"),
            Loc.GetString("deathsquad-announcement-sender"),
            playSound: true,
            colorOverride: Color.DarkRed);

        _roundEnd.RoundEndLocked = true;
        _roundEnd.CancelRoundEndCountdown(forceRecall: true);
    }
}
