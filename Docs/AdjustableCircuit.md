# Adjustable circuit in Lesson 25

Open `Assets/Scenes/LabLesson25.unity` and enter Play Mode. The controller adds the series rheostat on the positive lead at startup. Both the saved scene and SceneBuilder use the same runtime setup. Keep the board children `SourcePositive` (a two-point local LineRenderer, source first) and `BatteryLabel`, and the lamp child `LampBulb` when editing the scene. Layer 30 is reserved temporarily for instrument previews.

The board tilts 16° toward the player around its front edge. Keep the slots, wires and fixed devices under `CircuitLayout`. Placement uses the board normal even for the sideways battery. K pivots on its left terminal and opens 38°. At zero rotation its blade lies across the right terminal.

- Click the game once to capture the mouse. Aim at a device and click briefly for an enlarged view. Close it with **Đóng** or Esc. Click the game again if the browser releases pointer lock.
- Hold the left mouse button for a quarter second to pick up equipment. Release over the intended slot or bare tabletop. K must be open for placement or replacement.
- Each source starts at its labelled preset. Use **E** or **Lắp nguồn này** to install one. Editing an unused source leaves the active circuit unchanged. Settings last for the current play session.
- Click the installed source or rheostat to adjust it while K is closed. Use the slider, step buttons, presets, or type a number and press Enter. The input accepts a comma or a point and rounds to one decimal place. The limits are 0–6 V and 0–48 Ω.
- Fit the ammeter and jumper in the two A slots in either order. Install the voltmeter across the lamp at V • ĐÈN. Close K with **E**. The inspection panel shows calculated circuit values. Each physical meter only responds when installed.

For a closed, complete circuit, `I = U / (12 + R)`, `U_lamp = 12 × I` and `U_rheostat = U − U_lamp`. The needle positions use unrounded values. For this lesson, simulated brightness is linear in current and reaches 100% at 0.50 A. The simulation assumes constant filament resistance.

| Source | Series resistance | Ammeter | Lamp voltage | Brightness |
| --- | --- | --- | --- | --- |
| 1.5 V | 0 Ω | 0.13 A | 1.5 V | 25% |
| 6 V | 0 Ω | 0.50 A | 6.0 V | 100% |
| 6 V | 12 Ω | 0.25 A | 3.0 V | 50% |
| 6 V | 48 Ω | 0.10 A | 1.2 V | 20% |

Run `Bai25.Tests` in EditMode for the circuit and board geometry checks. For manual verification, check the rows above, open K, and confirm that both readings return to zero and the light goes out. Inspect all seven device types. Check that inspecting a fitted device leaves its position, reading and connections intact.

To check dragging, walk up to the table and move the voltmeter from the back row down to the front edge, then release it over V • ĐÈN. Pick it up again and repeat from either side of the table. The entire instrument should stay above the board throughout the drag. Verify that the battery and jumper also stay visible and can be put down on the cleared tabletop to the right.
