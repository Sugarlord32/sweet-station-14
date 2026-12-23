# AGENTS.md — Sweet Station 14 Quickstart & Map

Compact orientation file so agents don't burn tokens rediscovering the repo.
Read this first, then only open the specific files you need.

- **Design & lore source of truth:** `DESIGN.md`
- **Milestone checklist:** `ROADMAP.md`
- **Solution:** `SpaceStation14.slnx` (.NET SDK `10.0.100`, `rollForward: latestFeature` in `global.json`)
- **Note:** `.noai` is an empty file inherited from upstream WizDen (their PR policy). This repo is a downstream fork.

---

## 1. Repo & Git State

- `origin`: `https://github.com/Sugarlord32/sweet-station-14.git` (standalone repo, **not** a GitHub-button fork of WizDen)
- `upstream`: `https://github.com/space-wizards/space-station-14.git`
- Submodule: `RobustToolbox/` (`https://github.com/space-wizards/RobustToolbox.git`) — **avoid modifying**
- Active branch: `master` @ `e7314053` (side branch: `sam-branch` @ `6b9a8f9a` — `get sammed`)
- Recent `master` commits (from reflog, newest first):
  - `e7314053` — `Ipd heal nerf and no changeling eating ipcs`
  - `812348c7` — `Ipc antennae and healing`
  - `3d2f8df8` — `Ipcs don't crash anymore`
  - `71b32c4f` — `fixed ipc crash hopefully`
  - `b4961831` — `I FORGOT TO COMMIT`
  - `5dbc4012` — initial clone commit

### Upstream Sync Workflow
1. Create a branch off latest `master`.
2. `git fetch upstream stable` (SS14 fork best practice; WizDen recommends basing on `stable`).
3. Merge/pull and resolve conflicts **manually** — conflicts usually flag real semantic changes.
4. `git revert` unwanted upstream features on the merge branch, then PR.

---

## 2. SS14 Architecture & Organization Rules

- **Core assemblies:**
  - `Content.Shared` — predicted gameplay, components, network messages, shared data. **Cannot** reference `Content.Client` or `Content.Server`.
  - `Content.Server` — server-only logic (atmos, round-end, DB, lockdowns). May reference `Content.Shared`.
  - `Content.Client` — client-only UI, visualizers, overlays. May reference `Content.Shared`.
- **Supporting projects:** `Content.YAMLLinter`, `Content.Tests`, `Content.IntegrationTests`, `Content.Server.Database`, `Content.Shared.Database`, `Content.Packaging`, `Content.MapRenderer`, `Content.Replay`, `Content.Tools`, `Content.Benchmarks`, `Pow3r`, `BuildChecker`.
- **Folder rules:**
  - Group by **game system** first, then `Components/`, `EntitySystems/`, `UI/`, `Visualizers/`, `Prototypes/`, etc.
  - Skip subfolders that would only contain 1 file. **Never create `misc/` folders.**
  - Entity prototypes: new folder per new parent type; base parent prototype in `base.yml` where following the `Structures/` convention.
- **Token-saving rule:** Never recursively list or glob all of `Content.*` or `Resources/` — they contain hundreds of directories. Jump straight to the system folder.

---

## 3. Forking Conventions & Licensing

- **Dedicated fork folders (keep new code/assets out of upstream folders):**
  - `Content.Shared/_Sweet/` (exists)
  - `Content.Server/_Sweet/` (exists)
  - `Content.Client/_Sweet/` (not created yet — create when adding client UI/visualizers)
  - `Resources/Prototypes/_Sweet/`
  - `Resources/Locale/en-US/_Sweet/`
  - `Resources/Textures/_Sweet/`
  - `Resources/Audio/_Sweet/`
- **Licensing:**
  - Root `LICENSE.TXT` is WizDen's MIT license — keep it intact.
  - Fork license decision (`ROADMAP.md`): **AGPL-3.0-or-later** (code) / **CC-BY-SA 3.0** (assets) for Goob/Trauma/Funky compatibility. Header new `_Sweet/` files with `SPDX-License-Identifier: AGPL-3.0-or-later`.
  - Always check per-asset `meta.json` / `attributions.yml` when cherry-picking; watch for **`CC-BY-NC-SA 3.0`**.
