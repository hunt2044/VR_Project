# Agent and contributor guide

## Project scope

This Unity project teaches Lesson 25 from Grade 8 Natural Science (Kết nối tri thức). Students use a board with built-in connections to measure current and voltage in a circuit with one lamp. The primary demo targets WebGL with keyboard and mouse. The planned Meta Quest version uses controllers and shares the experiment and report logic.

Keep student-facing text in Vietnamese, including prompts, errors, meter labels, and report controls. Use English for code identifiers, contributor documentation, and Git commit subjects. Preserve Vietnamese decimal separators in student-facing readings.

## Editor setup and entry points

- Use Unity 6.6 (`6000.6.7f1`) and add Web Build Support for WebGL work. Check `ProjectSettings/ProjectVersion.txt`, `Packages/manifest.json`, `Packages/packages-lock.json`, and `git status --short` before changing versions, packages, or build settings. The current stack uses URP, Input System, uGUI with TextMesh Pro (`NotoSans-Regular SDF` global fallback), and Unity Test Framework.
- Run `git lfs install` once per clone and `git lfs pull` if binary assets have not been hydrated.
- Open `Assets/Scenes/LabLesson25.unity` and enter Play Mode. This is the enabled scene in `ProjectSettings/EditorBuildSettings.asset`. Use the checked-in scene for normal development. `Assets/Scenes/SampleScene.unity` is the template scene.
- In the prototype, click the Game view or Web canvas to lock the cursor, use the mouse to look, use WASD to move, and use Shift to sprint. Aim at the battery, switch, or blackboard and press E to use it. Hold and release the left mouse button to move a holdable object. Esc releases the cursor. F3 toggles the statistics panel and F4 cycles quality levels.
- Select a battery explicitly before checking readings. The checked-in scene shows a battery at the slot, while the active battery field is initialized by interaction at runtime.

## Repository map and runtime flow

| Path | Responsibility |
| --- | --- |
| `Assets/Scripts/Lab/` | `CircuitMath`, `Lesson25Simulation`, `LessonContracts`, `LessonPresets`, `LessonScoring` provide pure C# calculations, 8-stage flow, fault presets, quiz, and scoring. `LabBenchController`, `AdjustableBoard`, `BatteryItem`, and `MeterNeedle3D` drive the 3D bench. |
| `Assets/Scripts/Interaction/` | `PlayerInteractor` raycasts from the camera and handles hover, use (`E`), polarity flip (`R`), hold, release, and device-type snapping. `InteractableObject` carries device metadata, return pose, polarity, and highlight behavior. |
| `Assets/Scripts/Player/` | `FirstPersonController` handles keyboard movement, mouse look, and cursor locking (`Tab` / `Esc`). |
| `Assets/Scripts/UI/` | `LessonHUDController`, `LessonModals`, `LessonReportTables`, `ChalkboardStyle` render the chalkboard HUD, reading input, tables, and popups. `CrosshairHUD`, `DeviceInspector`, and `FpsCounterHUD` handle prompts, inspection, and diagnostics (`F3`/`F4`). |
| `Assets/Scripts/Visuals/` & `Assets/Scripts/Audio/` | `LabVisualEffects` renders lamp halo, slot pads, 3D guide arrow, error flash, and punch scale. `LabAudioFeedback` synthesizes procedural click/chime/error audio (`M` to mute). |
| `Assets/Editor/` | `SceneBuilder`, `Stage1ClassroomUpgrader`, `Stage4LightingAndPolishUpgrader`, `VietnameseFontSetup`, procedural factories, and `WebBuildConfigurator`. |
| `Assets/Scenes/`, `Assets/Settings/`, `Assets/Resources/` | Lab scene, baked lighting, URP/volume settings, and runtime-loaded circuit diagram posters. |
| `Assets/Tests/` | `Bai25.Tests` is the Editor-only NUnit test assembly (`BoardGeometryTests`, `CircuitMathTests`, `Lesson25SimulationTests`). |

`Assets/Scripts/Bai25.Runtime.asmdef` defines the `Bai25.Runtime` assembly. Keep calculations independent of Unity objects where practical. The current interaction code calls `LabBenchController` directly. The controller applies `CircuitMath` and sends rounded values to `MeterNeedle3D`. Keep the scene wiring and `SceneBuilder` consistent when changing generated objects or serialized references.

## Lesson requirements and current gaps

Table 25.1 requires measurements at both ammeter positions. Connect the ammeter in series and close switch K to measure current. Table 25.2 requires separate source and lamp readings. Measure the source directly across its terminals. Measure the lamp in parallel across its terminals with K closed.

| Table | Battery | Expected display |
| --- | --- | --- |
| 25.1 | 1.5 V | 0.13 A at (1) and (2) |
| 25.1 | 3 V | 0.25 A at (1) and (2) |
| 25.1 | 6 V | 0.50 A at (1) and (2) |
| 25.2 | 1.5 V | 1.5 V across the source and 1.5 V across the lamp, recorded in separate cells |
| 25.2 | 3 V | 3.0 V across the source and 3.0 V across the lamp, recorded in separate cells |

