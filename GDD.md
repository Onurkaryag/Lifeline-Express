# Lifeline Express — Game Design Document (GDD)

- **Author:** Onur Karyağ (`23120954`)
- **Course:** DGDE307 — Game Development I
- **Engine:** Unity 6 (`6000.6.5f1`, URP) · **Language:** C# · **Genre:** 3D Isometric Railway Trading & Survival

---

## 1. High Concept & Story
Years ago, a great disaster shattered the frontier roads, leaving five isolated towns—**Millhaven**, **Ironrock**, **Saltplain**, **Silkkeep**, and **Coalpeak**—slowly fading away without food, iron, or trade. Only one weathered steam locomotive still runs along the old iron rails: the **Lifeline Express**. As its captain, you assemble a modular train, carry passengers and scarce supplies, rebuild broken canyon bridges, outrun salt storms, and defend your caravan against steppe raiders to bring all five towns back to life.

Every gameplay mechanic runs on a custom pure-C# data structure built from scratch without built-in `Stack`, `Queue`, `LinkedList`, `PriorityQueue`, `List.Sort`, `Array.Sort`, or LINQ.

---

## 2. Core Loops
```
STATION (Board / Trade)  ->  ROUTE PLAN (Map)  ->  JOURNEY (Canyons / Storms / Bandits)  ->  EXPAND TRAIN  ->  NEXT CITY
```

| Phase | Player Actions | Underlying Data Structure |
| :--- | :--- | :--- |
| **Station** | Summon & board impatient passengers (`+30 Gold`), buy cheap local goods, accept & complete city orders (`+100 Gold`). | `RingQueue` (`PlatformQueue`, `TelegraphFeed`), `ObjectPool` (`ArrayStack`), `CustomSorts` (`MergeSort`, `InsertionSort`, `HybridQuickSort`) |
| **Route Planning** | Open the 5-city map `[M]`, inspect storm penalties, and switch tracks to the next destination. | `MinHeap` (`Dijkstra` with `TryUpdatePriority`), `RingQueue` (`BFS`) |
| **Journey** | Repair 2 canyon bridges `[K]`, detach heavy wagons to reach storm shelters `[X]`, shoot bandit carts with turret clicks, or rewind 10s `[Shift]`. | `ArrayStack` (dual-stack Undo/Redo), `DoublyLinkedList` (`SplitAfter` / `Concat`), `RingBuffer` (500-frame zero-GC rewind), `MinHeap` (`EventScheduler`) |
| **Caravan Growth** | Buy Cargo, Passenger, and Armored wagons; sort train order in-place `[C]`. | `DoublyLinkedList` (`AddLast`, `InsertAfter`, `Remove`), `MergeSortLinkedList` |

---

## 3. MVP (Controls & Core Mechanics)
- **Modular Train Physics:** Base locomotive speed decreases with each attached wagon (`Cargo -1`, `Passenger -1`, `Armored -2` m/s). Wagons follow along curved Bezier branching tracks at `4m` spacing.
- **5-City Economy:** Each city produces specific cheap goods and offers a `+100 Gold` revival order. Selling goods purchased at another city advances orders; accidental buys/sales can be undone with custom `ArrayStack` histories.
- **Passengers:** Each Passenger Wagon holds 4 guests. Guests wait on the platform for 20s; expired guests receive an `IsCancelled` lazy-deletion flag and are skipped in `O(1)` on dequeue.
- **Dual Canyon Bridges:** South (`Millhaven <-> Ironrock`) and North (`Ironrock <-> Coalpeak`) canyons stop the train until the player lays a continuous track validated by `BFS` (`RingQueue`), with full `O(1)` Undo/Redo (`ArrayStack`).
- **Hazards & Rewind:**
  - **Bandit Ambushes:** Pooled horse-drawn carts attack from both flanks. Players with Armored Wagons click carts to fire (`Physics.RaycastNonAlloc`) for `+25 Gold` each, or hold `[Shift]` to rewind 10s (`RingBuffer`).
  - **Salt Storms:** Require `>= 27 m/s` to push through; heavy trains detach rear wagons `[X]`, reach the 3D Storm Shelter ahead, and reverse `[S]` to recouple (`Concat`).

---

## 4. Win / Lose Conditions
- **Win Condition:** Complete the trade orders of all **5 cities** (`Millhaven`, `Ironrock`, `Saltplain`, `Silkkeep`, `Coalpeak`) to revive the entire steppe.
- **Lose Condition:** During bandit ambushes, the train takes damage on its HP bar (`100 Base + 50 per Armored Wagon`). If HP reaches `0`, the player loses the engagement and can either **Retry from Previous City** safely or **Restart Game** from scratch.

---

## 5. Visual & Auditory Style
- **Visual Style:** Low-poly stylized 3D world built with **Kenney** 3D assets (`Train`, `Fantasy Town`, `Castle`, `Nature` kits) in Unity 6 URP, viewed from a high isometric camera (`46°`, auto-zooming higher during combat for clear visibility). Each city has distinct architecture (windmills, stone fortress, salt camp, domed caravanserai, coal silos) and 3D signboards.
- **Auditory Style:** Sound effects and background music were intentionally kept out of scope for this semester to prioritize custom data structures, simulation architecture, and zero-GC performance.

---

## 6. Out of Box (Out of Scope)
- Online multiplayer / networking
- Procedural infinite world generation
- Realistic derailment physics simulations
- Voice acting, cinematics, and full audio mixing
- Cloud saves and mobile/console ports

---

## 7. Technical Debt & Future Improvements
1. **Immediate-mode UI (`OnGUI`):** Menus, HUD cards, and the visual map currently use `OnGUI` for rapid iteration. Migrating to **Unity UI Toolkit** or modular **uGUI Canvas** views would improve maintainability and resolution scaling.
2. **UI Controller Size:** `TrackEditorController.cs` currently coordinates multiple screens (Title, Map, Market, Bridge Editor, HUD) in one class and should be split into dedicated per-screen view controllers.
3. **Audio & VFX Polish:** Adding steam whistles, rail clatter, cannon SFX, and particle effects is planned for post-semester polish.
