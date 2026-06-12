# Race Game (Unity 6.3 / 6000.3.10f1)

A Mario-Kart-style arcade racer. This repo currently contains **Prototype 1: the drift / mini-turbo
physics** — the system pitched as the one to build first (see below).

---

## Why drift physics first?

Given the choice between **drift physics**, the **item probability matrix**, and **track layout**,
the drift loop is the correct first prototype:

1. **It's the irreducible "feel."** A kart racer lives or dies on the few seconds *before* an item or
   corner matters. If hop → slide → charge → mini-turbo isn't satisfying, nothing downstream saves it.
   It's the highest-risk unknown, so you prove it first.
2. **The other systems depend on it.** The item matrix needs *race position* → needs checkpoints/spline
   → needs a kart that drives. Track "drift zones" are literally *measured* against how long a Purple
   charge takes — you can't size a corner before the drift constants exist.
3. **It's the cheapest to validate in isolation** — a flat plane and a capsule, no art/AI/netcode.
4. **The item matrix isn't a prototype, it's a spreadsheet** — a weighted table you tune over hundreds
   of playtests, with near-zero technical risk.

**Build order: drift physics → minimal track skeleton (for position) → item matrix.**

---

## Run it

1. Open the project in Unity **6000.3.10f1** (Unity Hub ▸ Add ▸ select this folder).
2. Menu bar ▸ **RaceGame ▸ Build Drift Test Scene**. This generates `Assets/Scenes/DriftTest.unity`
   fully wired (kart, chase cam, walls, an off-road patch, a boost pad) and a default
   `Assets/Settings/DefaultKartStats.asset`.
3. Press **Play**.

### Circuit race (the track from the reference photo)

Menu bar ▸ **RaceGame ▸ Build Circuit Race Scene** → generates `Assets/Scenes/CircuitRace.unity`:
a spline shaped like the **Circuit de Barcelona-Catalunya** (16 corners + start/finish straight),
a procedural road with grass run-off, your car on pole, and **5 AI opponents** over **3 laps** with
live position/lap tracking. Press **Play**. Same controls; the HUD shows POS, LAP, speed, and drift
charge. Drive off onto the grass and you slow down; fall off or get stuck and Lakitu drops you back
on the racing line.

**Items:** drive through the floating cyan boxes to roll an item (weighted by your race position —
leaders get defensive items, the back of the pack gets boosts/shells). **LeftCtrl** uses it. The
top-right HUD shows what you're holding. AI use their items automatically.

**Cars:** each racer is a different **Quaternius "LowPoly Cars"** vehicle (CC0, `Assets/Models/RealisticCars/`):
you drive the RaceCar; AI get BasicCar, CopCar, Taxi, SimpleCarHigh, SimpleCarShort — each with its own
palette texture. Fallback chain: Quaternius → Kenney Car Kit (`Assets/Models/Cars/`) → primitive rig, so the
scene always builds. Per-model forward-axis fixes live in `CircuitSceneBuilder.CarDefs` (RaceCar needs 180°).
To swap in any other model (e.g. one you add from the Unity Asset Store via your account), drop it in a
Models folder and point a `CarDef` at it.

**Road obstacles** (`Obstacles` node, built by the scene builder):
- **Cones & boxes** — light knockable Rigidbodies; plowing through scatters them with almost no speed loss
  (the kart ignores collision scrub from rigidbodies under 20 kg mass).
- **Tire stacks** — static; hitting one is a real wall-style momentum scrub.
- **Oil slicks** — dark patches; crossing one above ~7 speed spins you out briefly (same hit path as a banana).
Placement t-values are in `CircuitSceneBuilder.CreateRoadObstacles`, kept clear of item-box rows.

Tune the field on the `RaceManager` object (laps), per-car `AIKartInput` (skill, racing-line offset,
drift), `ItemManager` (hit duration, shell speed), and `KartItemHolder` (mushroom boost). The track
shape lives on the `Track` object's `TrackPath.points`; road/curbs/barriers are the child objects.

### Controls (keyboard test layout)

| Key | Action |
| --- | --- |
| `W` / `Up` | Accelerate |
| `S` / `Down` | Brake / reverse |
| `A` `D` / `Left` `Right` | Steer |
| `Space` (or `RShift`) | Hop — **hold + steer** to drift |
| `LeftCtrl` | Item (reserved; no item system yet) |

