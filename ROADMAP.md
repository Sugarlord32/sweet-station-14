# Sweet Station 14 — Development Roadmap

> Grounded in [DESIGN.md](DESIGN.md). Rule of thumb for now: **no new sprites required unless cherry-picked from another fork.**

## What Vanilla WizDen Already Has
* `Silicon` department, `StationAi` & `Borg` jobs (`Resources/Prototypes/Roles/Jobs/Science/borg.yml`), and `Crewsimov` / `NTDefault` / `Corporate` (`Resources/Prototypes/silicon-laws.yml`).
* Per-department Cargo accounts (`Resources/Prototypes/Catalog/cargo_accounts.yml`) — base for Treasury & budget splits.
* Maps: `Box`, `Bagel`, `Saltern` already in `Resources/Prototypes/Maps/`.
* Species & Antags: `Vox`, `SlimePerson`, `Revolutionary`, `NukeOps`, `Zombie`, `Changeling`, `Xenoborgs`, `Silicon` antags already exist (`IPC` does not).

---

## Phase 0 — Decisions & Base Config
- [x] Lock Round Reset / Continuity: **Option B (CC Cleanup)**, kept subtle / left to interpretation.
- [x] Keep **Head of Personnel (HoP)** title while making Service leadership clearer.
- [x] Keep **Tider** as the official name for the opt-in antag role.
- [x] Defer **Vox Hard Mode** (not doing it for now).
- [ ] Set fork branding, server rules/docs (Escalation Rules + Meta Shield), map rotation (`Box`, `Bagel`, `Saltern`), and playtime requirements.