- **Namespacing & conflict hygiene:**
  - Put new C# types in `Content.Shared._Sweet.*`, `Content.Server._Sweet.*`, `Content.Client._Sweet.*`.
  - Prefix new serializable types, prototype IDs, and DB migrations where practical to avoid global collisions.
  - When editing upstream code/YAML, leave a short `// SWEET: ...` or `# SWEET: ...` comment explaining *why*. Separate added list entries with whitespace.
  - **CVars:** Don't pile fork CVars into `CCVars`. Create dedicated `[CVarDefs]` classes using `sweet.<subsystem>.<key>`. Change defaults in code (not config presets); keep server-specific settings in `server_config.toml`.
  - **Shared enums:** Pick a recognizable numeric offset/prefix so cherry-picks don't collide.
  - **Database (EFCore):** Don't alter upstream tables; add 1:1 fork tables, namespace migrations, and test on both Postgres and SQLite.

---

## 4. Map of Existing `_Sweet/` Code & Assets

### Code
- `Content.Shared/_Sweet/Silicons/`
  - `IpcChassisComponent.cs` — `PassiveDrainPerSecond` (`1.5f`), `FirmwareCompromised`, `BatteryState` (`Normal`/`Low`/`Critical`/`Empty`)
  - `IpcPowerSystem.cs` — server-ticked battery drain, vanilla `AiBattery` HUD alert (`battery0`–`battery10`), examine charge readout, low/crit/empty speed mults (`0.80`/`0.55`/`0.25`) + popups, forced crawl on `Empty` (`StandAttemptEvent` cancelled), EMP drain/shock/knockdown (`250`/`10`/`3s`), emag (`GotEmaggedEvent`) firmware compromise, server-only APC alt-verb charging do-after (`45f`/tick, `1.0s`; avoids `netsync: false` client 0-charge bug)
  - `IpcRepairSystem.cs` — `InteractUsingEvent` repairs: Welder (brute `10`, no self-weld), Cable LV/MV/HV (burn `6`/`12`/`20`), Glass (eye dmg `1`), Plasma (rad/poison/cellular `10`)
- `Content.Shared/_Sweet/SweetStation/`
  - `CollarBypassKeyComponent.cs`, `ShockCollarComponent.cs`, `ShockCollarRemoteComponent.cs`, `DeathSquadOperativeComponent.cs`
- `Content.Server/_Sweet/SweetStation/`
  - `DeathSquadLockdownSystem.cs` — activates once on `DeathSquadOperativeComponent` `MapInitEvent`; global dark-red announcement, sets `_roundEnd.RoundEndLocked = true`, cancels/recalls evac; resets on `RoundRestartCleanupEvent`
  - `ShockCollarSystem.cs` — locks collar (`UnremoveableComponent`) on equip, unlocks with `CollarBypassKeyComponent`, targeted `AfterInteractEvent` remote shocks the clicked Tider's neck collar (15m range, cooldown)

### Prototypes, Locale & Assets (`Resources/*/_Sweet/`)
- `Prototypes/_Sweet/Species/ipc.yml` — `species: IPC`, `prototype: MobIPC`, `dollPrototype: AppearanceIPC`, `Unsexed`
- `Prototypes/_Sweet/Body/Species/ipc.yml` — `markingsGroup: IPC`, `AppearanceIPC`, `MobIPC` (`IpcChassis`, `Battery` `1080`, `Damageable`/`Injurable` container `IPC`, `SiliconLawBound` `Crewsimov`, `EmagSiliconLaw`, `Barotrauma` `Blunt: 0.45`), `OrganIPC*` (incl. `OrganIPCMicrocell`)
- `Prototypes/_Sweet/Damage/containers.yml` — `damageContainer: IPC` (`Brute`, `Heat`, `Shock`, `Radiation`)
- `Prototypes/_Sweet/Datasets/ipc_names.yml` — `IpcFirst` (100), `IpcLast` (1000)
- `Prototypes/_Sweet/Voice/ipc.yml` — `IpcWhirr`, speechSounds `IPC`, emoteSounds `UnisexIPC`
- `Prototypes/_Sweet/Entities/Mobs/Customization/Markings/ipc_antennas.yml` — 10 `IpcAntenna*` (`HeadTop`) markings
- `Prototypes/_Sweet/Entities/Objects/Misc/sweet_rev_items.yml` — `RevolutionaryManifesto`, `LeakedCorporateDossier` (`BoxFolderRedEmpty` filled with 4 lore papers: `LeakedDossier{Audit,Hull,Ipc,S13}`), `CollarBypassKey`
- `Prototypes/_Sweet/Entities/Objects/Misc/sweet_collar_items.yml` — `TiderShockCollar` (`parent: Clothing`, non-cloth), `ShockCollarRemote` (`parent: BaseItem`, no `RemoteSignaller`)
- `Prototypes/_Sweet/Roles/MindRoles/ipc.yml` — `MindRoleIPC` (`roleType: Silicon`, `sortWeight: 10`, attached via `StartingMindRole` on `MobIPC`)
- `Prototypes/_Sweet/Entities/Structures/Storage/Crates/false_bottom_crate.yml` — `CrateFalseBottom` (`4×3` grid)
- `Prototypes/_Sweet/Recipes/Crafting/{crates.yml, Graphs/storage/cratefalsebottom.yml}`
- `Prototypes/_Sweet/Guidebook/sweet.yml` — `SweetStation` (priority 15), `IPC`, `TidersAndSecurity`
- `ServerInfo/Guidebook/_Sweet/` — `SweetStation.xml`, `IPC.xml`, `TidersAndSecurity.xml`
- `Locale/en-US/_Sweet/` — `deathsquad.ftl`, `guidebook.ftl`, `rev-dossier.ftl`, `shock-collar.ftl`, `species/ipc.ftl`, `markings/ipc.ftl`, `datasets/names/ipc_{first,last}.ftl`, `structures/false-bottom-crate.ftl`
- `Textures/_Sweet/Mobs/Species/IPC/{parts.rsi, organs.rsi}`
- `Textures/_Sweet/Mobs/Customization/{ipc_antenna.rsi, ipc_screens.rsi}` (39 screen states staged)
- `Audio/_Sweet/Voice/IPC/` — 10 `.ogg` files + `attributions.yml`