- Use an ideal 12 Ω lamp and compute current as voltage divided by resistance. Round current to 0.01 A and voltage to 0.1 V, with midpoint values rounded away from zero. The 1.5 V case yields 0.125 A before rounding and 0.13 A on the display. Use the unrounded current for brightness. The ammeter scale ends at 0.50 A and the voltmeter scale ends at 6.0 V.
- Enable **Ghi số đo** only for a valid measurement. Store the value in the active cell, preserve recorded cells when the battery changes, and replace only the matching cell on a repeat measurement. Treat “no valid reading” as a separate state from a displayed zero.
- Reject the wrong slot, reversed terminals, and occupied slots. Require K to be open before moving instruments. Report missing equipment and unmet measurement conditions in Vietnamese.
- The current board has one snap target per instrument type. Current and lamp brightness depend on the selected battery and K, and the voltmeter displays source voltage. The remaining lesson work includes the second ammeter position, separate voltage points, placement and circuit validation, and recording and reviewing Tables 25.1 and 25.2.
- Quest integration remains planned. OpenXR, XR Interaction Toolkit, a Quest rig, and an Android build profile are absent from the tracked project.

## Ownership and integration

The team split assigns six similarly weighted coding tasks to each contributor. The following directories are the agreed layout for new Lesson 25 modules. Existing prototype code lives under `Assets/Scripts/`. Coordinate file moves or a change to the shared scene through the feature PR.

| Owner | Planned module path | Responsibility |
| --- | --- | --- |
| A | `Assets/Bai25/Simulation/` | Circuit state and calculations, experiment steps, reading validation and recording, lamp brightness, Web build configuration |
| B | `Assets/Bai25/Interaction/` | Board slots and terminal orientation, equipment placement, battery and switch input, mouse and Quest interaction, Quest build configuration |
| C | `Assets/Bai25/Presentation/` | Meters, Vietnamese instructions and feedback, result tables, record button, review screen, and UI input across platforms |

The planned integration uses shared types in `GameContracts.cs`. B sends `BoardState` to A with slot, equipment, polarity, battery, and switch information. A sends `Measurement` to C with the active step, rounded value, unit, validity, failure reason when applicable, and report cell. C sends `CommitRequest` to A and renders the stored result. Keep one owner for each state and preserve the existing playable entry point while integrating these contracts.

## Scene and build workflow

- **Tools > Build Lab Scene** regenerates and saves `LabLesson25.unity`, bakes lighting, and updates the build scene list. Run it only for deliberate regeneration, then review the scene, settings, generated assets, and their `.meta` files together.
- **Tools > Bake Lab Lighting** rebakes the open scene. Confirm that the intended lab scene is active before running it.
- **Tools > Configure WebGL Build Profile** switches the build target to WebGL and updates the scene list, quality settings, URP assets, and player options. It uses the `Web Low` and `Web High` quality levels.
- **Tools > Build WebGL (Builds/WebGL)** applies the WebGL configuration, replaces the existing `Builds/WebGL` directory, and writes a new player there. Check the Unity Console and build report for the result and output size. Run the output from a local HTTP server or use Unity's Build and Run to test the browser experience.
- Keep platform behavior behind input and presentation boundaries so Web and future Quest builds can use the same measurement and report rules. Label platform performance numbers as measured results only when the target device or browser has been tested.

## Verification

Open **Window > General > Test Runner**, select **EditMode**, and run `Bai25.Tests`. If the Unity CLI is available, run this from the project root with the pinned Editor installed.

```sh
unity test . --mode EditMode --filter Bai25.Tests.CircuitMathTests --output TestResults/EditMode.xml -- -nographics
```

- **Current prototype smoke test.** Open the lab, select each battery with E, toggle K, and confirm the readings and lamp response. With K closed, verify 0.13 A, 0.25 A, and 0.50 A. With K open, verify that the current display returns to zero and the lamp turns off. Check the 6.0 V voltmeter scale limit. Try picking up and releasing an item, opening the guide, and releasing and relocking the cursor.
- **Simulation and report acceptance.** Verify all six current cells, four voltage cells, and an invalid measurement. Confirm that source voltage is measurable directly across the battery with K open and lamp voltage cannot be recorded with K open. Verify that changing the battery preserves recorded results and repeating a measurement updates only its own cell.
- **Interaction and UI acceptance.** Check correct placement, wrong and occupied slots, reversed terminals, missing equipment, and moving a device with K closed. Check that the active report cell and feedback agree with the current measurement. Run the place, measure, and record flow in a Web build when the change affects it.
- Record the exact checks and results in the PR. Report Editor, browser WebGL, XR simulator, and physical Quest checks separately. State what is pending when a check cannot run or the required feature is still planned.

## Source control and review

- Keep existing local changes intact. Start feature changes from `main` on a focused branch, such as `codex/a-circuit-simulation`, `codex/b-board-interaction`, or `codex/c-report-ui`. Use one PR per independently reviewable change and name the affected scenes or prefabs.
- Use Conventional Commit subjects in the form `type(scope): imperative description`. Examples include `feat(simulation): calculate readings for each battery` and `docs(project): describe the Lesson 25 workflow`. Each contributor commits and demonstrates their own work.
- Stage only task-related files and inspect `git diff --cached`. Commit Unity-generated `.meta` files with asset additions, moves, and removals. Preserve GUIDs when moving assets and include intentional scene, prefab, and settings changes. Commit both the package manifest and lockfile when dependencies change.
- Follow `.gitattributes` for Git LFS. Check a path with `git check-attr filter -- <asset-path>` and verify that a staged LFS asset appears in `git lfs ls-files`. Use narrow rules for new binary formats. Keep C#, text Unity assets, `.meta` files, package metadata, and Markdown in regular Git. Baked `LightingData.asset` has its own binary rule.
- Keep builds, APKs, caches, user settings, test output, and signing keys out of source commits. LFS history migration and force pushes require explicit authorization.
- Follow `.github/pull_request_template.md`. Describe student-visible behavior, how to reproduce or validate it, and actual results. A reviews the board data from B, B reviews C's input and UI flow, and C reviews A's readings in the report.
