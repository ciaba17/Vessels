# CLAUDE.md

This file provides guidance to Claude Code (claude.ai/code) when working with code in this repository.

## Project status

This repository is at the pre-code stage. The only real content is `NAVAL_PVP_prototipo_spec.md` (Italian), the full spec for the first prototype of a first-person 3D multiplayer naval PvP game. **Read the spec before doing any work.** It is the source of truth and is written as instructions for a coding agent.

No Unity project, build scripts or tests exist yet. They are created in Phase 0. Once they exist, update this file with the real build, run and test commands (for example, Unity batchmode build and the Test Runner command line), and with the actual folder and assembly layout.

## Language conventions

- Design docs, in-game text and UI: **English**. Keep UI strings localizable, not hardcoded.
- Code, identifiers and code comments: **English**.

## Workflow rules from the spec (section 0 and 15)

- Work **one phase at a time**, following spec section 14 (Phase 0 to Phase 10). Don't start phase N+1 until phase N's acceptance criteria are met. Every phase must leave the project compiling and runnable.
- **No hardcoded balance numbers.** Damage, timings, health, cooldowns, respawn times, score weights and similar values go in ScriptableObjects or config files. The numbers in the spec are only starting values.
- For ambiguous requirements, pick the simplest behavior, record it in `DECISIONS.md` and continue. Requirements that are too costly also go there, as a proposed simplification.
- Items marked "fuori scope" (out of scope) must **not** be implemented, but the architecture must stay open to them. Keep `ShipClass`, `Role`, `Weapon` and `Era` generic (spec section 16).
- Don't add unrequested features. Write those ideas in `IDEAS.md`.
- At the end of each phase, write a short summary: what was done, what wasn't, and how to test it. Add automated tests for pure logic (damage, respawn rules, scoring). For anything that needs multiple players, write a step-by-step manual test scenario.
- Use primitives and placeholder or free assets only.
- Known problems go in `KNOWN_ISSUES.md` (Phase 10).

## Tech stack and architecture constraints

- Unity 6.6, PC (Windows), URP, Input System package.
- **Before installing packages, verify exact versions compatible with Unity 6.6 and record them in `DECISIONS.md`.** Before writing networking code, check the docs for the installed package version, because APIs change between versions.
- Netcode for GameObjects + Unity Transport, **server-authoritative**:
  - The server owns ship position and velocity, system state, damage, player health and minigame outcomes. The client runs the interaction, and the server validates the result.
  - Test with host + client, but keep the code compatible with a future dedicated server. It must be possible to run several instances on one machine.
  - Damage, fires, captain orders and radio messages are reliable network messages.
  - Interpolate ships and players. The target is playable up to about 150 ms latency.
- Ship movement is **simplified kinematic** (speed, acceleration, turning with inertia), not fluid dynamics.
- Players walking on board are stored **relative to the ship** (parented to the ship or an equivalent), both locally and over the network. This is the core technical risk of Phases 1 and 2: players must not slide or jitter while the ship turns and accelerates.
- Planned assembly definitions: `Core`, `Ship`, `Roles`, `Combat`, `Networking`, `UI`.
- Prefer events over cross-references between components. Keep classes small, with no magic numbers.
- Voice: Vivox or another solution with 3D positioning. Text chat is an acceptable stand-in until Phase 8. The fleet radio channel only lets the communications officer transmit.

## Core gameplay model (cross-cutting concepts)

- **Ship = systems + compartments.** The systems are hull, engines, rudder, weapons, radio, power, and fire/leak events. 6-8 hit zones map impacts to specific systems and also hurt players inside the struck compartment. Unhandled events get worse over time. A simple "director" modulates event frequency to alternate tension peaks with 10-30 s breathing windows.
- **Roles vs stations:** each player picks a primary role (captain/helm, engines, gunner, comms). Any free station can be used by anyone, at reduced effectiveness (about 50-60%) unless it is their primary role.
- **Minigames and tasks:** active interaction in the 3D world (not hold-to-complete), lasting 10-30 s, with a success or failure outcome. Common tasks give temporary or capped ship bonuses.
- **Hull at 0 → stall:** an emergency task sequence involving all roles, with a 60-90 s timer. Success restores part of the hull. Another hit or a timeout sinks the ship permanently, and its crew becomes spectators.
- **Match:** 2 teams × 2 ships × 4 players, but it must also be playable with 2-4 people (unmanned ships are simple bots or stationary targets). Win by sinking every enemy ship, or by points at the 20-minute limit.

## Engineering Philosophy

- Prefer simple solutions over unnecessary abstractions.
- Reuse existing code before introducing new systems.
- Avoid unnecessary dependencies and frameworks.
- Keep systems modular where complexity justifies it.
- Never sacrifice correctness, security or performance for fewer lines of code.
- Profile before optimizing.
- Do not refactor unrelated code.
- Every abstraction must justify its existence.
