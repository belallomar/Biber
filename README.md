![Biber_Real_Bike_Image](Project%20Images/6.jpeg)
# BIBER — The Bike's Brain (Autonomous Micro-Mobility & Hive-Mind Fleet Simulation)

**BIBER** is a full-stack autonomous electric bicycle and smart-fleet ecosystem combining a **Unity 3D urban digital twin**, **A\* / NavMesh pathfinding**, **YOLOv9 monocular vision**, **360° side-impact LiDAR safety interlocks**, and a **centralized Hive-Mind fleet dispatch & predictive station-rebalancing engine**, paired with a companion rider mobile application and a dedicated **2D Hive-Mind Fleet & RL Demand Simulation** ([`belallomar/hive-mind-bike-sim-2d`](https://github.com/belallomar/hive-mind-bike-sim-2d)).

---

## Table of Contents

1. [System Overview](#1-system-overview)
2. [End-to-End Architecture](#2-end-to-end-architecture)
3. [Real-World Map to Unity 3D Environment Pipeline](#3-real-world-map-to-unity-3d-environment-pipeline)
4. [Autonomous Bike Control, Kinematics & Navigation (Unity C#)](#4-autonomous-bike-control-kinematics--navigation-unity-c)
5. [Perception & Active Safety Layer (YOLOv9 + LiDAR)](#5-perception--active-safety-layer-yolov9--lidar)
6. [The Hive Mind: Multi-Bike Dispatch, Battery Relay & Predictive Rebalancing](#6-the-hive-mind-multi-bike-dispatch-battery-relay--predictive-rebalancing)
7. [Simulation Walkthrough (Demo Reference)](#7-simulation-walkthrough-demo-reference)
8. [Repository Structure & Companion 2D Hive-Mind Simulation](#8-repository-structure--companion-2d-hive-mind-simulation)
9. [Setup, Installation & Execution](#9-setup-installation--execution)
10. [Known Limitations & Hardware Calibration Notes](#10-known-limitations--hardware-calibration-notes)
11. [For More Knowledge](#11-for-more-knowledge)

---

## 1. System Overview

Traditional dockless and station-based bike-sharing systems suffer from three core bottlenecks: riders must walk to fixed docks, bikes cluster unevenly in low-demand zones, and vehicles lack autonomous repositioning or active collision avoidance.

**BIBER** solves this by turning every bicycle into an autonomous, self-balancing, sensor-equipped agent coordinated by a fleet-wide **Hive Mind**:

- **Companion Rider App:** A mobile application (built by the mobile team) allowing users to summon an autonomous bike directly to their GPS coordinates and set a destination.
- **Unity 3D Urban Simulation:** A realistic digital twin constructed from real Google Maps road networks where multiple autonomous bikes pick up riders, navigate dynamic traffic, avoid obstacles, monitor battery state, and rebalance across docking/charging stations.
- **Companion 2D Hive-Mind & RL Demand Simulation ([`belallomar/hive-mind-bike-sim-2d`](https://github.com/belallomar/hive-mind-bike-sim-2d)):** A fast, self-contained 2D hive-mind fleet and reinforcement-learning demand-forecasting testbed built on the city map grid (`197×248` cells) with 3 stations, 15 bikes (5 per station), and 60 citizens—simulating full days (`06:00–24:00`, requests `06:00–20:00`) in ~60 real seconds while learning hourly station demand patterns via tabular Q-learning.
- **Hybrid Perception & Safety:** Combines **YOLOv9** forward camera object detection and distance estimation with a **side-facing LiDAR** early-warning and emergency-braking envelope (30 m detection / 10 m high-speed emergency stop).
- **Hive-Mind Fleet Orchestration:** Dynamically assigns the optimal bike to incoming requests, executes mid-trip **battery-relay handoffs** if a bike cannot safely finish a route, chains back-to-back rides without unnecessary station returns, and proactively routes idle bikes to stations predicted to experience upcoming demand surges.

---

## 2. End-to-End Architecture

```text
+-----------------------+        Ride Request (Origin, Dest)       +---------------------------------------+
|  Companion Rider App  | ---------------------------------------> |         BIBER Hive-Mind Engine        |
|  (User GPS & Booking) | <--------------------------------------- |  - Nearest Available Bike Selection   |
+-----------------------+        ETA, Live Tracking & Relay        |  - Battery & Danger-Zone Feasibility  |
                                                                   |  - Mid-Trip Relay Handover Dispatch   |
                                                                   |  - RL Demand Forecast & Rebalancing   |
                                                                   +-------------------+-------------------+
                                                                                       |
                                       +-------------------------------+---------------+-------------------------------+
                                       |                                                                               |
                         Target Waypoints & Mission State                                              2D Fast Fleet & RL Testbed
                                       v                                                                               v
+------------------------------------------------------------------------+   +-------------------------------------------------------+
|                    UNITY 3D AUTONOMOUS BIKE AGENT                      |   |      2D HIVE-MIND SIMULATION (hive-mind-bike-sim-2d)  |
|                                                                        |   |                                                       |
|  +---------------------------+ +------------------+ +---------------+  |   |  - 3 Stations, 15 Bikes, 60 Citizens (06:00–24:00)  |
|  | Navigation & Pathfinding  | | Perception &     | | Kinematics &  |  |   |  - Cached 8-Neighbor A* on 197x248 City Grid        |
|  | - Segmented Google Maps   | | Safety Layer     | | Telemetry     |  |   |  - Deadhead Battery, Patience & Out-of-Map Rules    |
|  | - A* / NavMesh Routing    | | - YOLOv9 Dist.   | | - Self-Bal.   |  |   |  - Tabular Q-Learning Demand Model + CSV/Telemetry  |
|  | - Obstacle Detours         | | - Side LiDAR     | | - Steering/HUD|  |   +-------------------------------------------------------+
|  +---------------------------+ +------------------+ +---------------+  |
+------------------------------------------------------------------------+
```

---

## 3. Real-World Map to Unity 3D Environment Pipeline

Instead of hand-modeling fictional streets, the simulation environment is generated directly from real-world cartography:

1. **Map Capture:** High-resolution top-down road maps are extracted from **Google Maps** covering the target operating district.
2. **Color-Based Image Segmentation:** The raw map image is segmented by pixel color masks to separate distinct urban classes:
  - **Roads / Asphalt** (drivable lanes)
  - **Pavements / Sidewalks** (pedestrian zones and pickup curbs)
  - **Buildings / Static Structures** (non-traversable obstacles)
3. **3D Mesh & Scene Reconstruction in Unity:** Each segmented color layer is imported into Unity and converted into distinct 3D world objects (`Road`, `Pavement`, `Building` prefabs and colliders) with calibrated world dimensions (`247 x 196` world units in the active test sector).
4. **NavMesh Baking & Layer Masking:**
  - Drivable road surfaces are baked into Unity's **Navigation Mesh (NavMesh)** so autonomous agents compute shortest-distance paths strictly along valid street topology.
  - Buildings, parked/moving vehicles, and restricted zones are assigned to dedicated `Obstacle` layers (`obstacleMask` / `obstacleLayer`) for raycasting and dynamic avoidance.

---

## 4. Autonomous Bike Control, Kinematics & Navigation (Unity C#)
![Biber_simulation on unity](Project%20Images/unity_biber_image)
Because physical self-balancing control hardware (flywheel / steering-torque stabilization) is abstracted at the simulation layer, the Unity bike prefab is configured as a **self-stabilized autonomous vehicle** driven by modular C# controllers.

### Core Unity Scripts

| Script | Role & Responsibilities |
| :--- | :--- |
| **`Bike.cs`** | Primary state machine for autonomous rider pickup, mounting, navigation, dynamic obstacle avoidance, and destination dismount. Drives toward the rider (`stopDistanceFromHuman`), triggers `HumanController.StartWalkingToBike()`, waits for `NotifyHumanMounted()`, navigates to `finalTarget`, and dismounts the rider upon arrival (`dismountThreshold`). |
| **`BikeController.cs`** | Manages energy consumption (`currentBattery`, `maxBattery`, `consumptionPerUnit`), validates route feasibility (`HasBatteryToReach`), handles battery depletion events (`OnBatteryDepleted`), evaluates station utility scores (`DecideBestStation`), and renders live HUD telemetry (`OnGUI`). |
| **`BikeBrain.cs`** | Autonomous idle-state decision loop (`AutoDecisionLoop`). Evaluates station demand and battery cost every 5 seconds whenever a human rider is not mounted (`!bike.ishumanMounted`), dispatching the bike to the highest-reward station. |
| **`Station.cs`** | Represents physical charging/docking hubs (`st1`, `st2`, `st3`, etc.) with dynamic demand values (`demand`) used by the fleet rebalancing logic. |
| **`BikeVisionSystem.cs`** | Forward camera obstacle detector casting rays along `visionCamera.transform.forward` to detect `Car`-tagged obstacles within `detectionDistance` and trigger emergency stops. |
| **`BikeSteeringAnimator.cs`** | Reads local lateral velocity (`transform.InverseTransformDirection(agent.velocity).x`) and smoothly interpolates (`Lerp` / `Slerp`) the front fork and handlebar assembly (`frontCycle`) during left, right, and straight trajectories. |
| **`MiniMapTracker.cs`** | Projects 3D world coordinates (`bike.position` and `agent.path.corners`) onto a 2D UI minimap (`RawImage`), rendering the bike's live icon and active A\* route segments in real time. |
| **`BikeFollower.cs`** | Lightweight direct-pursuit and forward-raycast obstacle-stop controller for secondary/follower agent testing. |

### A* Shortest-Path & Dynamic Obstacle Rerouting

- **Global Pathfinding (`A*`):** Unity's `NavMeshAgent` computes the shortest traversable path across the segmented road graph from the bike's current coordinates to the rider pickup point, destination, or target station.
- **Local Avoidance (`RerouteAround`):** While moving, `Bike.cs` continuously casts forward rays (`obstacleCheckDistance`). When a vehicle or obstacle blocks the lane, the bike computes perpendicular left and right detour vectors via `Vector3.Cross(toTarget, Vector3.up)`, selects the detour closer to the target, maneuvers around the obstacle, and automatically resumes the primary `A*` route once the forward ray clears.

---

## 5. Perception & Active Safety Layer (YOLOv9 + LiDAR)

### 5.1 Monocular Vision & Distance Estimation (`YOLOv9`)

To perceive traffic without relying purely on simulation ground-truth colliders, BIBER integrates an **Ultralytics YOLOv9** perception pipeline (`detect_distance.py` & `segment_line_follow.py`):

- **Object Detection & Classification:** Identifies road participants in real time (`Person`, `Car`, `Motorcycle`, `Bus`, `Truck`).
- **Monocular Focal-Length Distance Estimation:** Estimates the physical distance $D$ (in cm) to detected vehicles from bounding-box pixel width $W_{\text{px}}$, known class reference width $W_{\text{real}}$, and calibrated camera focal length $f$:
  $$D = \frac{f \times W_{\text{real}}}{W_{\text{px}}}$$
- **Priority Threat Filtering:** Sorts active detections by proximity and tracks the **3 closest vehicles** ahead to feed braking and lane-change decisions.
- **Codebase Enhancements Applied:**
  - Fixed OpenCV GUI crashes caused by `opencv-python-headless` vs. `opencv-python` conflicts and removed blocking `matplotlib` loops.
  - Added `None` guards on `result.masks` in `yolov9c-seg` inference so empty frames never raise `TypeError`.
  - Migrated the companion RL prototype (`rl_navigation_env.py`) from deprecated `gym` to `gymnasium` (`(obs, info)` reset and 5-tuple step API) for full compatibility with `stable-baselines3` PPO.

### 5.2 Lateral LiDAR Collision Envelope (Physical Hardware Specification)

In physical deployment, the bicycle carries a **side-scanning LiDAR** alongside the forward RGB camera to protect against cross-traffic and blind-spot merges:

1. **Early Detection Zone (`30 meters`):** When the lateral LiDAR detects an object or vehicle approaching from the side within **30 m**, the system flags a lateral threat, tracks its closing velocity, and prepares evasive/braking readiness.
2. **Critical Emergency-Stop Zone (`10 meters` + Closing Speed Threshold):** If the approaching object closes within **10 m** above a critical relative velocity threshold, the safety interlock overrides navigation and executes an **immediate emergency stop** (`StopMoving()`) to prevent a side-impact collision.

---

## 6. The Hive Mind: Multi-Bike Dispatch, Battery Relay & Predictive Rebalancing
![Hive_Mind_Image](Project%20Images/hive_mind_training)
[biber_readme_with_2d_hive_mind_simulation.md](https://github.com/user-attachments/files/36300964/biber_readme_with_2d_hive_mind_simulation.md)
BIBER is designed to scale from a single autonomous vehicle to a **multi-bike, multi-station urban swarm ("Hive Mind")** governed by four operational rules:

### 1. Optimal Fleet Dispatch
When a user requests a ride through the mobile app, the Hive Mind queries all available bikes across stations and active idle routes, dispatching the closest bike with sufficient battery reserves to complete both the pickup leg and the rider's trip.

### 2. Continuous In-Ride Health, Battery & Danger-Zone Monitoring
Once the rider mounts the bike, the onboard controller continuously evaluates three live constraints:
- **Remaining Battery (`currentBattery`)** vs. energy required to reach the destination plus a safety reserve to reach the nearest charging station.
- **Distance to Closest Station** for emergency recovery/charging.
- **Distance to Closest Danger Zone** (restricted roads, high-congestion corridors, or low-battery dead zones the bike must not enter).

### 3. Worst-Case Scenario: Autonomous Mid-Trip Relay Handoff
If the bike detects mid-trip that its remaining battery cannot safely reach the rider's target destination (or would strand it inside a danger zone):
1. The active bike immediately alerts the Hive Mind.
2. The Hive Mind dispatches a **second high-battery backup bike** to intercept the route.
3. The original bike safely hands off the rider and returns to the nearest charging station, ensuring the rider reaches their destination without interruption.

### 4. Request Chaining, RL Demand Learning & Predictive Station Rebalancing
When a bike completes a drop-off and still holds healthy battery reserves:
- **Back-to-Back Request Chaining:** If a new ride request enters the system, the Hive Mind compares the active bike's distance against idle bikes at stations. If the active bike is closer, it immediately accepts and fulfills the second request without wasting energy returning to a dock.
- **Predictive Demand Rebalancing:** If no immediate ride request is pending, the bike does **not** blindly return to its origin station or the nearest station. Instead, it evaluates station demand forecasts (`Station.demand`, 2-hour lookahead forecasts, and hourly demand patterns):
  1. **Primary Target:** Routes to the station predicted to have high demand in the coming hours **if** that station currently lacks enough bikes to cover the forecasted demand.
  2. **Secondary Target:** If the highest-demand station already has sufficient bike supply, it evaluates and routes to the **next highest-need station**.
  3. **Cost-Saving Fallback:** If all stations have adequate supply to meet upcoming demand, the bike routes to the **closest station** to minimize battery consumption and operational wear.

In `BikeController.cs`, station selection balances station demand and travel energy cost via the reward function:

$$\text{Reward}(s) = 0.4 \cdot \text{Demand}(s) + 0.6 \cdot \left(1 - \frac{\text{EnergyUsage}(s)}{\text{MaxBattery}}\right)$$

### 5. Companion 2D Hive-Mind & RL Demand Model ([`belallomar/hive-mind-bike-sim-2d`](https://github.com/belallomar/hive-mind-bike-sim-2d))

To stress-test multi-bike dispatch, rider patience, deadhead battery consumption, out-of-map boundary routing, and multi-day demand learning at high speed, the companion repository [`belallomar/hive-mind-bike-sim-2d`](https://github.com/belallomar/hive-mind-bike-sim-2d) implements a **2D Hive-Mind simulation** with a dedicated **RL demand-prediction model**:

- **World, Fleet & Day Cycle:** Uses the city grid (`197×248` cells) with 3 stations (`S1 West`, `S2 Central`, `S3 East`), 15 bikes (5 per station initially), and 60 citizens. Each simulated day runs `06:00–24:00` in ~60 real seconds, with ride requests generated between `06:00` and `20:00` (morning rush around `S1`, quiet midday around `S3`, and afternoon peak around `16:00–17:00`).
- **Centralized Hive-Mind & Routing Rules:** Bikes make no independent decisions; the central Hive Mind computes cached 8-neighbor `A*` paths, drains battery only during autonomous travel (zero drain while a rider pedals), routes out-of-map trips to a boundary cell while notifying the nearest station, models rider patience (`ETA + 2 min` margin plus random extra wait), and prevents all bikes from piling onto a single station.
- **Tabular Q-Learning Demand Forecaster:** Learns hourly station demand buckets using negative absolute error rewards across pretraining epochs and online hourly updates, feeding a 120-minute lookahead forecast into the Hive Mind's dispatch and rebalancing decisions (achieving `99.96%` service—`5,182 / 5,184` requests served—and `1.222` average online MAE across a verified 30-day training run in [`hive-mind-bike-sim-2d`](https://github.com/belallomar/hive-mind-bike-sim-2d)).

---

## 7. Simulation Walkthrough (Demo Reference)
In the recorded Unity simulation ('Last_trial.mp4'):
1. **00:00 – 00:04 (Autonomous Pickup):** The bike starts at its initial spawn point with `Battery: 100.00`, computes an `A*` path along the segmented Google Maps street grid (visualized on the bottom-left minimap), and stops beside the waiting pedestrian. The pedestrian walks to the bike and mounts (`Human is now mounted. Bike will start moving.`).
2. **00:05 – 00:22 (Urban Navigation & Telemetry):** The mounted bike navigates intersections and turns using `NavMeshAgent` while `BikeSteeringAnimator` turns the front handlebars and `BikeController` tracks real-time battery drain and station demands (`st1`, `st2`, `st3`).
3. **00:23 – 00:26 (Dynamic Car Avoidance):** A red sedan and silver car cross the bike's path ahead. The forward obstacle detector triggers `Rerouting around obstacle`, steering smoothly around the vehicles before logging `Path is now clear, returning to final target`.
4. **00:27 – 00:34 (Arrival & Dismount):** The bike reaches the destination curb, dismounts the rider (`Human dismounted at target`), and restores rider control.
5. **00:35 – 01:15 (Autonomous Station Rebalancing):** With no rider mounted, `BikeBrain` evaluates station demand scores (`Heading to st2 with reward 0.89`), plots a new path on the minimap, navigates around passing traffic, and autonomously relocates to station `st2`.

---

## 8. Repository Structure & Companion 2D Hive-Mind Simulation

```text
BIBER/
├── UnityProject/
│   └── Assets/
│       └── Scripts/
│           ├── Bike.cs                    # Core pickup, mount, A* navigation, detour & dismount logic
│           ├── BikeBrain.cs               # Autonomous idle station-selection loop
│           ├── BikeController.cs          # Battery drain, feasibility checks, station reward scoring & HUD
│           ├── BikeFollower.cs            # Direct-pursuit & forward raycast stop helper
│           ├── BikeSteeringAnimator.cs    # Handlebar/front-wheel steering animation from velocity
│           ├── BikeVisionSystem.cs        # Forward camera Car-tag detection & emergency stop
│           ├── MiniMapTracker.cs          # Real-time 2D minimap position & path renderer
│           ├── Station.cs                 # Station demand state & dynamic updates
│           └── Readme.cs                  # Unity ScriptableObject documentation asset
├── Vision_RL/
│   ├── detect_distance.py                 # YOLOv9 real-time detection + monocular distance estimation
│   ├── segment_line_follow.py             # YOLOv9c-seg mask overlay + Canny contour line steering
│   ├── rl_navigation_env.py               # Gymnasium + Stable-Baselines3 PPO obstacle-avoidance env
│   ├── yolov9_navigation.ipynb            # Cleaned Jupyter Notebook for vision & RL experiments
│   └── requirements.txt                   # Python dependencies
├── Media/
│   └── Last_trial.mp4                     # Unity simulation walkthrough recording
├── .gitignore
└── README.md
```

- **Companion 2D Hive-Mind & RL Simulation Repository:** [`https://github.com/belallomar/hive-mind-bike-sim-2d`](https://github.com/belallomar/hive-mind-bike-sim-2d) — contains the standalone 2D hive-mind fleet simulation, tabular Q-learning demand model, interactive/headless runners, visual captures, and 30-day training exports.

---

## 9. Setup, Installation & Execution

### A. Unity Simulation Setup
1. Open the project in **Unity 6 (`6000.0.44f1` or compatible)** with the **AI Navigation (`com.unity.ai.navigation`)** package installed.
2. Open the main segmented city scene and verify that:
  - Road meshes are baked into the **NavMesh**.
  - Buildings, cars, and danger zones are assigned to the **`Obstacles`** layer (`obstacleMask`).
  - Station GameObjects (`st1`, `st2`, `st3`) have `Station.cs` attached and are linked in `BikeController.allStations`.
3. Press **Play** in the Unity Editor to run the autonomous pickup, dynamic car rerouting, dismount, and station-rebalancing loop.

### B. Companion 2D Hive-Mind & RL Demand Simulation
For fast multi-day fleet experiments and RL demand-forecasting runs (`15` bikes, `60` citizens, `3` stations, `06:00–24:00` in ~60s), see [`belallomar/hive-mind-bike-sim-2d`](https://github.com/belallomar/hive-mind-bike-sim-2d).

### C. Python Vision & RL Setup
Use standard `opencv-python` (not `opencv-python-headless`) so `cv2.imshow` windows render properly:

```powershell
python -m venv .venv
.venv\Scripts\activate
pip uninstall -y opencv-python-headless
pip install -r Vision_RL/requirements.txt
```

Run any perception or RL module (press **`q`** to close the OpenCV display window):

```powershell
# 1. Real-time YOLOv9 object detection & monocular distance estimation
python Vision_RL/detect_distance.py

# 2. YOLOv9 instance segmentation & Canny contour steering
python Vision_RL/segment_line_follow.py

# 3. Train PPO navigation agent in Gymnasium
python Vision_RL/rl_navigation_env.py
```

---

## 10. Known Limitations & Hardware Calibration Notes

- **Camera Focal Length Calibration:** `FOCAL_LENGTH = 700` and `CLASS_WIDTHS` in `detect_distance.py` are nominal defaults; calibrate `FOCAL_LENGTH` using a target at a known distance ($f = \frac{W_{\text{px}} \times D}{W_{\text{real}}}$) for exact physical centimeter readings.
- **Simulated vs. Physical Actuators:** The Unity simulation models self-balancing stability and lateral LiDAR thresholds at the behavioral/navigational layer; deploying onto physical hardware requires pairing `BikeController` commands with low-level IMU balance control and hardware LiDAR CAN/UART drivers.
- **Demand Forecasting Integration:** In the 3D `Station.cs` prototype, demand fluctuations are modeled as lightweight test values (`[0, 5]`, clamped via `Mathf.Clamp01` in `Update()`), while multi-day hourly demand learning and 2-hour station forecasts have been prototyped in the 2D Hive-Mind simulation ([`belallomar/hive-mind-bike-sim-2d`](https://github.com/belallomar/hive-mind-bike-sim-2d)) and await full integration into the 3D fleet controller.

---

## 11. For More Knowledge
you can read our paper on the subject at ([article](https://jocc.journals.ekb.eg/article_521598.html))
