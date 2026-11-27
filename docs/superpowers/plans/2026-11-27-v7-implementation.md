# 0.7 工业设施与七干员 Implementation Plan

> For agentic workers: use executing-plans for integration, with independent asset/import tasks dispatched in parallel. User approved production in this chat.

**Goal:** Seven individually playable operators in an original industrial facility, delivered as a verified Windows executable and complete ZIP.
**Architecture:** Keep procedural geometry and original four mechanics. Dispatch by operator identity before legacy job logic; isolate new character combat in a partial controller file. Expand catalog, preview selection, model/voice imports and presentation.
**Tech Stack:** Unity 2022.3, C#, Python asset/import scripts, existing .NET offline checks.
**Spec:** docs/superpowers/specs/2026-11-27-roster-industrial-design.md

## Global constraints
E2 level90, P1, trust0, no modules, M3; original PRTS models and JP audio. Keep user damage formulas, eight generated room families and solid enclosure. User explicitly approved implementation; routine technical decisions are delegated. Work in existing requested project; Git resolves to the user home, so do not commit or manipulate that unrelated repository.

## Review focus
- Same profession must not inherit another operator's talents or skills.
- New projectile on-hit effects must only affect its actual target and expire on time.
- Seven selection entries must all be reachable by mouse and keys, with no missing portraits.
- Last stand, permanent skills and self damage must reset on a new run.
- Industrial scenery must not create collision obstructions or stretched backgrounds.

### Task 1 — Imported roster (independent)
Files: Tools/import_prts.py, Tools/import_voices.py or dedicated additive importer; catalog, three model directories and voice folders, Research sources.
- [x] Add failing data checks for seven unique entries, E2 stats, two talents, three M3 skills and resource integrity.
- [x] Import Blaze, Schwarz and Ceobe additively and preserve existing four.
- [x] Record exact skill/talent values, original URLs and JP audio hashes. Validate resources.

### Task 2 — Industrial environment (independent)
Files: World.cs, DungeonArt.cs, Tools/generate_industrial_art.py and new original resources.
- [x] Replace stone/wood/gothic props with steel modules, maintenance catwalks, lamps, pipes, cabinets, shutters, medical terminal and transport exit.
- [x] Keep geometry/collision definitions unchanged; retain native texture proportions.
- [x] Validate asset availability and compile; final screenshot review occurs after integration.

### Task 3 — Individual combat and selection (integration)
Files: PlayerController.cs, NewOperatorCombat.cs, EnemyController.cs, Projectile.cs, Effects.cs, Game.cs, GameUI.cs, CombatRules.cs; offline and runtime tests.
- [x] Add failing damage/identity/skill-clock tests; run RED.
- [x] Implement independent Blaze, Schwarz and Ceobe behavior from imported M3 blackboards; preserve original four identities.
- [x] Build distinct saw sparks, bolts and throwing weapons. Verify debuffs, last stand, final burst and damage type switches.
- [x] Expand portrait array/selection to seven using paged four-card selection and keys1–7; exercise old and new entries.
- [x] Run GREEN offline/compile and all prior checks.

### Task 4 — Review/build/delivery
Files: RuntimeSmoke.cs, Editor/ProjectBuilder.cs, README, DESIGN-V7.md, package_project.py, QA.
- [x] Add seven-operator runtime checks and three-zone screenshots, run tests on current build.
- [x] Fresh review of modified production files; fix material findings and rerun affected verification.
- [x] Final Windows runtime completion and package via python Tools/package_project.py (current build and all runtime checks passed).
- [x] Verify ZIP integrity, version, DLL dependencies and fresh runtime result before delivering links.
