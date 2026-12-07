# Agent and contributor guide

## Project context

- Use Unity 6.6 (`6000.6.4f1`), URP, and the Input System. Check `ProjectSettings/ProjectVersion.txt`, `Packages/manifest.json`, and the current working tree before changing the editor version, dependencies, or build settings.
- This project teaches Lesson 25 from Grade 8 Natural Science (Kết nối tri thức). Students place instruments in a board with built-in connections. The Web build uses a mouse and is the primary demo. The Quest APK uses controllers and shares the experiment logic and report.
- Table 25.1 records current at positions (1) and (2) for 1.5 V, 3 V, and 6 V. The ideal 12 Ω lamp model yields displayed values of 0.13 A, 0.25 A, and 0.50 A at both positions. Table 25.2 records source voltage and lamp voltage for 1.5 V and 3 V. Keep the two voltage measurements separate. Show only valid readings in the appropriate report cell.
- Keep student-facing text in Vietnamese. Use English for code identifiers, contributor documentation, and Git commit subjects.

## Ownership and file layout

The agreed split gives each contributor six similarly weighted coding tasks. Use the following layout for new Lesson 25 code and keep changes in the owning module where practical.

| Owner | Location | Responsibility |
| --- | --- | --- |
| A | `Assets/Bai25/Simulation/` | Circuit state and calculations, experiment steps, result recording, lamp brightness, Web build profile |
| B | `Assets/Bai25/Interaction/` | Board slots, instrument placement, mouse and Quest input, battery and switch interaction, board feedback, Quest build profile |
| C | `Assets/Bai25/Presentation/` | Meters, instructions, result tables, record button and feedback, review screens, UI input on both platforms |

B sends board state to A. A sends the active step, reading, validity, and report cell to C. C requests recording from A and renders the stored results. Keep one owner for each state. Each contributor commits and demonstrates their own work.

- Commit Unity-generated `.meta` files with new, moved, or removed assets so GUIDs stay consistent. Commit deliberate changes to scenes, prefabs, `ProjectSettings/`, and both package manifest and lockfile when dependencies change.
- Install Git LFS once per clone with `git lfs install`, then use `git lfs pull` after cloning if assets are missing. Store imported binary assets such as models, textures, audio, video, and fonts through the existing `.gitattributes` rules. Check new patterns with `git check-attr filter -- <asset-path>` and confirm the staged asset in `git lfs ls-files`. A new binary format should get a narrow rule.
- Keep C# source, Unity YAML scenes and prefabs, `.meta` files, package manifests, and Markdown in normal Git. Keep builds, APKs, caches, user settings, test output, and signing keys out of source commits. Do not migrate existing LFS history or force-push without explicit authorization.

## Branches, commits, and review

- Start changes from `main` and use focused branches such as `codex/a-circuit-simulation`, `codex/b-board-interaction`, or `codex/c-report-ui`. Use one PR per independently reviewable change. Note which Unity scenes or prefabs a PR edits so teammates can avoid conflicting changes.
- Use Conventional Commit subjects in the form `type(scope): imperative description`. Examples: `feat(simulation): calculate readings for each battery`, `fix(interaction): restore a rejected instrument drop`, `test(report): verify readings fill the active cell`, and `chore(git): update Unity LFS rules`. Use `docs` for documentation-only changes.
- Stage only files related to the task. Inspect `git diff --cached` before committing. Keep unrelated working-tree changes out of the commit and never assign a commit to another contributor.
- In each PR, describe the student-visible behavior, how to try it, and the actual validation result. A checks the board state sent by B, B checks mouse and controller UI behavior from C, and C checks A's readings through the report.

## Verification

- For simulation changes, check the six current readings, four voltage readings, and an invalid measurement. Verify that recorded results survive a battery change and that a repeat measurement updates only its own cell.
- For interaction or UI changes, check wrong slot, reversed terminals, missing equipment, and the attempt to move a device with the switch closed. Run the full place, measure, and record flow in Web when the change affects it. Distinguish Editor, XR simulator, and physical Quest results in handoffs.
