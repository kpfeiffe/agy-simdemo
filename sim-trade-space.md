# Simulation Trade Space

**Question:** Is Godot a good fit for building a constructive simulation, and are
there better open-source tools for the job?

**Last updated:** 2026-07-25

---

## 1. Context that decides the answer

"Constructive simulation" spans a wide range of tools and needs, so the answer
depends entirely on the intended use. The intent here is specific:

> A **better-than-PowerPoint demonstration tool** that shows how our own
> **weather and ocean services** meaningfully impact weapons, systems, platforms,
> and ultimately **tactics** — shown to prospective customers who already operate
> their own simulation ecosystems (AFSIM, JSAF, OneSAF, and other defense sims)
> using DIS, HLA, TENA, and emerging web-service standards.

Explicit non-goals: large Monte Carlo runs, analysis-grade batch studies, or
high entity counts.

This is a **demonstration / business-development** artifact, not an analysis
engine. That reframes the whole trade space.

---

## 2. What "constructive simulation" means (and why it matters for tooling)

In the M&S taxonomy:

- **Live** — real people, real systems.
- **Virtual** — real people, simulated systems (human-in-the-loop cockpit sims).
- **Constructive** — simulated people operating simulated systems; forces and
  outcomes are computed. *(Panopticon, and this demo, are constructive.)*

Key consequence: a constructive sim is fundamentally a **compute-and-model
problem, not a rendering problem.** The hard parts are entity/kinematics models,
sensor/detection, engagement/attrition, C2/behavior, and time management.
Rendering the map is the easy, secondary layer.

Constructive sims also come in flavors with very different tooling needs:

| Flavor | Characteristics | Natural tooling |
|---|---|---|
| Interactive wargame / teaching / demo | Human-in-the-loop, modest entity counts, UX matters, self-contained app | Game engine (Godot), or web/geospatial stack |
| Analysis / experimentation | Monte Carlo, parameter sweeps, large entity counts, headless batch, determinism | Standalone engine library (Rust/C++, or Python/Julia agent frameworks) |
| Interoperable / federated | Must plug into other simulators via DIS/HLA/TENA | Purpose-built M&S framework + standards middleware |

**This project is the first flavor.**

---

## 3. Core architectural principle

Regardless of tool: **separate the model/engine from the presentation.** The
engine should be deterministic, headless-capable, and reusable; the UI is one of
possibly several clients.

Panopticon already embodies this — the model has a TypeScript implementation (the
web UI) *and* a Python `gym` implementation (headless / RL / analysis). The Godot
port kept `engine/` free of any scene-tree dependency, which preserves the split
inside the project. Caveat: GDScript still couples the engine to the Godot
*runtime* (you need the Godot binary to run or test it, and its RNG isn't portable
across languages — which is why cross-engine parity required a hand-rolled
Mulberry32 PRNG). For a demo, that coupling is acceptable; for an analysis library
it would not be.

---

## 4. Godot assessment for this goal

**Verdict: a good fit — keep it.** A polished, interactive, visual demonstrator
with modest entity counts and no Monte Carlo is squarely Godot's strength. The
earlier concerns about game engines for constructive sims — GDScript performance,
HPC batch, 10k+ entities, analysis-grade determinism — **do not apply to a demo.**

**Strengths that matter here**

- Fast to build attractive, bespoke, interactive UI (proven: a tactical map,
  selection, info cards, event log, layer controls came together quickly).
- Cross-platform, MIT-licensed, zero cost.
- **Offline single binary** — genuinely valuable in air-gapped / secure customer
  settings where a browser-based tool is awkward.

**Weaknesses — mostly irrelevant to a demo**

- GDScript is interpreted (fine for hundreds of entities at 1 Hz; poor at
  thousands / high rate). *Not needed here.*
- Not built for HPC batch / 10k-iteration Monte Carlo. *Not needed here.*
- No native DIS/HLA/TENA — interoperability requires bridges (see §7).
- No official Cesium / geospatial-3D stack (terrain, LOS/EW over elevation).
- No first-class ECS (we used hand-built data-oriented structures — fine at
  demo scale).

---

## 5. The reframe: the environment is the star, not the sim engine

The pitch is "our weather/ocean services change weapons, systems, platforms, and
tactics." So engineering effort should move **away from more combat fidelity**
(the existing engine port is already plenty for a demo) and **toward making the
environment visibly drive outcomes.**

This is well-supported by what's already built: **detection range and weapon
engagement range are first-class in the engine**, so they are the natural hooks
for environmental effects.

### Environment → effect couplings that resonate with a defense M&S audience

| Environmental driver | Effect on the sim | Sells which service |
|---|---|---|
| Evaporation duct / atmospheric ducting | Radar horizon extends or collapses → detection range | Weather |
| Humidity / temperature | IR/EO sensor & weapon range | Weather |
| Sound-speed profile / thermocline / CZ & shadow zones | Sonar detection range swings by an order of magnitude | **Ocean (strongest ASW story)** |
| Sea state / wind | Small-boat & USV operability, seakeeping, carrier ops, sea-skimmer behavior | Ocean + Weather |
| Currents / waves | Transit time, fuel/endurance, station-keeping | Ocean |
| Visibility / cloud / icing / winds aloft | EO/IR guidance, aircraft performance, weapon release envelopes | Weather |

**The demo moment:** a live toggle — *"apply today's met-ocean field"* — that
visibly swings a detection or weapon range and changes who-sees-whom.
*E.g., "Today's evaporation duct: the SAM detects the sea-skimmer at 12 nm.
Standard atmosphere: 28 nm. Here's the tactical difference."* No PowerPoint can do
that. This turns the tool from "a wargame" into "a demonstration of our services'
impact."

