# Lifeline Express

Language: **English** | [Türkçe (README_TR.md)](README_TR.md)

Years ago, a great disaster shattered the frontier roads, leaving five isolated towns—**Millhaven, Ironrock, Saltplain, Silkkeep, and Coalpeak**—slowly fading away without food, iron, or trade. Only one weathered steam locomotive still runs along the old rails: the **Lifeline Express**. Built in **Unity 6 (URP, C#)**, every core gameplay mechanic is powered by a custom-built data structure with zero built-in collections (`Stack`, `Queue`, `LinkedList`, `PriorityQueue`, `List.Sort`, `Array.Sort`, or LINQ) in gameplay logic.

- **Author:** Onur Karyağ (`23120954`)
- **Course:** DGDE307 — Game Development I
- **Design Document:** [GDD.md](GDD.md)

---

## How to Run
1. Open the project in **Unity 6** (`6000.6.5f1` or newer).
2. Open `Assets/Scenes/SampleScene.unity`.
3. Press **Play** and follow the live step-by-step HUD guide starting at **Millhaven**.
4. *(Optional)* To rebuild the 5-city branching world and 3D Kenney models from scratch: `Tools → Iron Caravan → Setup Sprint 6 Scene`.
5. To run all **42 EditMode unit tests**: `Window → General → Test Runner → EditMode → Run All`.

---

## Controls
| Key / Input | Action |
| :--- | :--- |
| **W / S** | Drive forward / reverse (reverse into detached wagons to recouple) |
| **1 / 2 / 3** | Buy & attach Cargo Wagon (`80 Gold · 10t`) / Passenger Wagon (`50 Gold · 4 seats`) / Armored Wagon (`120 Gold · +50 HP & Turret`) |
| **4 / 5** | Sell rear Cargo/Passenger wagon / remove mid-train Armored wagon |
| **X** | Detach rear wagons manually (`SplitAfter`) to shed weight during Salt Storms |
| **C** | Auto-Arrange train wagons in-place (`MergeSortLinkedList`) |
| **E / F** | Summon passengers to platform / Board & disembark passengers (`+30 Gold` each) |
| **Left Click** | Aim and fire Armored Wagon turret at Bandit horse-carts (`Physics.RaycastNonAlloc`) |
| **Hold Shift** | Time Compass — rewind up to 10 seconds (`500`-frame `RingBuffer`) |
| **M** | Open / close 5-City Visual Route Map (`Dijkstra + MinHeap` & `BFS`) |
| **P** | Open / close 5-City Market, Orders, Undo Sale `[U]`, and Auto-Load `[G]` |
| **K** | Open / close Dual Canyon Bridge Editor (`ArrayStack` Undo/Redo + `BFS`) |
| **H / Esc** | Open Controls Help / Navigate back (`UIScreenStack.Back`) |
| **Q / T** | Trigger Bandit Ambush / Salt Storm on demand for demo & testing |

---

## Architecture & Custom Data Structures

| Assembly / Folder | Purpose | Key Files |
| :--- | :--- | :--- |
| `Assets/_Project/Scripts/Collections/` | Pure C# custom data structures & sorting (`noEngineReferences: true`) | `ArrayStack`, `RingQueue`, `DoublyLinkedList`, `ObjectPool`, `RingBuffer`, `MinHeap`, `CustomSorts` |
| `Assets/_Project/Scripts/Simulation/` | Pure C# gameplay rules (`noEngineReferences: true`) | `TrainChain`, `PlatformQueue`, `TelegraphFeed`, `TrackGrid`, `TrackEditHistory`, `UIScreenStack`, `MarketBoard`, `RoutePlanner`, `EventScheduler` |
| `Assets/_Project/Scripts/Runtime/` | Thin Unity `MonoBehaviour` bridges & `ScriptableObject` assets | `LocomotiveController`, `StationController`, `BanditWaveController`, `TrackEditorController`, `SteppeTrackNetwork`, `WagonView`, `WagonDefinition`, `StationDefinition` |
| `Assets/_Project/Scripts/Editor/` | One-click 5-city world & Kenney 3D model scene builder | `SceneSetupHelper` |
| `Assets/_Project/Tests/EditMode/` | **42 EditMode unit tests** including static `BannedApiTests` | `ArrayStackTests`, `RingQueueTests`, `DoublyLinkedListTests`, `ObjectPoolTests`, `StationSimulationTests`, `TrackEditorTests`, `SortingAndMarketTests`, `Sprint6Tests`, `BannedApiTests` |

---

## Sprint Progress
| Sprint | Milestone | Status |
| :---: | :--- | :---: |
| 1 | Core skeleton: `ArrayStack`, `RingQueue`, locomotive movement | Done |
| 2 | Train chain: `DoublyLinkedList` (`AddLast`, `InsertAfter`, `Remove`, `SplitAfter`, `Concat`) | Done |
| 3 | Stations & pooling: `PlatformQueue` (lazy cancel), `ObjectPool`, `TelegraphFeed` (C# `event`) | Done |
| 4 | Canyon bridge editor: `IEditorCommand`, dual-stack Undo/Redo, `UIScreenStack`, `BFS` validation | Done |
| 5 | 5-city trade economy: `MarketBoard`, 4 custom sorts (`Insertion`, `Merge`, `HybridQuick`, `MergeSortLinkedList`) | Done |
| 6 | Branching 5-city world, Kenney 3D models, `RingBuffer` 10s Time Compass, `MinHeap` Dijkstra + EventScheduler, pooled Bandit combat, 42 unit tests | Done |
