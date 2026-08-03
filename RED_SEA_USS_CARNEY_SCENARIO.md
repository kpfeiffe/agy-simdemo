# USS Carney (DDG-64) Red Sea Air & Missile Defense Simulation
## Technical Overview & Offline Reference Guide

> [!IMPORTANT]
> **Original User Directive & Scenario Source**:
> *"I would like to construct a scenario based on the events described in the article [Navy Times: How one warship thwarting a Houthi attack a year ago changed the Navy](https://www.navytimes.com/news/your-navy/2024/10/19/how-one-warship-thwarting-a-houthi-attack-a-year-ago-changed-the-navy/), using the USS Carney as the Blue defender."*

> [!NOTE]
> This constructive military simulation models the historic October 19, 2023 engagement in the Red Sea, where the **USS *Carney* (DDG-64)** executed a 9-hour continuous air and missile defense operation to thwart a synchronized attack launched by Houthi forces targeting commercial shipping (*M/V Maersk Detroit*) and regional targets.

---

## 1. Executive Summary & Historical Context

On October 19, 2023, while operating in the northern Red Sea, the *Arleigh Burke*-class guided-missile destroyer **USS *Carney* (DDG-64)** detected and intercepted a wave of **Land-Attack Cruise Missiles (LACM - Quds-4)** and **Kamikaze Attack Drones (UAV - Samad-3)** launched from Houthi-controlled territory in Yemen. 

This scenario models the multi-domain interaction between:
* **Blue Defender**: USS *Carney* (DDG-64) equipped with AN/SPY-1D 3D radar, 16x RIM-66 SM-2 Block IIIA Medium Range SAMs, and Nulka Active EW Decoys / Chaff.
* **Protected High-Value Unit**: U.S.-flagged container merchant vessel *M/V Maersk Detroit*.
* **Red Attackers**: A coordinated strike package of Quds-4 LACMs and Samad-3 attack drones on ingress vectors.
* **Uncontested Red Strike Test Scenario (`red_sea_houthi_uncontested_strike.json`)**: A dedicated test scenario with zero Blue SAM weapon range (`weapon_max_range_m: 0.0`) to demonstrate that Red Houthi cruise missiles and UAV drones actively target, steer toward, and impact/destroy USS *Carney* and *M/V Maersk Detroit* when Blue defenses are disarmed.

---

## 2. System Architecture

The simulation combines a high-tick deterministic C# .NET math engine with a Godot 4 2D spectator UI using Distributed Interactive Simulation (DIS IEEE 1278.1) telemetry:

```mermaid
flowchart TD
    subgraph CoreEngine["C# .NET Constructive Core (100 Hz Loop)"]
        A[SimulationManager.cs] --> B[RadarEquation.cs]
        A --> C[SensorRangeCalculator.cs]
        A --> D[OpenDisService.cs]
    end

    subgraph NetworkLayer["DIS Protocol (UDP Port 3000)"]
        D -- IEEE 1278.1 EntityStatePDUs --> E((DIS Network Bridge))
    end

    subgraph GodotUI["Godot 4 Spectator & UI Layer"]
        E --> F[MainSimulationNode.gd]
        F --> G[MilStd2525Renderer.gd]
        F --> H[VectorMapRenderer.gd]
        F --> I[Entity Inspector & HUD Panel]
    end
```

---

## 3. Scenario Specification & Geodetic Playbox