---

## 6. The honest caveat — where a different tool leads

Environmental data is inherently **geospatial, gridded, and time-dynamic** (wind
fields, SST, sea state, fronts, sound-speed profiles, bathymetry). The
**geospatial-web stack — CesiumJS, or MapLibre + deck.gl — has first-class,
ready-made support for exactly this** (imagery time series, contour/heatmap
layers, animated particle wind fields, vertical profiles, terrain/bathymetry). In
Godot, each overlay is hand-rolled 2D drawing.

Three reasons this is worth *noting* (not necessarily switching):

- **CesiumJS is very well-regarded in the geoint/defense community** — credibility
  with this audience.
- **Panopticon is already a web app** (TypeScript + OpenLayers) — a web path
  reuses more of the original.
- It is the natural home if environmental viz becomes elaborate (3D globe,
  volumetric atmosphere, terrain-masked LOS).

**Recommendation:** for a **2D tactical demo with a few environmental overlays,
stay in Godot** — we're ahead, it's offline, and the effect couplings are simple
to wire. Reconsider CesiumJS/web only if the **environmental visualization itself
becomes the centerpiece** (rich animated met-ocean fields over a 3D globe). Real
fork, but not one that must be taken now.

Note the offline/browser tradeoff cuts both ways: browser tools are easy to
distribute but awkward in air-gapped/classified settings; Godot's offline binary
is the opposite.

---

## 7. Interoperability — credibility, sized for a demo

You do not need a full federate; you need to *signal* that this plugs into the
customers' ecosystems. Realistic sizing:

| Standard | What it is | Effort for this demo |
|---|---|---|
| **DIS** (IEEE 1278) | UDP PDUs (Entity State, Fire, Detonation); broadcast/multicast | **Quick win.** Open libs (`open-dis` for Python/C++/JS). Emit entity-state PDUs so the scenario appears live in a standard DIS viewer, or ingest OneSAF/JSAF tracks. Godot has UDP, or run a small Python sidecar. Genuine "it interoperates" moment. |
| **HLA** (IEEE 1516) | Needs an RTI + FOM; RPR-FOM bridges to DIS | **Roadmap / stretch.** Open RTIs exist: Portico, OpenRTI, CERTI. |
| **TENA** | Government-controlled middleware, not open source | **Roadmap / via gateway.** |
| **REST / web services** | Where the weather/ocean services already live | **Natural fit.** The demo pulling environmental fields from your REST endpoints *is* the "emerging standards" story the customers named. |
| **MSDL** | Military Scenario Definition Language (scenario interchange) | Optional — enables importing scenarios from their generators. |

The message to the audience: *"This isn't a replacement for your sim — it's a
lightweight, standards-friendly demonstrator of how our environmental services
drive effects, and here's how it interoperates: DIS today, HLA/TENA on the
roadmap, REST for our data."*

Note: **AFSIM** — the reference constructive-sim framework in this space — is US
Government, export-controlled, and **not open source**; it's the benchmark the
audience knows, not a tool you'd adopt.

---

## 8. Alternative open-source tools (survey)

| Category | Tools | Fit / notes |
|---|---|---|
| Purpose-built M&S | **AFSIM** (not OSS, gov/export-controlled); NASA **Trick** (open, vehicle/engineering-oriented) | AFSIM is the benchmark, not adoptable; Trick is a real open sim environment but not a wargame UI |
| Agent-based frameworks | **Mesa** (Python), **Agents.jl** (Julia, fast), **Repast**/**MASON** (Java), **NetLogo** | Great for an analysis *engine* with batch/Monte-Carlo tooling; pair with separate viz. Overkill for a demo |
| ECS / performance engines | **Bevy** (Rust, ECS-native), **O3DE** (Apache-2.0, 3D-first, has **Cesium for O3DE**) | Bevy shines for large entity counts + determinism (build your own UI). O3DE if geospatial-3D matters |
| Geospatial / web | **CesiumJS** (Apache-2.0, 3D globe), **MapLibre** + **deck.gl** | Best-in-class for environmental/geospatial time-dynamic viz; audience-familiar; matches Panopticon's existing web stack |
| Game engines | **Godot** (MIT), Unity/Unreal (not OSS) | Godot: bespoke interactive app, offline binary — **the current choice, and appropriate for the demo goal** |

---

## 9. Recommendation & next steps

**Continue in Godot for this demonstrator.** It is an appropriate, even strong,
choice for a better-than-PowerPoint interactive demo, and the port work to date is
a solid, credible substrate. Shift effort from combat fidelity to the two things
that actually sell the story:

1. **Environmental-effects vertical slice** *(highest priority — this is the value
   proposition).* An "environment layer" (start with an EM duct or a sound-speed
   profile) that modulates detection/weapon ranges, with a visible before/after and
   the affected ranges drawn on the map. Reuses the engine hooks already in place.
   Design the data path so it can start from a static profile and later pull from a
   REST endpoint shaped like your services.

2. **DIS output bridge** *(interoperability credibility).* Broadcast entity-state
   PDUs so the scenario appears in a standard DIS viewer.

**When to revisit the tool choice:** only if the environmental visualization
becomes the centerpiece (animated met-ocean fields, 3D globe, terrain-masked
line-of-sight) — at which point CesiumJS / a geospatial-web stack becomes the
stronger foundation, and also aligns with the audience and Panopticon's existing
web codebase.

**What transfers regardless of tool:** the faithful engine port, the parity
harness, and the model understanding all carry over; the decoupled `engine/` means
the Godot UI could become just one client rather than the whole system.
