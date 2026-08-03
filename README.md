# Constructive Military Simulation Engine (`agy-simdemo`)

> A modern, lightweight constructive military simulation engine bridging **Godot 4** (2D strategic map & MIL-STD-2525D visualization UI) with a high-tick **.NET 8 C#** simulation loop, **IEEE 1278.1 DIS** interoperability networking, **MongoDB ODIN** equipment metadata, and multi-domain **METOC** atmosphere & ocean acoustics physics models.

[![GitHub Repository](https://img.shields.io/badge/GitHub-kpfeiffe%2Fagy--simdemo-blue?logo=github)](https://github.com/kpfeiffe/agy-simdemo)
[![Godot Engine](https://img.shields.io/badge/Godot-v4.7.1--stable-blueviolet?logo=godotengine)](https://godotengine.org/)
[![.NET Core](https://img.shields.io/badge/.NET-8.0--C%23-512BD4?logo=dotnet)](https://dotnet.microsoft.com/)
[![DIS Protocol](https://img.shields.io/badge/DIS-IEEE%201278.1-green)](https://github.com/open-dis/open-dis-csharp)

---

## 🏛️ Architectural Blueprint

Enterprise-level constructive simulations (such as AFSIM, OneSAF, JSAF, and SIMDIS) rely on decoupled architectures to separate heavy mathematical tick loops from user visualization. This project implements that blueprint in Godot 4 and .NET:

```text
       +---------------------------------------------------------+
       |                  GODOT 4 ENGINE UI                      |
       |  - 2D Strategic Map (Vector Map / Canvas2D)             |
       |  - MIL-STD-2525D Tactical Symbology & Amplifiers        |
       |  - Constructive Motion Traces & Breadcrumb Trails       |
       |  - Interactive METOC & Scenario HUD Controls            |
       +----------------------------+----------------------------+
                                    |
                  (2-Way UDP Control Sync / Port 3002)
                                    |
       +----------------------------v----------------------------+
       |             CONSTRUCTIVE SIMULATION CORE (C#/.NET)      |
       |  - Time-Stepped Discrete Loop (Deterministic High-Tick) |
       |  - Dynamic Kinematics & Line-Segment Intercept Math     |
       |  - Autonomous Multi-Target Aegis Salvo Firing Logic     |
       +----------------------------+----------------------------+
                                    |
                   (IEEE 1278.1 DIS Telemetry / Port 3000)
                                    |
       +----------------------------v----------------------------+
       |             METOC PHYSICS & SENSOR ENGINES              |
       |  - Blake Radar Equation & Beer-Lambert Optical Extinction|
       |  - RF Evaporative Ducting (OTH Propagation)             |
       |  - Ocean Thermocline Shadow Zones & Wenz Ambient Noise  |
       |  - MongoDB ODIN Worldwide Equipment Data Integration    |
       +---------------------------------------------------------+
```

---

## 🌟 Key Features & Capabilities

### 1. MIL-STD-2525D Tactical Symbology & Amplifiers
* **Authentic Symbology**: Color-coded force affiliation (**Blue** Friendly `#00A8F0`, **Red** Hostile `#F53333`, **Green** Neutral `#00CC59`).
* **Functional Unit Glyphs**: Dedicated icons for Air Defense Radar (`RADAR`), Surface-to-Air Missile (`SAM`), Fixed-Wing Fighter (`STRIKE`), Reconnaissance / Electronic Warfare (`RECON`), Tracked Armor Ground Units (`GND`), Surface Combatants (`DDG`), and Submarines (`SUB`).
* **Standard Amplifiers**: Displays mandatory MIL-STD-2525 designators (Field V) and unique entity names (Field T).

### 2. Constructive Motion Traces & Breadcrumb Trails (AFSIM / OneSAF / JSAF Style)
* **Historical Trajectory Buffers**: Entities maintain a position history buffer (up to 60 samples).
* **Fading Motion Ribbons**: Renders smooth trajectory lines fading from tail opacity (15%) to head opacity (85%).
* **Tactical Node Dots**: Renders discrete breadcrumb dots every 4 samples along the path—matching the exact visualization standard used in JSAF, OneSAF, AFSIM, and SIMDIS.
* **Interactive Control**: Toggleable live via HUD button `[ 📍 Traces: ON / OFF ]`.

### 3. Multi-Domain METOC Environmental & Ocean Impact Engine
All weather parameters are externalized in [`config/weather_profiles.json`](config/weather_profiles.json) and evaluated in C# sensor equations:
* **Atmospheric Insertion Loss**: Evaluates rain rate ($0\text{ to }45\text{ mm/hr}$) and fog density ($0\text{ to }0.9\text{ g/m}^3$). Demonstrates the **"Wet Radome"** effect, where heavy rain forms a dielectric water film over phased-array radar faces, collapsing effective SAM engagement envelopes from $75\text{ km}$ down to $41.3\text{ km}$.
* **RF Evaporative Ducting**: Simulates boundary layer marine ducting, providing $+25\%$ (**Moderate Duct**) and $+50\%$ (**Strong Duct**) over-the-horizon (OTH) radar range extension.
* **Ocean ASW Acoustics**:
  * **`StrongThermocline`**: Simulates a strong thermal layer at $-80\text{ m}$ depth. Hull-mounted sonar detection drops to **35%** due to acoustic shadow zones, while dipping sonars (MH-60R ALFS) lowered below the layer achieve **140%** detection range.
  * **`RoughSeaState`**: Sea State 6 ($15\text{ m/s}$ winds) elevates Wenz ocean ambient noise ($60-80\text{ dB}$), collapsing passive towed-array sonar range to **40%**.
  * **`ConvergenceZone`**: Simulates deep-water sound ray refocusing at $55\text{ km}$ ($30\text{ nmi}$) CZ rings, extending passive acoustic range by **+60%**.

### 4. Autonomous Salvo Engagement & Domain-Specific Targeting Policy
* **Concurrent Salvo Firing**: As hostile threats enter an asset's engagement ring, Aegis-style weapon control system fires Mach 4 RIM-66 SM-2 Block IIIA interceptors or sub-launched YJ-18 missiles at each unassigned threat.
* **Domain-Specific Targeting Filter**: Submarines (`EntityKind.Submarine`) launch Sub-Launched Anti-Ship Cruise Missiles (`YJ18-SubSSM`) and Torpedoes **exclusively at Surface warships** or Subsurface targets, ignoring airborne helicopters and patrol planes.
* **High-Precision Kinematics**: Uses continuous line-segment intersection math to ensure Mach 3.5+ interceptors score valid hits at high simulation speeds (1x to 20x).

### 5. MongoDB ODIN Catalog Integration
* **Worldwide Equipment Guide (WEG) Source**: Equipment metadata and catalog documents are sourced directly from the official **US Army TRADOC ODIN Worldwide Equipment Guide** ([`https://odin.t2com.army.mil/WEG`](https://odin.t2com.army.mil/WEG)).
* **MongoDB Catalog Processing**: The standalone batch enricher ([`scripts/populate_scenario_from_mongo.py`](scripts/populate_scenario_from_mongo.py)) queries a local MongoDB `odin` database (`worldwide_equipment_guide` collection containing 4,027 ODIN equipment items).
* **Automated Scenario Enrichment**: Matches scenario entities against official military specs, populating `mongo_reference_id`, `mongo_equipment_name`, and `mongo_domain` metadata directly into JSON scenarios with zero runtime overhead.

---

## 🎯 Operational Scenarios Included

| Scenario File | Region | Description | Key Platforms |
| :--- | :--- | :--- | :--- |
| [`scenarios/south_china_sea_asw.json`](scenarios/south_china_sea_asw.json) | ⚓ **South China Sea** | US Navy DDG, P-8A Poseidon & MH-60R Seahawk ASW package vs PLAN Type 093B SSN & Type 039C AIP attack submarines operating below the thermocline. | USS *Arleigh Burke*, P-8A, MH-60R, Type 093B SSN, Type 039C SSK |
| [`scenarios/taiwan_strait_air_defense.json`](scenarios/taiwan_strait_air_defense.json) | 🇹🇼 **Taiwan Strait** | ROC Patriot PAC-3 & Sky Bow III air defense vs PLAAF J-20 stealth fighters, Y-20 Standoff Jammer, and PLAN Type 055 Destroyer. | Patriot PAC-3, Sky Bow III, J-20, Y-20, Type 055 DDG |
| [`scenarios/red_sea_uss_carney_intercept.json`](scenarios/red_sea_uss_carney_intercept.json) | 🌊 **Red Sea** | USS *Carney* (DDG-64) and *M/V Maersk Detroit* intercepting Houthi Land-Attack Cruise Missiles (Quds-4) and Kamikaze Suicide Drones (Samad-3). | USS *Carney*, M/V Maersk Detroit, Quds-4 LACM, Samad-3 UAV |
| [`scenarios/red_sea_houthi_uncontested_strike.json`](scenarios/red_sea_houthi_uncontested_strike.json) | 💥 **Red Sea** | Disarmed Blue defense sandbox testing unmitigated Red strike vectors. | USS *Carney* (Disarmed), Houthi LACM / UAV |
| [`scenarios/default_air_defense.json`](scenarios/default_air_defense.json) | 🛡️ **San Diego Coast** | Default air defense, electronic warfare standoff jamming, and IR flare countermeasure sandbox. | Blue SAM, Red Strike Aircraft, Shadow Jammer |

---

## 🚀 Quick Start Guide

### Prerequisites
* **Godot Engine**: `v4.2` or later (Godot .NET / Mono variant recommended)
* **.NET SDK**: `8.0` or later
* **Python**: `3.11+` (with [`uv`](https://github.com/astral-sh/uv) package manager)

### 1. Build & Run the C# Core Engine
```bash
# Clone the repository
git clone git@github.com:kpfeiffe/agy-simdemo.git
cd agy-simdemo

# Build the C# .NET solution
dotnet build SimDemo.csproj

# Run a scenario (e.g., South China Sea ASW)
dotnet run --project SimDemo.csproj scenarios/south_china_sea_asw.json
```

### 2. Launch the Godot 4 Strategic Map UI
Open the project directory in **Godot Engine 4** or launch headlessly/via CLI:
```bash
/Applications/Godot.app/Contents/MacOS/Godot --path .
```
> **Automated DIS Sync**: As soon as C# starts broadcasting DIS PDUs, the Godot UI **automatically detects incoming DIS entity markings** and switches its scenario, playbox center, vector coastlines, and HUD header in 100% lockstep!

### 3. (Optional) Run the Python DIS Telemetry Dashboard
```bash
cd telemetry
uv run python3 telemetry_dashboard.py
```
Provides a real-time terminal UI monitoring incoming DIS Entity State PDUs, packet frequencies, and spatial bounding boxes over UDP Port 3000.

---

## 🎮 Interactive HUD & Keyboard Controls

| Control Input | Function |
| :--- | :--- |
| **`[ ▶️ Start Scenario ]` / `[ 🟢 RUNNING ]`** | Toggles simulation run/pause state (sends UDP `START`/`PAUSE` command). |
| **`Speed: [ ▼ 1x to 20x ]`** | Real-time simulation time acceleration (1x, 2x, 4x, 8x, 16x, 20x). |
| **`Scenario: [ ▼ ]` / `[T]`** | Switches active scenario JSON file with automatic renderer node cleanup. |
| **`METOC: [ ▼ ]`** | Live switching between 9 weather/ocean acoustic ducting profiles. |
| **`[ 🔄 Reset ]` / `Shift+R`** | Resets simulation loop back to $t = 0.0\text{ s}$ while **preserving active camera zoom level and pan position**. |
| **`[ 📍 Traces: ON/OFF ]`** | Toggles Constructive Motion Traces and breadcrumb trails on/off. |
| **`[ 🗺️ Map On/Off ]` / `[M]`** | Toggles Natural Earth vector landmass coastlines and country border overlays. |
| **`[E]` Key** | Commands selected Blue warship to launch a manual SM-2 interceptor at target. |
| **`[F]` Key** | Dispenses IR decoy flares / active EW decoys from selected platform. |
| **Mouse Wheel / Pinch** | Cursor-anchored smooth strategic map zooming ($0.02\times$ to $12.0\times$). |
| **Middle-Click / Drag** | Smooth strategic map panning. |

---

## 📁 Repository Structure

```text
agy-simdemo/
├── GEMINI.md                            # Architectural blueprint & project rules
├── RED_SEA_USS_CARNEY_SCENARIO.md       # Comprehensive technical summary & math docs
├── SimDemo.csproj                       # C# .NET 8 project manifest
├── project.godot                        # Godot 4 engine project configuration
├── config/
│   └── weather_profiles.json            # Externalized METOC atmosphere & ocean profiles
├── scenarios/                           # Scenario JSON definitions
│   ├── south_china_sea_asw.json
│   ├── taiwan_strait_air_defense.json
│   ├── red_sea_uss_carney_intercept.json
│   ├── red_sea_houthi_uncontested_strike.json
│   └── default_air_defense.json
├── scenes/
│   └── MainMap.tscn                     # Main Godot 2D strategic viewport scene
├── scripts/
│   └── populate_scenario_from_mongo.py  # Standalone MongoDB ODIN catalog enricher
├── src/                                 # Core Source Code
│   ├── Core/
│   │   ├── ScenarioLoader.cs            # JSON scenario loader
│   │   └── SimulationManager.cs         # Master time-stepped loop & targeting engine
│   ├── Domain/                          # Entities, Enums, & GeoLocation
│   ├── Networking/                      # IEEE 1278.1 DIS PDU binary serializer
│   ├── Sensors/                         # Radar equation & METOC calculators
│   └── Visualization/                   # Godot 2D renderers (MIL-STD-2525D, Vector Map)
└── telemetry/                           # Python DIS telemetry listener & terminal TUI
```

---

## 📄 License & Attribution

Built for military constructive simulation prototyping, METOC environment impact demonstration, and geospatial visualization testing using **Godot 4**, **.NET 8**, **OpenDIS**, and **Natural Earth GIS Data**.