---

## 5. Known Touched Upstream Areas

- `Resources/Prototypes/Roles/Jobs/departments.yml` — `Botanist` in `Cargo`; `Tider` in `Civilian`; `Dispatcher` in `Security`; `DeathSquad` in `TaskForce`; `Silicon` has `Borg`, `StationAi`
- `Resources/Prototypes/Roles/Jobs/Civilian/tider.yml` — `Tider` (`TiderShockCollar`, `PrisonerPDA`, `JobIconPrisoner`)
- `Resources/Prototypes/Roles/Jobs/Security/dispatcher.yml` — `Dispatcher` (`JobIconWarden` placeholder, `2h` SO req, `MindShieldImplant`)
- `Resources/Prototypes/Roles/Jobs/Service/botanist.yml` — `supervisors: job-supervisors-qm`, `Maintenance`/`Hydroponics` access (stripped `Service`), `ClothingHeadsetCargo` (`extendedAccess: [Kitchen, Bar]` left for review)
- `Resources/Prototypes/silicon-laws.yml` (+ `Resources/Locale/en-US/station-laws/laws.ftl`) — `Crewsimov`
- `Resources/Prototypes/Maps/` — `box.yml`, `bagel.yml`, `saltern.yml` exist (`eden.yml` does not)
- `Resources/ConfigPresets/server_config.toml` (+ `Build/`, `WizardsDen/`)

---

## 6. Current Notes & Next Silicon Steps

- **In git history (`e7314053`):** `Ipd heal nerf and no changeling eating ipcs` — inspect `Content.Shared/Changeling` / `Content.Server/Changeling` before modifying Changeling↔IPC logic.
- **CRT face screens:** Scrapped/deferred for now (`ipc_screens.rsi` remains unused).
- **Pending for IPCs (WizDen Silicon alignment):** exclusive `Binary` radio channel (`IntrinsicRadio*`/`ActiveRadio`), law update/sync & Malf AI control, and `Silicon` department restrictions (ban Command/Sec, Assistant IPC fallback).
- **Death Squad lockdown note:** `DeathSquadLockdownSystem.cs` handles announcement, `RoundEndLocked`, and evac recall. Verify fax/prayer blocking outside `_Sweet/` if touching those systems.

---

## 7. Build, Run & Validate Commands

```bash
python RUN_THIS.py                         # Init submodules & engine
dotnet build SpaceStation14.slnx           # Build solution (or pass a single .csproj)
./runserver.sh                             # dotnet run --project Content.Server
./runclient.sh                             # dotnet run --project Content.Client
dotnet run --project Content.YAMLLinter    # Validate YAML prototypes
dotnet test Content.Tests                  # Unit tests
dotnet test Content.IntegrationTests       # Integration tests
```

---

## 8. Design Guardrails (TL;DR from `DESIGN.md`)

- **Tone & RP:** Action-MRP, 2+ hr shifts, Escalation Rules (not "no self-antag"), Meta Shield, admemes encouraged.
- **Assets:** No new custom sprites for Phase 1–2 unless cherry-picked from Goob/Trauma/Funky (`CC-BY-SA 3.0`; verify no `NC`).
- **Silicons:** Crewsimov updates; Borgs round-start only & cargo-expensive; IPCs are Silicon-sided (battery/pressure/EMP/emag nerfs, zero pay, banned from Command & Sec).
- **Interspecies flavor:** Keep friction ergonomic/logistical, never heavy bigotry RP.