The scenario is defined in JSON format at [`scenarios/red_sea_uss_carney_intercept.json`](file:///Users/kdpfeiff/Projects/antigravity/simdemo/v2/scenarios/red_sea_uss_carney_intercept.json):

### Playbox & Environment Setup
| Parameter | Value | Description |
| :--- | :--- | :--- |
| **Playbox Center** | $25.50^\circ\text{N}, 36.50^\circ\text{E}$ | Northern Red Sea Corridor |
| **Grid Dimensions** | $400\text{ km} \times 400\text{ km}$ | Tactical Air & Surface Operating Area |
| **Default METOC** | Marine Fog ($0.35\text{ g/m}^3$) | Attenuates EO/IR thermal sensors and radar SNR |
| **Sea State** | State 3 | Moderate sea clutter for surface tracking |

### Order of Battle (ORBAT)

| ID | Entity Name | Affiliation | Symbol / Kind | Primary Weapon / Payload | Radar / Sensor |
| :---: | :--- | :---: | :---: | :--- | :--- |
| **101** | `Blue-USS-Carney-DDG64` | Friendly (Blue) | Surface SAM (`SAM`) | 16x RIM-66 SM-2 Block IIIA MR | AN/SPY-1D ($220\text{ km}$) |
| **102** | `Blue-MV-Maersk-Detroit` | Friendly (Blue) | Merchant (`GND`) | None (Escorted Vessel) | Navigation Radar ($40\text{ km}$) |
| **201** | `Red-LACM-Quds4-1` | Hostile (Red) | Cruise Missile (`STRIKE`) | Standoff Warhead | Passive Guidance |
| **202** | `Red-LACM-Quds4-2` | Hostile (Red) | Cruise Missile (`STRIKE`) | Standoff Warhead | Passive Guidance |
| **203** | `Red-UAV-Samad3-1` | Hostile (Red) | Attack Drone (`STRIKE`) | Kamikaze Payload | EO/IR Optical ($25\text{ km}$) |
| **204** | `Red-UAV-Samad3-2` | Hostile (Red) | Attack Drone (`STRIKE`) | Kamikaze Payload | EO/IR Optical ($25\text{ km}$) |
| **205** | `Red-Houthi-Coastal-Radar`| Hostile (Red) | Coastal Radar (`RADAR`) | Target Tracking Data Link | Search Radar ($180\text{ km}$) |

---

## 4. Mongo ODIN Database Catalog Enrichment

To ensure authentic weapon, radar, and platform performance without introducing runtime database dependencies, scenario entities are pre-populated using local MongoDB ODIN database queries:

* **Utility Script**: [`scripts/populate_scenario_from_mongo.py`](file:///Users/kdpfeiff/Projects/antigravity/simdemo/v2/scripts/populate_scenario_from_mongo.py)
* **MongoDB Instance**: `mongodb://localhost:27017` $\rightarrow$ Database: `odin` $\rightarrow$ Collection: `worldwide_equipment_guide` (**4,027 Equipment Documents**)
* **ODIN Catalog Query Matches (Red Sea, Taiwan Strait & South China Sea Scenarios)**:
  * **Red Sea Entities**:
    * **Entity 101 (`Blue-USS-Carney-DDG64`)**: Matched ODIN Document `Daring Class British Destroyer` (ID: `e73c0aada965f787d25b5e7f646e6218`).
    * **Entity 102 (`Blue-MV-Maersk-Detroit`)**: Matched ODIN Document `Dajiang Class Submarine Support Ship` (ID: `342a0b64e370ef68bbd703ebfc2cb271`).
    * **Entity 201 & 202 (`Red-LACM-Quds4`)**: Matched ODIN Document `3M-14 Kalibr Long-Range Cruise Missile` (ID: `78f02506cc5fb64138eef94b42541e9a`).
  * **Taiwan Strait Entities**:
    * **`Blue-Taipei-Radar` (101)**: Matched ODIN Document `1L119 Nebo-SVU Anti-Stealth Radar` (ID: `ecaf2218a0caf9651baf426145150f37`).
    * **`Blue-Patriot-Bat1` & `Blue-SkyBow-Bat2` (102, 103)**: Matched ODIN Document `50R6 Vityaz (S-350E) Air Defense Missile System` (ID: `a1be83e6c07352ec9e06dc4932f986df`).
    * **`Red-J20-Viper1` & `2` (201, 202)**: Matched ODIN Document `Eurofighter Typhoon EF-2000 Multirole Fighter Aircraft` (ID: `398dbe3f51d284b35f44beedcff7bd39`).
    * **`Red-Y20-Jammer` (203)**: Matched ODIN Document `A-50 (Mainstay) Airborne Early Warning Aircraft` (ID: `959b91ef93e87a6027da20d3a2ff9b0c`).
    * **`Red-Type055-DDG` (204)**: Matched ODIN Document `Type 052D Class (Luyang III-Class) Chinese Destroyer` (ID: `4468c6e679e1e03f61411de991d1985f`).
  * **South China Sea ASW Subsurface Entities**:
    * **`Blue-ArleighBurke-DDG` (101)**: Matched ODIN Document `Daring Class British Destroyer` (ID: `e73c0aada965f787d25b5e7f646e6218`).
    * **`Blue-P8A-Poseidon` (102)**: Matched ODIN Document `MA60H Chinese Maritime Patrol Aircraft` (ID: `00d0d35a49abf30bc4c0a79481fa7a8a`).
    * **`Blue-MH60R-Seahawk` (103)**: Matched ODIN Document `A129 Mangusta Anti-Submarine Helicopter` (ID: `9f115cd97d19387a3d9596d2152422bc`).
    * **`Red-Type093B-SSN` (201)**: PLAN Nuclear Attack Submarine (`EntityDomain.Subsurface` / `EntityKind.Submarine`), operating at $-120\text{ m}$ depth below the thermocline layer. Matched ODIN Document `Akula Class Submarine` (ID: `c583d5d9d44eee229baa4c87bc6ad7a4`).
    * **`Red-Type039C-SSK` (202)**: PLAN AIP Diesel-Electric Attack Submarine (`EntityDomain.Subsurface` / `EntityKind.Submarine`), operating at $-85\text{ m}$ depth. Matched ODIN Document `Akula Class Submarine` (ID: `c583d5d9d44eee229baa4c87bc6ad7a4`).
* **Zero Runtime Overhead**: The C# Core and Godot UI read directly from the enriched standalone JSON scenario files. MongoDB is queried during scenario authoring via `uv run --with pymongo python3 scripts/populate_scenario_from_mongo.py`.

---

## 5. Key Simulation Features & Mathematics

### A. Active Red Aggressor Profiles & Submarine Target Seeking
* **Land-Attack Cruise Missiles & Suicide Drones (`Red-LACM-Quds4`, `Red-UAV-Samad3`)**: Low-altitude sea-skimming cruise missiles and drones homing in on surface targets at Mach 0.8 ($220\text{ m/s}$) with terminal proximity detonation ($< 3.5\text{ km}$).
* **Subsurface Attack Submarines (`Red-Type093B-SSN`, `Red-Type039C-SSK`)**: Submerged attack submarines actively navigating toward **`Blue-ArleighBurke-DDG`** (Entity 101) at submerged creep speeds ($3\text{ m/s}$ to $4.5\text{ m/s}$) to enter YJ-18 Anti-Ship Cruise Missile and torpedo firing range.

### B. Autonomous Multi-Target Salvo Engagement & Domain-Specific Targeting Policy
* **Domain-Specific Target Filtering**: Submarines (`EntityKind.Submarine`) launch Sub-Launched Anti-Ship Cruise Missiles (`YJ18-SubSSM`) and Torpedoes **exclusively at Surface warships (`EntityDomain.Surface`)** or Subsurface targets (`EntityDomain.Subsurface`), ignoring airborne aviation assets (such as MH-60R helicopters or P-8A patrol planes).
* **Target Acquisition & Synchronized Engagement Radius**: As incoming hostile targets enter an asset's engagement ring (configured in C# `SimulationManager.cs` and Godot `MainSimulationNode.gd`), the weapon control system acquires each valid domain threat individually.
* **Concurrent Salvo Firing**: Evaluates all operational targets in parallel. If a hostile target is unassigned, USS *Carney* or *Arleigh Burke* launches dedicated interceptors at Mach 4 ($1400\text{ m/s}$) for each incoming threat.
* **Synchronized Guidance & Loopback Telemetry**: Both C# and Godot calculate dynamic target-steering vectors and transmit IEEE 1278.1 DIS Entity State PDUs over `127.0.0.1:3000` (IPv4 Loopback), guaranteeing zero packet loss on macOS/Linux.

### C. High-Precision Kinematics & Line-Segment Intercepts
To prevent fast Mach 3.5 interceptors from overshooting targets at high simulation speeds (1x to 20x), continuous line-segment intersection math is calculated every frame:

$$\text{Closest Point} = \text{SegmentClosestPoint}\left(\vec{P}_{\text{target}}, \vec{P}_{\text{prev}}, \vec{P}_{\text{curr}}\right)$$

$$\text{Detonate if } \left\|\vec{P}_{\text{curr}} - \vec{P}_{\text{target}}\right\| < 35\text{ px} \quad \text{or} \quad \left\|\text{Closest Point} - \vec{P}_{\text{target}}\right\| < 30\text{ px}$$

### D. METOC "Wet Radome" Heavy Rain Attenuation Demonstration
Atmospheric weather conditions and rain insertion loss dynamically attenuate both radar detection ranges and **SAM Engagement Radii**:

```math
R_{\text{eff}} = R_{\text{max}} \times f_{\text{METOC}} \quad \text{where} \quad f_{\text{METOC}} = \begin{cases} 
1.00 & \text{Clear } (75.0\text{ km SAM Envelope}) \\ 
0.85 & \text{Marine Fog } (63.8\text{ km SAM Envelope}) \\ 
0.55 & \text{Heavy Rain / "Wet Radome" } (41.3\text{ km SAM Envelope}) \\ 
0.35 & \text{Dense Storm } (26.3\text{ km SAM Envelope}) 
\end{cases}
```

* **The "Wet Radome" Effect**: Heavy rain forms a dielectric water film across the AN/SPY-1D phased-array radar faces, introducing severe insertion loss and phase distortion ($f_{\text{METOC}} = 0.55$).
* **Ocean ASW METOC Profiles (`config/weather_profiles.json`)**:
  * **`🌊 Strong Thermocline Layer`**: Thermocline layer at $-80\text{ m}$ depth. Hull sonar detection range drops to **$35\%$** due to refraction shadow zones. Dipping sonar below layer boosted to **$140\%$**.
  * **`🌬️ Rough Sea State 6`**: Sea State 6 ($15\text{ m/s}$ winds). Wenz ocean ambient noise floor collapses passive sonar detection range to **$40\%$**.
  * **`🎯 Deep Convergence Zone`**: Sound rays refocusing at $55\text{ km}$ CZ rings extend passive towed array sonar range by **$+60\%$**.
* **Tactical Impact on Defense**:
  * Under **`☀️ Clear`**, USS *Carney* acquires threats and launches SM-2 salvos far out at sea ($75\text{ km}$ boundary).
  * Under **`🌧️ Heavy Rain` ("Wet Radome")**, the effective SAM engagement radius collapses to **$41.3\text{ km}$**. Incoming Houthi cruise missiles and drones penetrate **$33.7\text{ km}$ deeper** before Aegis track acquisition initiates launch, demonstrating a clear, visually striking defense degradation demo!
  * Under **`🌩️ Storm`**, the engagement envelope collapses to **$26.3\text{ km}$** ($35\%$), allowing high-speed cruise missiles to reach terminal proximity ($< 3.5\text{ km}$) before interceptors detonate!

---

## 5. Godot 4 UI Controls & Interactive Features

```text
+-------------------------------------------------------------------------------------------------------+
| === RED SEA USS CARNEY (DDG-64) AIR & MISSILE DEFENSE ===                                             |
| Status: DIS LIVE FEED (7 PDUs) | State: PAUSED (READY) | METOC: MarineFog                             |
| Controls: [Left-Click] Select Entity | [Right-Click/Esc] Deselect | [T] Scenario | [M] Map Toggle      |
+-------------------------------------------------------------------------------------------------------+
| [ ▶️ Start Scenario / 🟢 RUNNING ] [ ⏸ Pause ] | Speed: [ ▼ 1x Real-Time ] | [ 🔄 Reset ]                |
| METOC: [ ▼ 🌫️ Marine Fog (85% Range) ] | Scenario: [ ▼ 🌊 Red Sea USS Carney Intercept ] | [ ⏩ Next (T) ] |
+-------------------------------------------------------------------------------------------------------+
```

### UI Controls & Network Telemetry Reference
* **DIS Telemetry Status (`Status: DIS LIVE FEED` vs `STANDALONE PREVIEW`)**:
  * Evaluated directly in `MainSimulationNode.gd`:
    ```gdscript
    var status = ("DIS LIVE FEED (" + str(pdu_count) + " PDUs)") if pdu_count > 0 else "STANDALONE PREVIEW"
    ```
  * When `pdu_count == 0` (no DIS packets received on UDP Port 3000), Godot displays **`STANDALONE PREVIEW`** and runs local standalone interpolation.
  * The moment C# .NET Core starts broadcasting DIS Entity State PDUs over UDP Port 3000, `pdu_count` increments, Godot disables standalone animation, and the status switches instantly to **`DIS LIVE FEED (<pdu_count> PDUs)`**.
  * **Strict Scenario Specification Preservation & Destruction Freeze**:
    * `parse_and_update_dis_entity()` preserves exact scenario JSON parameters (`weapon_max_range_m`, `radar_max_range_m`, `rcs_m2`, `kind_label`) initialized from the active scenario JSON file without overwriting them.
    * **DIS IEEE 1278.1 PDU Byte Offset Correction**: Corrected Entity Appearance PDU byte offset from 72 (which was reading Orientation Psi angle float bytes) to **Byte Offset 84** (`packet[84]` LSB / `packet[87]` MSB). Combined with C# `SpeedMetersPerSecond = 0.0` zeroing upon destruction, the instant any entity (including `Red-Y20-Jammer`) is destroyed in C#, Godot decodes the killed appearance state, halts position updates, and renders the `💥 KILLED` detonation marker.
* **Start / Running Toggle (`START` Command)**: The C# .NET Core engine initializes in a **`PAUSED (READY)`** state at $t = 0.0\text{ s}$ upon loading, broadcasting an initial DIS snapshot. Clicking **`▶️ Start Scenario`** in Godot transmits a UDP `START` command over Port 3002 to unpause C# and synchronize execution.
* **Speed Scale Drop-Down Selector & Hotkeys**: An interactive `OptionButton` drop-down menu allowing immediate speed switching:
  * `1x Real-Time` (`[1]`)
  * `2x Accelerated` (`[2]`)
  * `4x Accelerated` (`[4]`)
  * `8x Accelerated` (`[8]`)
  * `16x Fast Forward` (`[6]`)
  * `20x Max Speed` (`[0]`)
* **Smooth Cursor-Anchored Camera Navigation**:
  * **Expanded Strategic Zoom Bounds**: Zoom range expanded from `0.15` down to **`0.02`** (allowing a 7.5x wider strategic view to see the entire Red Sea, Bab-el-Mandeb Strait, and Taiwan Strait regional theaters) and up to **`12.0`** (for close-up unit inspection).
  * **Cursor-Anchored Zooming**: Mouse wheel scrolling (`Wheel Up` / `Wheel Down`) and Mac trackpad pinch-to-zoom (`InputEventMagnifyGesture`) anchor smoothly around the mouse pointer location rather than jumping from the screen center.
  * **Panning & Hotkeys**: Middle-click or Left-drag pan map, Arrow keys / `WASD` pan, `[+]` / `[-]` zoom, `[R]` reset camera view to default center.
  * **Constructive Simulation Motion Traces & Tactical Breadcrumbs (JSAF / OneSAF / AFSIM Style)**:
  * As entities navigate across the strategic map, `MilStd2525Renderer.gd` records a position history buffer (`position_history`, max 60 points).
  * Renders a smooth fading motion ribbon line and tactical breadcrumb node dots every 4 points, color-coded by force affiliation (**Blue**, **Red**, **Green Neutral**) or orange for in-flight missiles.
  * Toggleable live via HUD button **`[ 📍 Traces: ON / OFF ]`**.
* **Camera Preservation on Reset (`Shift-R`)**: Pressing `Shift-R` or clicking **Reset Scenario** resets the C# simulation loop and entity positions back to $t = 0.0\text{ s}$ while **preserving the user's active camera zoom level and pan coordinates**.
* **Interactive Godot-to-.NET UX Control Inputs**:
  * **Automated Incoming DIS Entity Scenario Detection**: The moment Godot receives initial DIS PDUs from C#, `parse_and_update_dis_entity()` inspects entity markings (`J20`, `Taipei Radar`, `SkyBow`, `Type055` vs `Carney`, `Maersk`, `Quds`). If C# is running Taiwan Strait while Godot was initialized on Red Sea, Godot **automatically switches its active scenario JSON, map bounds, playbox center, and HUD header** to match C# without requiring manual user switching!
  * **2-Way Automated Scenario Synchronization & Entity Cleanup (`LOAD_SCENARIO:<path>`)**: Selecting any scenario in Godot's **`Scenario: [ ▼ ]`** dropdown (or calling `switch_scenario()`) transmits `LOAD_SCENARIO:scenarios/<file>.json` via UDP Port 3002 to C#. Godot's `load_scenario_json()` explicitly purges all leftover renderers from previous scenarios (preventing lingering units like Red Sea Entity 205 `Red-Houthi-Coastal-Radar` from lingering on Taiwan Strait maps) and instantiates only active scenario entities in 100% lockstep with C#!
  * **METOC Weather & Boundary Layer Ducting Drop-Down (`WEATHER:<cond>`)**: Live switching between Clear, Marine Fog, Heavy Rain ("Wet Radome"), Dense Storm, **Moderate Evaporative Duct (+25% OTH Radar Range)**, and **Strong Evaporative Duct (+50% OTH Radar Range)** updates C# sensor equations in real time.
  * **Simulation Speed Drop-Down (`SPEED:<scale>`)**: Live 1x to 20x time acceleration synchronization between Godot UI and C# loop.
  * **Manual Target Engagement (`[E]` / `ENGAGE:<id>`)**: Select any hostile target and press `[E]` to command USS *Carney* to launch an SM-2 interceptor.
  * **Tactical Waypoint Repositioning (Right-Click / `WAYPOINT:<id>:<lat>:<lon>`)**: Select any platform and right-click on the map to re-route its destination coordinate in C#.
  * **Defensive Countermeasures (`[F]` / `FLARES`)**: Dispenses IR flares and active EW decoys across eligible entities in C#.

---

## 6. Project Code Structure

* [`config/weather_profiles.json`](file:///Users/kdpfeiff/Projects/antigravity/simdemo/v2/config/weather_profiles.json): JSON configuration file declaring METOC weather profiles, radar RF attenuation factors, Beer-Lambert EO/IR optical extinction coefficients, and acoustic sea-state loss parameters.
* [`src/Sensors/WeatherConfigManager.cs`](file:///Users/kdpfeiff/Projects/antigravity/simdemo/v2/src/Sensors/WeatherConfigManager.cs): C# METOC profile manager that loads `config/weather_profiles.json` at startup and evaluates dynamic sensor impacts.
* [`src/Sensors/SensorRangeCalculator.cs`](file:///Users/kdpfeiff/Projects/antigravity/simdemo/v2/src/Sensors/SensorRangeCalculator.cs): Evaluates atmospheric attenuation on radar, EO/IR thermal, and acoustic sensors using JSON configuration values.
* [`scenarios/red_sea_uss_carney_intercept.json`](file:///Users/kdpfeiff/Projects/antigravity/simdemo/v2/scenarios/red_sea_uss_carney_intercept.json): Scenario JSON specification.
* [`src/Core/SimulationManager.cs`](file:///Users/kdpfeiff/Projects/antigravity/simdemo/v2/src/Core/SimulationManager.cs): C# discrete time-stepped loop, sensor evaluation, and DIS broadcasting.
* [`src/Visualization/MainSimulationNode.gd`](file:///Users/kdpfeiff/Projects/antigravity/simdemo/v2/src/Visualization/MainSimulationNode.gd): Godot main spectator node, mouse click hit-testing, state management, and HUD updates.
* [`src/Visualization/MilStd2525Renderer.gd`](file:///Users/kdpfeiff/Projects/antigravity/simdemo/v2/src/Visualization/MilStd2525Renderer.gd): Custom MIL-STD-2525 symbol rendering, 3.0px Green (Detection) & Red (Engagement) threat rings, target reticles, and missile trail drawing.
* [`scenes/MainMap.tscn`](file:///Users/kdpfeiff/Projects/antigravity/simdemo/v2/scenes/MainMap.tscn): Main Godot 2D viewport and HUD Control layout.

---

## 7. How to Run the Scenario

### A. Run C# Constructive Engine Core
```bash
cd /Users/kdpfeiff/Projects/antigravity/simdemo/v2
dotnet run --project SimDemo.csproj scenarios/red_sea_uss_carney_intercept.json
```

### B. Launch Godot UI Visualizer
Open Godot 4 and run project, or execute headlessly via terminal:
```bash
/Applications/Godot.app/Contents/MacOS/Godot --path /Users/kdpfeiff/Projects/antigravity/simdemo/v2
```

> [!TIP]
> Press **`[T]`** in the Godot UI to cycle between **Red Sea USS Carney**, **Taiwan Strait Air Defense**, and **San Diego Air Defense** scenarios at any time.