A connected gamepad also works (left stick steer, button 0 accelerate, button 1 brake,
R-shoulder drift, L-shoulder item).

**The drift loop to feel:** get moving, tap `Space` to hop, and while landing keep `Space` held and
steer — sparks/HUD go **charging → Blue → Orange → Purple**. Release `Space` to fire a mini-turbo
whose speed and duration scale with the tier you reached. Drive over the green patch (off-road slow)
and the cyan pad (boost) to feel the surface seams.

---

## Architecture (and the seams left for later systems)

```
Assets/Scripts/
  Input/
    IKartInput.cs          Hardware-agnostic intent struct + interface.
    PlayerKartInput.cs       └─ human source. AI and ghost-replay sources slot in here untouched.
  Vehicle/
    KartStats.cs           ScriptableObject: every tunable handling value + mini-turbo tiers.
    KartController.cs      Arcade physics + hop/drift/charge/mini-turbo state machine. The core.
    KartSparks.cs          Reads controller events → colored spark VFX (Blue/Orange/Purple).
  Surfaces/
    SurfaceZones.cs        SurfaceZone (off-road clamp) + BoostPad. The track-layer contract.
  Camera/SimpleFollowCamera.cs
  UI/KartHud.cs            Throwaway IMGUI readout of speed / charge / boost.
Assets/Editor/
  DriftTestSceneBuilder.cs One-click playable scene generator.
```

Deliberate seams so the next systems bolt on without rework:

- **`IKartInput`** — the same interface feeds a human, an AI driving the spline, or a Time-Trial
  **ghost** replaying recorded input. The physics never knows the difference.
- **`KartController.SpeedClassMultiplier`** — the hook for **engine classes** (50/100/150/200cc);
  they "simply scale the base global movement speed," exactly this field.
- **`ApplyBoost()` / `SetSurfaceMultiplier()`** — the public contract the **track layer** drives
  (dash panels, off-road, mushrooms) without touching kart internals.
- **Controller events** (`OnMiniTurbo`, `OnDriftTierChanged`, …) — VFX/UI/audio/AI subscribe; the
  physics stays decoupled from presentation.

---

## Tuning

Everything lives on `Assets/Settings/DefaultKartStats.asset` (select it to edit in the Inspector).
Start here:

- **`miniTurboTiers`** — `chargeTime` (seconds to reach Blue/Orange/Purple) and the `boostSpeed` /
  `boostDuration` payoff. This curve *is* the skill ceiling. Track drift-zone lengths get measured
  against these times.
- **`grip` vs `driftGrip`** — how slidey a drift feels.
- **`turnRate` / `driftTurnRate` / `driftSteerInfluence`** — cornering and how much live steering can
  tighten a drift.

---

## Input note (a conscious tradeoff)

The prototype uses Unity's built-in Input Manager so it runs with **zero package setup**. It's kept
behind `IKartInput`, so migrating to the new Input System (rebinding, split-screen, richer gamepad
support) is a one-file change when we build the front-end / local-multiplayer layer.

---

## Roadmap

- [x] **P1 — Drift / mini-turbo physics** (`DriftTest` scene)
- [x] **P2 — Track skeleton:** central Catmull-Rom spline (Circuit de Barcelona-Catalunya),
  procedural road mesh, position/lap tracking, Lakitu rescue, off-road run-off. (`CircuitRace` scene)
- [x] **AI racers** — spline followers implementing `IKartInput`; they drift the hairpins for mini-turbos and use items.
- [x] **Real car models** — imported **Kenney Car Kit (CC0)** vehicles (a different one per racer), with the
  primitive rig kept as an automatic fallback.
- [x] **Track polish** — curbs, guard-rail barriers (with grass run-off), refined final-sector chicane.
- [x] **P3 — Item system:** rotating item boxes, position-weighted roulette (rubber-banding), and items —
  Mushroom (boost), Banana (drop), Green Shell (bounces off barriers), Red Shell (rides the spline to the kart ahead).
- [ ] Time Trials + ghost record/replay (replay source implementing `IKartInput`).
- [ ] Engine classes, Grand Prix, Battle modes.
- [ ] Anti-gravity (gravity vector aligned to surface normal; spin-boost on contact).
```
