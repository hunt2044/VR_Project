# Lesson 25 · Measuring Current and Voltage

A Unity lab for Grade 8 Natural Science (Kết nối tri thức). Students use a prewired circuit board, interchangeable batteries, and virtual meters to investigate a single-lamp circuit. The prototype uses Vietnamese prompts and meter readings and targets WebGL with keyboard and mouse.

## Run the lab

1. Use Unity **6000.6.4f1**. Add **Web Build Support** in Unity Hub if you plan to build for the browser.
2. From the project root, run `git lfs install` once per clone and `git lfs pull` to fetch binary assets.
3. Open [LabLesson25.unity](Assets/Scenes/LabLesson25.unity) and enter Play Mode.
4. Click the Game view to lock the cursor. Use **WASD** to move, the **mouse** to look, and **Shift** to sprint. Press **Esc** to release the cursor.

## Use the circuit board

Aim at a battery or switch K and press **E** to use it. To place a meter or jumper wire, aim at the object, hold the left mouse button, aim at the slot, and release. Open K before changing the battery or moving equipment.

- To measure **current**, open K and select a battery. Put the ammeter in **A (1)** or **A (2)** and bridge the other slot with a jumper wire. Close K to read the current. Open K and swap the ammeter and jumper to measure at the other position.
- To measure **lamp voltage**, open K, bridge both A slots with jumper wires, and place the voltmeter in **V • ĐÈN**. Close K to read the voltage.

| Battery | Expected current at either A slot with K closed |
| --- | --- |
| 1,5 V | 0,13 A |
| 3 V | 0,25 A |
| 6 V | 0,50 A |

The current model uses an ideal 12 Ω lamp. The prototype checks for the wrong slot, an occupied slot, and attempts to move equipment with K closed. Separate source-voltage measurement with K open, polarity validation, recording and reviewing Tables 25.1 and 25.2, and Meta Quest support are planned.

## Project layout

| Path | Contents |
| --- | --- |
| [Assets/Scripts/Lab](Assets/Scripts/Lab) | Circuit math, bench state, batteries, lamp, and meter readouts |
| [Assets/Scripts/Interaction](Assets/Scripts/Interaction) | Equipment interaction and placement |
| [Assets/Scripts/Player](Assets/Scripts/Player) and [Assets/Scripts/UI](Assets/Scripts/UI) | Movement, mouse look, prompts, and diagnostics |
| [Assets/Scenes](Assets/Scenes) | Lab scene, baked lighting, and sample scene |
| [Assets/Editor](Assets/Editor) | Scene generation, lighting tools, and WebGL build commands |
| [Assets/Tests](Assets/Tests) | EditMode tests for circuit calculations |
| [Packages](Packages) and [ProjectSettings](ProjectSettings) | Package versions, Unity version, and player settings |

## Test and build

- In Unity, open **Window > General > Test Runner**, select **EditMode**, and run `Bai25.Tests`. The two existing tests cover the 1,5 V rounding case and the 6 V scale limit.
- Choose **Tools > Build WebGL (Builds/WebGL)** to apply the WebGL settings and generate the player. This command replaces the previous output in `Builds/WebGL`. Serve that directory over HTTP to try the build in a browser. Click the game canvas to lock the cursor.

See [AGENTS.md](AGENTS.md) for contributor responsibilities and the full acceptance checklist.
