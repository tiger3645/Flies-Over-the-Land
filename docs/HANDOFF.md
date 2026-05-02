# Phase 0 Handoff — Mac Pickup

This doc captures the in-progress state of **Phase 0** of the **Flies Over the Land** Unity project. Phase 0 was started on a Windows machine but Unity MCP repeatedly returned `Connection revoked` errors that we could not resolve. Continuing on Mac.

The full game implementation plan is at `docs/IMPLEMENTATION_PLAN.md` (committed alongside this file). Read that first if you need full context.

---

## Project State Summary

- **Repo:** git-initialized on Windows. Two commits exist:
  1. `Initial commit: imported Unity project with Hero Knight, Bandits, Cainos Village Props` — baseline before any custom code.
  2. `Phase 0: scaffold Game/ folders + core scripts + extend input actions` — folder skeleton, 8 core scripts, extended `InputSystem_Actions.inputactions`.
- **Branch:** `main`
- **Unity version:** project was last opened with whatever's in `ProjectSettings/ProjectVersion.txt` — open with the same or newer minor version on Mac.

---

## Phase 0 — What's Done

### ✅ Git initialized
- `.gitignore` for Unity (Library/, Temp/, Logs/, IDE files, etc.)
- Two clean commits.

### ✅ Folder scaffolding under `Assets/Game/`
Full folder tree created. Unity has auto-generated `.meta` files for every folder (so they're tracked in git). Structure matches the master plan §1.1:

```
Assets/Game/
  Audio/{Music,SFX}/
  Data/{Items/{Weapons,Armor,Accessories,Consumables},Enemies,Dungeons,Towns,Quests,Dialogue,WorldMap,UpgradeTracks}/
  Prefabs/{Player,Enemies,UI,World,VFX}/
  Scenes/
  Scripts/{Core,Input,Player,Combat,Stats,StatusEffects,Inventory,Items,Enemies,AI,Quests,Dialogue,NPCs,World,Save,UI,Audio,Utils}/
```

### ✅ Input actions extended
Modified `Assets/InputSystem_Actions.inputactions` adding 7 new actions:

| Action | Keyboard | Gamepad |
|---|---|---|
| Block | RMB | Left Trigger |
| Roll | LeftShift | Right Shoulder |
| QuickSlot1 | 1 | — |
| QuickSlot2 | 2 | — |
| QuickSlot3 | 3 | — |
| OpenInventory | Tab | Select |
| OpenMap | M | Start |

The existing `Sprint`, `Crouch`, `Previous`, `Next` actions are still there but unused — left intact to minimize regression risk. `Sprint` keeps LeftShift bound, which now also fires `Roll` — both fire when shift is pressed; we ignore Sprint events.

JSON validated with Python's `json.load` — no parse errors.

### ✅ 8 Phase 0 scripts written under `Assets/Game/Scripts/`

| File | Namespace | Purpose |
|---|---|---|
| `Core/ServiceLocator.cs` | `Game.Core` | Static type-keyed service registry (`Register/Get/TryGet/Unregister`) |
| `Core/GameEvents.cs` | `Game.Core` | Static event hub: `GoldChanged`, `PlayerHpChanged`, `EnemyKilled`, `ItemAcquired`, `ChestOpened`, `SceneEntered`, `QuestCompleted` |
| `Core/SceneLoader.cs` | `Game.Core` | `Load(string)` with optional CanvasGroup fader (handles null faderCanvas gracefully) |
| `Core/GameManager.cs` | `Game.Core` | Persistent, registers itself + SceneLoader in ServiceLocator, loads `firstSceneAfterBoot` (default `MainMenu`) on Start |
| `Input/InputReader.cs` | `Game.InputLayer` | Wraps `InputActionAsset`, exposes events (`JumpPressed`, `AttackPressed`, `BlockHeld`, `QuickSlotPressed(int)`, etc.) and `MoveAxis`. `SetGameplayMap()`/`SetUiMap()` for context switches |
| `Utils/TriggerSensor.cs` | `Game.Utils` | Generic 2D trigger-based sensor — replaces the duplicated `Sensor_HeroKnight.cs` + `Sensor_Bandit.cs` |
| `Utils/ColorSwapPalette.cs` | `Game.Utils` | ScriptableObject with `Color[] sourceColors / destinationColors` |
| `Utils/ColorSwapApplier.cs` | `Game.Utils` | Generalized version of `ColorSwap_HeroKnight.cs`. Builds a 256x1 palette texture, uses `Sprites-ColorSwap` shader on instanced material |

**Important note on namespace**: `InputReader` lives in `Game.InputLayer`, not `Game.Input`. `Input` would shadow `UnityEngine.Input` (legacy) and cause confusion. If you ever rename, ripple it.

### ✅ Validated on Windows
- All scripts compiled cleanly (user confirmed: "no errors found").
- Unity auto-imported the new folders + scripts and generated their `.meta` files.

---

## Phase 0 — What's Left

| # | Item | Why blocked on Windows |
|---|---|---|
| 1 | Create `Boot.unity` scene | Unity MCP `Connection revoked` |
| 2 | Create `MainMenu.unity` scene (stub) | same |
| 3 | Create `GameRoot` GameObject in Boot with GameManager + SceneLoader + InputReader, wire references | same |
| 4 | Add Boot + MainMenu to Build Profiles (Boot at index 0) | same |
| 5 | Verify `Sprites-ColorSwap` shader works on URP 2D | needs Unity Play visual |
| 6 | Phase 0 acceptance: Play Boot scene → GameRoot persists across `SceneLoader.Load("MainMenu")` → no console errors | needs Unity Play |

The MCP failure was Windows-specific. Try MCP on Mac first — if it works, ask Claude to run the saved Phase 0 RunCommand script (see "Automated path" below). Otherwise follow the manual steps.

---

## Steps to Complete Phase 0 on Mac

### Option A — Try Unity MCP first

1. Pull the repo on Mac, open the Unity project.
2. Wait for Unity to finish importing. Console should be clean.
3. In Unity: **Project Settings → AI → Unity MCP**. Approve `claude-code` if prompted.
4. Start a Claude Code session in the project root and tell Claude: *"Resume Phase 0 from `docs/HANDOFF.md`. Use Unity MCP to create Boot + MainMenu scenes and finish setup."*

The exact `Unity_RunCommand` C# script Claude should run (drop this in the prompt or let Claude regenerate from this doc):

```csharp
using System.Collections.Generic;
using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine.SceneManagement;
using UnityEngine.InputSystem;

internal class CommandScript : IRunCommand
{
    public void Execute(ExecutionResult result)
    {
        const string mainMenuPath = "Assets/Game/Scenes/MainMenu.unity";
        const string bootPath = "Assets/Game/Scenes/Boot.unity";
        const string inputAssetPath = "Assets/InputSystem_Actions.inputactions";

        var activeBefore = EditorSceneManager.GetActiveScene();
        if (activeBefore.IsValid() && activeBefore.isDirty)
            EditorSceneManager.SaveScene(activeBefore);

        var mainMenuScene = EditorSceneManager.NewScene(NewSceneSetup.DefaultGameObjects, NewSceneMode.Single);
        EditorSceneManager.SaveScene(mainMenuScene, mainMenuPath);
        result.Log("Created scene: {0}", mainMenuPath);

        var bootScene = EditorSceneManager.NewScene(NewSceneSetup.DefaultGameObjects, NewSceneMode.Single);
        var rootGo = new GameObject("GameRoot");

        var gmType = System.Type.GetType("Game.Core.GameManager, Assembly-CSharp");
        var slType = System.Type.GetType("Game.Core.SceneLoader, Assembly-CSharp");
        var irType = System.Type.GetType("Game.InputLayer.InputReader, Assembly-CSharp");
        if (gmType == null || slType == null || irType == null) {
            result.LogError("Type resolution failed. GM={0} SL={1} IR={2}", gmType, slType, irType);
            return;
        }

        var gm = rootGo.AddComponent(gmType);
        var sl = rootGo.AddComponent(slType);
        var ir = rootGo.AddComponent(irType);

        var soGM = new SerializedObject(gm);
        soGM.FindProperty("sceneLoader").objectReferenceValue = sl;
        var firstScene = soGM.FindProperty("firstSceneAfterBoot");
        if (firstScene != null) firstScene.stringValue = "MainMenu";
        soGM.ApplyModifiedProperties();

        var inputAsset = AssetDatabase.LoadAssetAtPath<InputActionAsset>(inputAssetPath);
        if (inputAsset == null) { result.LogError("Missing input asset"); return; }
        var soIR = new SerializedObject(ir);
        soIR.FindProperty("inputActions").objectReferenceValue = inputAsset;
        soIR.ApplyModifiedProperties();

        result.RegisterObjectCreation(rootGo);
        EditorSceneManager.SaveScene(bootScene, bootPath);
        result.Log("Created Boot scene with GameRoot");

        var scenes = new List<EditorBuildSettingsScene>(EditorBuildSettings.scenes);
        scenes.RemoveAll(s => s.path == bootPath || s.path == mainMenuPath);
        scenes.Insert(0, new EditorBuildSettingsScene(bootPath, true));
        scenes.Insert(1, new EditorBuildSettingsScene(mainMenuPath, true));
        EditorBuildSettings.scenes = scenes.ToArray();

        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();
        EditorSceneManager.OpenScene(bootPath, OpenSceneMode.Single);
        result.Log("Build settings updated. Boot scene opened as active.");
    }
}
```

### Option B — Manual GUI fallback (if MCP also fails on Mac)

In the Unity Editor (~3 min):

1. **File → New Scene → 2D template → Create**
2. **Cmd+S** → save as `Assets/Game/Scenes/MainMenu.unity`
3. **File → New Scene → 2D template → Create**
4. **Cmd+S** → save as `Assets/Game/Scenes/Boot.unity`
5. **GameObject → Create Empty** → rename to `GameRoot`
6. With GameRoot selected, **Inspector → Add Component**, add (search by name):
   - `GameManager`
   - `SceneLoader`
   - `InputReader`
7. **InputReader.Input Actions** ← drag `Assets/InputSystem_Actions.inputactions`
8. **GameManager.Scene Loader** ← drag GameRoot itself (or click circle picker → SceneLoader on GameRoot). `First Scene After Boot` field should already say `MainMenu`.
9. **Cmd+S** to save Boot scene.
10. **File → Build Profiles** → Scene List → "Add Open Scenes" while Boot is open → it appears in list.
11. Open MainMenu (double-click) → Build Profiles → "Add Open Scenes" again.
12. Drag Boot to **index 0**.
13. Open Boot. Hit **Play**.
14. Watch console + Hierarchy.

---

## Phase 0 Acceptance Test

After the steps above:

- [ ] Open `Boot.unity` and hit **Play**.
- [ ] No console errors or warnings (orange/red).
- [ ] GameRoot appears under the `DontDestroyOnLoad` section of the Hierarchy after MainMenu loads.
- [ ] Active scene is `MainMenu` (visible in Hierarchy header).
- [ ] Stop Play → reopen Boot.unity to verify scene saved correctly.

### ColorSwap shader URP 2D verify (pending)

This is a separate Phase 0 verification. After the Boot scene is set up:

1. Drag any prefab from `Assets/Hero Knight - Pixel Art/` into a fresh test scene.
2. Confirm sprite renders correctly (no pink "missing material" appearance) under URP 2D.
3. Optionally: create a test `ColorSwapPalette` ScriptableObject (`Assets → Create → FOTL → Color Swap Palette`), assign source/destination colors, attach a `ColorSwapApplier` component to the prefab, and watch the colors shift in Play mode.

If the sprite does render pink, the `Sprites-ColorSwap` shader is incompatible with URP 2D and we'll need to port it to the Shader Graph 2D Sprite-Lit subgraph in a separate task before Phase 1.

---

## After Phase 0 — Phase 1 Vertical Slice

Per `docs/IMPLEMENTATION_PLAN.md`, Phase 1 is the **vertical slice** — minimum playable loop. ~5–7 days estimate. Includes:

- Player controller rewrite (refactor Hero Knight demo using new Input System + InputReader)
- Parry-focused combat (PlayerCombat + IDamageable + ParryWindow)
- 1 Light Bandit AI (BanditAI + EnemyConfig + EnemyHealth)
- Inventory + Equipment + Weight system
- HP / gold / weight HUD (persistent canvas)
- Save/Load JSON
- 1 town scene (shop NPC + inn NPC)
- 1 dungeon scene (4 bandits + 1 reward chest + exit door)
- 2-node world map

Acceptance criteria spelled out in `docs/IMPLEMENTATION_PLAN.md` §"Phasing → Phase 1".

---

## Notes for the Mac Session

- The current `git status` (on Windows) is clean except for any meta files Unity may regenerate on first import.
- The `Library/` and `Temp/` folders are gitignored — Unity will regenerate them on first open.
- If Unity asks to upgrade the project version on Mac, accept the prompt.
- The 5 untracked files at session start (`?? Assets/Game.meta`, `?? Assets/Game/Scripts/Input/InputReader.cs.meta`, etc.) were already absorbed into the Phase 0 commit — should be clean on pull.
- If the `Game.InputLayer` namespace causes issues on the Mac IDE (Rider/VS for Mac sometimes needs an asmdef refresh), just regenerate solution: in Unity **Edit → Preferences → External Tools → Regenerate project files**.

---

## TaskCreate State at Time of Handoff

```
#1 [completed] Verify Unity MCP responsive
#2 [completed] Init git repo with Unity .gitignore + baseline commit
#3 [completed] Create Assets/Game folder skeleton
#4 [completed] Extend InputSystem_Actions.inputactions
#5 [completed] Write Phase 0 core scripts
#6 [in_progress] Create Boot scene + GameRoot prefab     ← stuck on Windows MCP
#7 [pending]    Verify ColorSwap shader on URP 2D
#8 [pending]    Phase 0 acceptance — boot end-to-end
```