## Phase 1 — Zero-Sprite YAML & Locale Overhauls (Quick Wins)
- [x] Update **Crewsimov** lawset wording (`Resources/Locale/en-US/station-laws/laws.ftl`).
- [x] Clarify **HoP** description as head of Service (`Resources/Locale/en-US/job/job-description.ftl`).
- [x] Move **Botanist** from `Service` to `Cargo` (`Resources/Prototypes/Roles/Jobs/departments.yml`) and update `supervisors` to QM (`Resources/Prototypes/Roles/Jobs/Service/botanist.yml`).
- [ ] Review **Botanist** access/radio/PDA (`Cargo` vs `Hydroponics` / `Service`) so Supply/Cargo integration works cleanly on all maps.
- [ ] Add **Medical Roboticist** job under `Medical`, remove on-station borg construction recipes, and tighten round-start `Borg` slots.
- [x] Split `Assistant` (Intern) vs **Tider** (opt-in role with locking `TiderShockCollar`, bypassable via `CollarBypassKey`, remote-triggered by Warden's `ShockCollarRemote` — all reusing vanilla sprites).
- [x] Split **Dispatcher** out from `Warden` (role, tracker, locale, `departments.yml`; uses placeholder `JobIconWarden` until custom icon).
- [x] Remove magic flashes from **Revolutionaries** (`EnableFlashConversion = false` toggle, larger round-start cell `2–5` / ratio `10`, plus `RevolutionaryManifesto`, `LeakedCorporateDossier`, and `CollarBypassKey` reusing existing sprites).
- [x] **Death Squad** overhaul: tuned `ClothingOuterHardsuitDeathsquad` armor/stamina/explosion resistance so they're beatable, fixed `job=description-deathsquad` typo, added SCP-5000 style broadcast locale (`deathsquad.ftl`), and wired `DeathSquadLockdownSystem` to announce once, cancel evac countdown, and block faxes, prayers, and evac calls.

## Phase 2 — Code-Only / Existing-Asset Systems (No New Sprites)
- [ ] **Food & Hydration Impact:** Wire nutrition/hydration into stamina, aim steadiness, stun recovery, passive healing, and bleedout; add expensive buff-less Nutrient Paste to existing vending machines.
- [ ] **Economy & Master Treasury:** Per-player Spesos + periodic payroll, finite CentCom-capped Master Treasury (extending `cargo_accounts.yml`), digital vs. physical cash ATM audit logs, and active character-creation Insurance tab.
- [ ] **Command UI Tools:**
  - [ ] Captain treasury sliders, CentCom KPI/quota board, and Executive Decrees.
  - [ ] CMO triage tablet/HUD (priority tags, Silicon & insurance indicators).
  - [ ] HoS squad tablet + remote lethal holster unlocks.
  - [ ] CE holo-chalk/blueprint projector (translucent existing-entity ghosts).
- [ ] **Silicon & AI Mechanics (Pre-Macro-Map):**
  - [ ] Silent law console uploads when emagged.
  - [ ] Dynamic comms console linking to Station AI.
  - [ ] AI waypoint pings, APC charging leverage, and opt-in IPC optical feed requests.
  - [ ] Camera loopers (existing device sprite as placeholder).
- [ ] **Engineering & Atmos Foundations:**
  - [ ] New gases (`SF₆`, `Freon`, `Sulfur`) — definitions/overlays only.
  - [ ] Voltage/amperage/frequency grid simulation, cable overheat/melting, and component wear (existing sparks/smoke/sounds).

## Phase 3 — Selective Cherry-Picks (Bring Their Own Sprites)
> **License Decision:** Relicensing Sweet Station 14 to **AGPL-3.0-or-later** (code) / **CC-BY-SA 3.0** (assets) to stay compatible with Goob / Trauma / Forky cherry-picks (while preserving WizDen MIT notices and checking per-file metadata for any CC-BY-NC-SA 3.0 exceptions).
> * **Goob Station** (`Goob-Station/Goob-Station`): IPCs (`AGPL-3.0-or-later` / `CC-BY-SA 3.0`).
> * **Trauma Station** (`Trauma-Station/Trauma-Station`): Insurgents reference (`AGPL-3.0-or-later` / `CC-BY-SA 3.0`, some `CC-BY-NC-SA 3.0`).
> * **Funky / Forky Station** (`funky-station/forky-station`): Dispatcher reference (`AGPL-3.0-or-later` / `MIT`, `CC-BY-SA 3.0`).
- [~] **IPCs (`_Sweet/`):** Copied CC-BY-SA-3.0 sprites/RSIs, voice audio, attributions, and name datasets from Goob's `_EinsteinEngines` into `Resources/*/_Sweet/`. Rewrote species/body/organs cleanly against vanilla WizDen `#47372` (`Resources/Prototypes/_Sweet/Species/ipc.yml`, `Resources/Prototypes/_Sweet/Body/Species/ipc.yml`) with `Barotrauma` pressure vulnerability and `IpcChassisComponent` (no Goob `_Shitmed`/`HarpySinger`/`_EinsteinEngines` bloat). Still TODO: battery-drain/charging system, emag/Malf firmware override, CRT emote switching, and `Silicon` department/faction integration.
- [ ] **The Three Cults:**
  - **Cosmic Cult:** Ready to port from Goob's `_DV/CosmicCult/` (Delta-V Monument/Entropy implementation).
  - **Blood Cult:** Ready to survey/port from Funky Station (`funky-station/forky-station`).
  - **Clockwork Cult:** Not in Goob/Funky — custom build later (vanilla only has `RatvarianLanguageSystem`).
- [ ] **Virology & Xenobiology:** Both exist cleanly under Goob's `Content.Goobstation.*/Virology/` (swab/pen/machines) and `Content.Goobstation.*/Xenobiology/` (breeds/grinder/bounty console). Survey before writing from scratch.
- [ ] **Station AI Quality-of-Life:** Small, clean candidates in Goob's `Content.Goobstation.*/CustomLawboard/` and `Content.Goobstation.*/Silicon/AiCameraWarping/`.
- [ ] **Cyberlimb Sprites (Medical Roboticist):** Found under Goob's `Resources/Textures/_Goobstation/Mobs/Customization/Ported/Arcane/.../Cyberlimbs/` (Bishop, Hephaestus, Morpheus).
- [ ] **Extra Maps & Content:** `Eden` (if desired); survey downstream forks for Genetics.
- [x] **False Bottom Crate (`_Sweet/`):** Clean WizDen-native crate (`CrateFalseBottom`) reusing vanilla `CrateGenericSteel` sprite — 5 Steel + 1 Plasteel recipe, `4×3` (12-slot) false-bottom `Storage` grid.

## Phase 4 — Larger Original Systems
- [ ] Full *Barotrauma*-style **Station AI macro tactical map** UI.
- [ ] *RimWorld*-style **bot routing** + Utility Drones.
- [ ] **Addressable Matrix Pixel Screens** & expanded logic circuits.
- [ ] Independent **Salvage contractor** station/dock loop and specialized ATS depots (`Engi`, `Sci`, `Med`, `Sec`).
