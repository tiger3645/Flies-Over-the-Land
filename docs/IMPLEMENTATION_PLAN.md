# Flies Over the Land — Implementation Plan

## Context

Build a 2D side-scrolling action-RPG in Unity (URP 2D, new Input System) using already-imported asset packs: **Hero Knight** (player), **Bandits — Light + Heavy** (enemies), **Cainos Pixel Art Platformer — Village Props** (124+ environment prefabs). The project at the repo root currently has only demo scenes; no actual game code exists yet beyond the Phase 0 skeleton (see `docs/HANDOFF.md`).

The game is a forest-kingdom liberation arc: **5 towns** connected via a **node-based world map** through **4 forest dungeons**, ending in a **two-phase boss fight** against the bandit leader. Combat is **parry-focused** (successful parry opens enemy for bonus damage), inventory uses a **shared weight-limit** system across weapons/armor/accessories/consumables, with **3 hotkey slots** for quick consumables. Save and gear loadout happen at **inn NPCs** in towns. Permanent stat upgrades and gear are bought with gold dropped from bandits.

Design was locked in via grilling session — see Q1–Q28 transcript captured in original session. This plan executes that spec.

## Critical Codebase Findings

1. **Project uses NEW Input System** (`activeInputHandler: 1` in ProjectSettings). Existing demo `HeroKnight.cs` and `Bandit.cs` use **legacy `Input` class** — they cannot run as-is. Player controller must be rewritten using the existing `Assets/InputSystem_Actions.inputactions` asset.
2. **`Bandit.cs` is player-input-driven**, not AI. Cannot be reused for enemies. Enemy AI must be written from scratch using the bandit prefab + animator only.
3. **`Sensor_HeroKnight.cs` and `Sensor_Bandit.cs` are identical generic trigger sensors** — consolidate into single `TriggerSensor.cs`.
4. **`ColorSwap_HeroKnight.cs`** works on any sprite using the `Sprites-ColorSwap` shader — generalize for armor tiers + boss enrage.
5. **Cainos `Chest.cs`** has open/close anim only, no reward payload — wrap with new `RewardChest.cs` (don't modify the third-party file).
6. **Cainos tilemap** is ground-only (`TP Ground` palette, 110+ tiles). No forest tile variants — forest density must come from prefab placement (bushes, grass, rocks) plus per-dungeon background tint.
7. **`Bandit.cs` and `HeavyBandit` animators differ slightly** (`AirSpeed` vs `AirSpeedY`) — wrap in EnemyAnimatorBridge if needed.

## Architecture

### Folder Structure (all new code under `Assets/Game/`)

```
Assets/Game/
  Audio/{Music,SFX}/
  Data/                              ScriptableObject assets
    Items/{Weapons,Armor,Accessories,Consumables}/
    Enemies/                         Per-tier configs (Light/Heavy/Elite × 4 tiers)
    Dungeons/  Towns/  Quests/  Dialogue/  WorldMap/  UpgradeTracks/
  Prefabs/{Player,Enemies,UI,World,VFX}/
  Scenes/
    Boot, MainMenu, IntroSlideshow, EndingSlideshow, WorldMap,
    Town_01..05, Dungeon_01..04, DEV_VerticalSlice
  Scripts/
    Core/              GameManager, SceneLoader, GameEvents, ServiceLocator
    Input/             InputReader  (namespace Game.InputLayer to avoid UnityEngine.Input shadow)
    Player/            PlayerController, PlayerCombat, PlayerAnimatorBridge,
                       PlayerStats, PlayerInteractor
    Combat/            IDamageable, DamageInfo, ParryWindow, HitBox, HurtBox
    Stats/             StatBlock, StatModifier, RuntimeStats
    StatusEffects/     StatusEffectController, PoisonEffect, StunEffect, FoodBuffEffect
    Inventory/         Inventory, EquipmentSlots, QuickSlotController, WeightCalculator
    Items/             ItemDefinition (SO base) + 4 subclasses, ItemDatabase
    Enemies/           BanditAI, EnemyConfig (SO), EnemyHealth, BossController
    AI/                FsmState, EnemyFsm
    Quests/            QuestDefinition (SO), QuestObjective + Kill/Fetch subclasses, QuestLog
    Dialogue/          DialogueDefinition (SO), DialogueRunner
    NPCs/              NpcInteractable, ShopNpc, InnNpc, QuestNpc, DialogueNpc
    World/             DungeonRuntime, RespawnRegistry, SceneTransitionDoor,
                       WorldMapController, EnemySpawnMarker
    Save/              SaveSystem, SaveData, JsonSaveSerializer
    UI/                HudController, HpBar, GoldDisplay, WeightMeter, QuickSlotIcons,
                       InventoryPanel, ShopPanel, InnPanel, DialoguePanel,
                       WorldMapPanel, MainMenuPanel, SlideshowPlayer
    Audio/             AudioManager, MusicTrigger
    Utils/             TriggerSensor, ColorSwapApplier, ColorSwapPalette (SO), Cooldown
```

### Persistence

- **Static data**: ScriptableObjects under `Assets/Game/Data/`. Items, enemy configs, dialogue, quests, dungeons, world map nodes, slideshow pages — all SOs referenced by stable GUID strings.
- **Save data**: JSON via `JsonUtility` to `Application.persistentDataPath/saves/slot_{n}.json`. 3 slots. Manual save only at inn (per spec).
- **PlayerPrefs**: only for audio sliders + last selected save slot.
- **Service access**: small `ServiceLocator` on persistent `GameRoot` prefab, not MonoBehaviour singletons.

### Persistent Scene Pattern

`Boot.unity` instantiates `GameRoot` (DontDestroyOnLoad) holding: GameManager, InputReader, AudioManager, SaveSystem, HUD canvas, transition fader. Then loads `MainMenu`. All other scenes are loaded via `SceneLoader.Load(name)`. HUD canvas shown only in town/dungeon scenes.

## Core Systems (build order)

### 1. Input — `InputReader.cs`
References `Assets/InputSystem_Actions.inputactions` via `[SerializeField] InputActionAsset`. Adds 7 actions: **Block**, **Roll**, **QuickSlot1/2/3**, **OpenInventory**, **OpenMap**. Exposes events (`JumpPressed`, `AttackPressed`, `BlockHeld`, `QuickSlotPressed(int)`, etc.) and `Vector2 MoveAxis`. Provides `SetGameplayMap()` / `SetUiMap()` for context switches.

### 2. Player Controller (replaces demo `HeroKnight.cs`)
Three components on `Player.prefab` (cloned from Hero Knight demo prefab, original untouched):
- `PlayerController` — movement, jump, roll, wall slide. Reads `InputReader`. References `TriggerSensor` for ground/wall detection (drop hardcoded `transform.Find` calls).
- `PlayerCombat` — attack combo, block, parry window, damage handling.
- `PlayerAnimatorBridge` — receives anim events `AE_AttackHit`, `AE_AttackEnd`, `AE_ParryWindowOpen`, `AE_ParryWindowClose`, `AE_SlideDust`.

Reuse existing animator controller `Assets/Hero Knight - Pixel Art/Animations/HeroKnight_AnimController.controller` unchanged.

### 3. Combat: Parry & Bonus Damage
- `IDamageable.TakeDamage(DamageInfo)` implemented by `PlayerStats` and `EnemyHealth`.
- `DamageInfo`: amount, source, knockback, statusToApply, isParryable.
- `ParryWindow` opens/closes via animation events. Window length = `baseParryWindow + permanentUpgrade.parryWindowSeconds`.
- On parry success: zero damage, knockback attacker, mark `EnemyAI.OpenForBonus = true` for N seconds → next hit deals `bonusDamageMultiplier × damage` (default 2.0×). Plays `ParrySpark` VFX + SFX.
- Elite bandits (Tier 4) and Phase-2 boss attacks set `isParryable = false` on telegraphed counter-attacks.

Tunables in `CombatTuning` SO: parry window, bonus multiplier, block damage reduction, knockback magnitude.

### 4. Stats System
`StatBlock` struct: `maxHp, attack, parryWindow, weightLimit, defense`. `RuntimeStats.Recalculate(baseStats, permanentUpgrades, equippedItems, statusModifiers)` runs whenever equipment or buffs change. Permanent upgrades from shops live in save data (not equippable).

### 5. Inventory & Weight
- `ItemDefinition` (abstract SO): `id (GUID string), displayName, icon, weight, description, stackable, maxStack`.
- Subclasses: `WeaponDefinition` (light/medium/heavy variant, attackBonus, attackSpeed), `ArmorDefinition` (defenseBonus, paletteId), `AccessoryDefinition` (statBonuses + passiveAbilityFlag enum), `ConsumableDefinition` (effect type + magnitude).
- `Inventory` (persistent on GameRoot): `List<InventorySlot {itemId, count}>`, methods `TryAdd`, `Remove`, `GetTotalWeight`, `CanAdd`. **Weight enforced on add only**. Equipped items count toward limit.
- `EquipmentSlots`: 3 named slots (Weapon, Armor, Accessory). Items must exist in Inventory to equip; equipping doesn't change weight.
- `QuickSlotController`: 3 slots referencing inventory item ids. Listens to `InputReader.QuickSlotPressed(int)`. Reassignable only at inn.

### 6. Status Effects
- `IStatusEffect { string Id; void Apply(GameObject); void Tick(float dt); bool IsExpired; }`
- `PoisonEffect` (DoT, cured by Antidote), `StunEffect` (disables AI/input from bombs), `FoodBuffEffect` (temp StatModifier).
- `StatusEffectController` on every entity manages active list.

### 7. Item Database
Static class. Manifest SO (`ItemRegistry`) holds references to all `ItemDefinition` SOs (avoids `Resources/`). Build `Dictionary<string, ItemDefinition>` on `Awake`. Save data stores only ids.

### 8. Enemy AI: 4-state FSM
States: `Idle`, `Chase`, `Attack`, `Hurt` (+ implicit `Dead`).
- Idle: 2-point patrol; transitions to Chase if player in `aggroRange` with line-of-sight.
- Chase: move toward player; transitions to Attack if `distance < attackRange`.
- Attack: trigger anim, spawn hitbox via anim event, cooldown, return to Chase.
- Hurt: brief stagger; if hp ≤ 0, death anim then disable.
- `OpenForBonus` flag is independent of state.

`EnemyConfig` (SO): `maxHp, attackDamage, attackSpeed, moveSpeed, aggroRange, attackRange, attackCooldown, parryable, counterParries, goldDropMin/Max, lootTable`.

Author 9 configs total: `LightBandit_T1..T4`, `HeavyBandit_T1..T4`, `EliteBandit_T4`. Same `BanditAI.cs` drives both prefab variants — animator controller and prefab differ between Light and Heavy.

### 9. Boss — `BossController.cs`
Larger FSM: `Intro, Phase1Combat, PhaseTransition, Phase2Combat, Death`. At hp ≤ 50%: PhaseTransition (anim, brief invuln) → `ColorSwapApplier.ApplyPalette(redEnragePalette)` → switch to Phase 2 attack pattern set (faster, includes unparryable telegraph attacks).

### 10. Save / Load — `SaveSystem.cs`
`SaveData` (serializable): `saveVersion, gold, currentTownId, permanentUpgrades, inventoryEntries[], equippedSlots, quickSlotAssignments[3], questStates[], openedChestIds[] (also tracks one-shot quest pickups), unlockedNodes[], completedDungeons[], slotMetadata`.

Disk write triggered only by `InnNpc.Save()`. Death = reload last inn save (chests stay consumed via `openedChestIds`). Schema versioning + migration hook from day one. GUIDs for item ids prevent rename breakage.

### 11. World Map — `WorldMapController.cs`
`WorldMapDefinition` SO: list of `WorldMapNode {id, canvasPos, sceneName, displayName, type, prerequisites[]}` + `connections[]`.

UI: nodes instantiated as buttons at canvas positions; lines drawn between connected unlocked nodes. Click unlocked node → `SceneLoader.Load(node.sceneName)`. Free backtracking — unlock state never reverts.

### 12. Scene Flow
`SceneLoader.Load(name)` handles fade + HUD visibility. Boot → MainMenu → (New Game) → IntroSlideshow → Town_01 → (exit door) → WorldMap → (node) → Town_n / Dungeon_n → ...

### 13. Dialogue — `DialogueRunner.cs`
`DialogueDefinition` SO: `List<DialogueLine {speaker, text, choices[] -> nextLineIndex, nodeAction (enum: None/GiveQuest/CompleteQuest/StartShop/StartInn)}>`. Runner takes over `DialoguePanel`, switches input map to UI, advances on Interact, returns to gameplay on completion.

### 14. Quests — `QuestLog.cs`
`QuestDefinition` SO: `id, title, description, objectives[], rewardGold, rewardItem`.
`QuestObjective` (abstract SO): `KillObjective {enemyConfigId, requiredCount}`, `FetchObjective {itemId, requiredCount}`.
`QuestLog` subscribes to `GameEvents.EnemyKilled` + `GameEvents.ItemAcquired`. Per-quest progress tracked in save. Completion claimed via dialogue branch with the giver NPC.

### 15. Shop / Inn / Chest UIs
- **Shop**: NPC inventory list (from `ShopInventory` SO on the NPC) + player inventory. Buy/Sell/Buy-Permanent-Upgrade tabs. Permanent upgrades (HP+5, Attack+1, ParryWindow+0.02s) tracked in save.
- **Inn**: Save Game button + Loadout subview (drag items between bag and 3 equipment slots, weight meter live, validate on confirm) + 3 Quick Slot Assignment boxes (consumables only).
- **RewardChest** (new file, composes Cainos `Chest`):
  ```csharp
  public class RewardChest : MonoBehaviour {
      [SerializeField] Chest chest;
      [SerializeField] string chestId;
      [SerializeField] List<LootEntry> rewards;
      public void Interact() {
          if (RespawnRegistry.IsConsumed(chestId)) return;
          chest.Open();
          foreach (var r in rewards) Inventory.TryAdd(r);
          RespawnRegistry.MarkConsumed(chestId);
      }
  }
  ```

### 16. Dungeon Spawner / Respawn
`DungeonRuntime` on each Dungeon scene root knows the dungeon id. On scene load: bandits respawn fresh from `EnemySpawnMarker`s, opened chests stay open via `RespawnRegistry` (rebuilt from save's `openedChestIds`). Quest fetch items also tracked in `openedChestIds`.

`EnemySpawnMarker` is an authored placeholder; on Awake, DungeonRuntime swaps it with the proper enemy prefab using its assigned `EnemyConfig` — allows per-dungeon tier scaling without re-authoring scenes.

### 17. HUD
Persistent `HUD_Canvas` prefab (DontDestroyOnLoad). HpBar (Image fill, bound to `PlayerStats.OnHpChanged`), GoldDisplay (TMP, bound to `Inventory.OnGoldChanged`), WeightMeter (numeric `current/max`, color-shifts toward red), 3 QuickSlotIcons. Hidden in MainMenu/Slideshow/WorldMap.

### 18. Audio — `AudioManager.cs`
2 music sources for cross-fade, SFX one-shot pool. `MusicTrigger` per scene specifies track. 3 tracks: town (calm), dungeon (tense), boss (heavy). Royalty-free sources: opengameart.org, incompetech.com, freepd.com, freesound.org. Add `CREDITS.txt` for CC-BY attribution.

### 19. Title & Slideshows
`MainMenuPanel`: New/Continue/Quit (Continue greyed if no save). `SlideshowPlayer` reads `SlideshowDefinition` SO (list of `SlidePage {sprite, text}`), auto-advance with skip on Interact, loads next scene name on finish.

## Asset Pipeline Notes

- **Armor color tiers**: copy `ColorSwap_HeroKnight.cs` logic into `ColorSwapApplier.cs` (generic, accepts `ColorSwapPalette` SO). Author 4 palettes (Cloth/Leather/Mail/Plate). Keep original demo script untouched. The `Sprites-ColorSwap` shader is already URP 2D-compatible (verify in Phase 0).
- **Forest density**: tilemap palette `TP Ground` for terrain; forest atmosphere from Cainos prefabs (Bush 01–03, Grass 01–09, Flower 01–02, Rock 01–03) layered with per-dungeon tinted background. **Note**: Cainos has no tree prefabs. Phase 3 includes time to draft 1–3 placeholder tree silhouettes (black blob shapes, tinted per dungeon).
- **Placeholder UI**: plain Image rectangles + TMP labels in Phase 1. Replace with 9-slice frames in Phase 7 polish.

## Phasing

| Phase | Scope | Estimate |
|---|---|---|
| **0 — Hygiene** | Add `Assets/Game/` skeleton. Modify `InputSystem_Actions.inputactions` (add Block/Roll/QuickSlot1-3/OpenInventory/OpenMap). Boot scene + GameRoot + persistent canvas. Verify ColorSwap shader on URP 2D. | 0.5 day |
| **1 — Vertical Slice** | Player controller rewrite, parry combat, 1 Light Bandit AI, Inventory + Equipment + Weight, HP/gold/weight HUD, Save/Load JSON, 1 town (shop + inn) + 1 dungeon (4 bandits + chest + exit), 2-node world map. **Acceptance**: launch → new game → town → shop → inn save → world map → dungeon → kill+chest → exit → re-save → quit/relaunch → continue → state restored. | 5–7 days |
| **2 — Combat Depth** | Heavy Bandit AI variant. Status effects (poison + stun). Bomb/Trap/Antidote/FoodBuff consumables. Quick slots wired + assignment in inn. `CombatTuning` SO. | 3 days |
| **3 — World Content** | Author 5 town scenes + 4 dungeon scenes. 4 enemy config tiers. Hand-place spawners. Connect 9-node WorldMapDefinition. Music tracks per scene type. | 5 days |
| **4 — NPCs / Quests / Dialogue** | DialogueRunner + DialoguePanel. QuestLog with kill+fetch. Author 8–10 quests across towns. Quest NPC dialogue flows. | 3 days |
| **5 — Boss + Elites** | EliteBandit variant (counter-parry). BossController two-phase fight. Red enrage color swap. Final dungeon authoring. | 3 days |
| **6 — Story Frames + Menus** | Intro + Ending slideshows. MainMenu (New/Continue/Quit + slot selection). Pause menu (resume/quit, save disabled outside inn). Volume controls. | 2 days |
| **7 — Polish + Balancing** | Tune parry window, damage curves, weight, gold drops. Real UI art. VFX (HitFlash, ParrySpark, BombExplosion). SFX pass. Bug bash. | 3 days |
| **(8 — Optional)** | Steam build settings, achievements, credits, difficulty review. | — |

## Critical File List

### Files to KEEP UNTOUCHED (third-party / demo only)
- `Assets/Hero Knight - Pixel Art/Demo/HeroKnight.cs` — reference only
- `Assets/Hero Knight - Pixel Art/Demo/Sensor_HeroKnight.cs` — superseded by `TriggerSensor`
- `Assets/Bandits - Pixel Art/Demo/Bandit.cs` — not used as enemy
- `Assets/Bandits - Pixel Art/Demo/Sensor_Bandit.cs` — superseded
- `Assets/Hero Knight - Pixel Art/ColorSwap/ColorSwap_HeroKnight.cs` — copied logic into `ColorSwapApplier.cs`
- `Assets/Cainos/Pixel Art Platformer - Village Props/Script/Chest.cs` — wrap, don't modify
- `Assets/Cainos/.../Elevator.cs`, `MovingPlatform.cs`, `BoundingPlatform.cs` — use as-is

### Files to MODIFY
- `Assets/InputSystem_Actions.inputactions` — DONE in Phase 0 (added Block / Roll / QuickSlot1-3 / OpenInventory / OpenMap actions).

### Files to DUPLICATE then modify (Phase 1)
- `Assets/Hero Knight - Pixel Art/Demo/HeroKnight.prefab` → `Assets/Game/Prefabs/Player/Player.prefab` (script swap on the copy)
- `Assets/Bandits - Pixel Art/Demo/LightBandit.prefab` + `HeavyBandit.prefab` → `Assets/Game/Prefabs/Enemies/` (script swap on copies)

### Most Critical New Files (top of list = build first)
- `Assets/Game/Scripts/Input/InputReader.cs` ✅ DONE (Phase 0)
- `Assets/Game/Scripts/Core/{GameManager, SceneLoader, GameEvents, ServiceLocator}.cs` ✅ DONE (Phase 0)
- `Assets/Game/Scripts/Utils/{TriggerSensor, ColorSwapApplier, ColorSwapPalette}.cs` ✅ DONE (Phase 0)
- `Assets/Game/Scripts/Player/PlayerController.cs` (Phase 1)
- `Assets/Game/Scripts/Player/PlayerCombat.cs` (Phase 1)
- `Assets/Game/Scripts/Combat/{IDamageable, DamageInfo, ParryWindow}.cs` (Phase 1)
- `Assets/Game/Scripts/Inventory/{Inventory, EquipmentSlots, QuickSlotController}.cs` (Phase 1)
- `Assets/Game/Scripts/Items/{ItemDefinition + 4 subclasses, ItemDatabase}.cs` (Phase 1)
- `Assets/Game/Scripts/Enemies/{BanditAI, EnemyConfig, EnemyHealth}.cs` (Phase 1)
- `Assets/Game/Scripts/Save/{SaveSystem, SaveData}.cs` (Phase 1)
- `Assets/Game/Scripts/World/{DungeonRuntime, RespawnRegistry, WorldMapController}.cs` (Phase 1)
- `Assets/Game/Scripts/UI/{HudController, InventoryPanel, InnPanel, ShopPanel, DialoguePanel}.cs` (Phase 1)
- `Assets/Game/Scripts/Quests/{QuestLog, QuestDefinition}.cs` (Phase 4)
- `Assets/Game/Scripts/Dialogue/{DialogueRunner, DialogueDefinition}.cs` (Phase 4)
- `Assets/Game/Scripts/Enemies/BossController.cs` (Phase 5)

## Risk Register

| Risk | Likelihood | Impact | Mitigation |
|---|---|---|---|
| Parry window feels bad | High | High | `CombatTuning` SO hot-reloadable in play mode; 30 min dedicated tuning in Phase 7; default 0.18s with audio/visual cue at block start |
| AI feels robotic with 2 sprites | High | Medium | Differentiate behaviorally: Light = fast/low-dmg, Heavy = slow telegraph/high-dmg/short-stun, Elite = counter-parries; per-tier configs vary cadence |
| Weight balance off | Medium | Medium | Conservative starting weights (sword 2 / armor 3 / potion 1, limit 10); tested in Phase 1 vertical slice; "Pack Mule" accessory raises limit |
| Quest scope creep | High | High | Hard cap 10 quests, kill+fetch only, no branching choices |
| Save schema breaks after content authored | Medium | High | `int saveVersion` + migration hook from day one; GUID item ids |
| Anim event timing for parry drifts | Medium | High | Author parry-window events on Block animation in editor; on-screen debug overlay during Phase 1 |
| ColorSwap shader URP 2D incompatibility | Low | Medium | Verify Phase 0 by spawning a tinted Hero variant in fresh URP scene |
| Forest aesthetic flat (no tree prefabs) | Medium | Low | Phase 3 budget includes 1–3 placeholder tree silhouettes; tint per dungeon |
| Persistent + scene-local canvas conflicts | Medium | Medium | One DontDestroyOnLoad HUD canvas; modal panels scene-local; sort orders fixed (HUD=100, modals=200) |
| Manual-save-only frustrates playtesters | Medium | Low | Document via tutorial sign in Town_01; if feedback is harsh, add autosave on dungeon clear (still no mid-dungeon save) |
| Light/Heavy bandit animator parameter mismatch | Low | Medium | Pre-Phase-2 audit of both animators; wrap in `EnemyAnimatorBridge` if differs |
| InputSystem `.inputactions` regen wipes additions | Medium | Medium | Commit asset to source control after edits; reference generated C# class, not asset directly |
| Unity MCP unreliable on Windows | Confirmed (Phase 0) | Medium | Fall back to manual GUI for scene/prefab authoring; Mac may behave better |

## Verification

### Phase 0 verification
- Open Boot scene in editor, press Play, GameRoot persists across `SceneLoader.Load("MainMenu")`.
- Drop Hero Knight prefab into a fresh URP 2D scene with Sprites-ColorSwap material → `ColorSwapApplier.ApplyPalette` shifts colors visibly.
- `InputSystem_Actions.inputactions` shows new actions (Block/Roll/QuickSlot1-3/OpenInventory/OpenMap) in the Input Actions editor.

### Phase 1 acceptance test (hand-driven)
1. Launch project → MainMenu appears.
2. New Game → Town_01 loads, HUD shows HP/gold/weight.
3. Move/jump/attack with new input bindings.
4. Talk to shop NPC → buy starter potion → weight updates.
5. Talk to inn NPC → loadout view opens → equip armor (color swap visible) → assign potion to QuickSlot1 → save.
6. Walk to exit → WorldMap loads.
7. Click dungeon node → Dungeon_01 loads, 4 bandits patrol.
8. Kill bandits (verify parry → enemy opens for bonus → bonus damage applied).
9. Use QuickSlot1 mid-fight to heal.
10. Open chest → item added to inventory + weight increases (or rejected if over limit).
11. Walk to exit → WorldMap → Town_01 → inn → save.
12. Quit Unity, relaunch, MainMenu → Continue → state restored (gold, inventory, opened-chest persists).

### Phase 5 boss verification
- Reach boss in Dungeon_04. HP ≤ 50% triggers PhaseTransition anim → red color swap visible → Phase 2 attacks include at least one unparryable telegraphed move (visual cue, e.g. red flash before strike).

### Save data inspection
- After inn save, open the JSON save file in `Application.persistentDataPath/saves/slot_0.json` (path differs per OS — Unity's docs show resolved paths). Verify `gold`, `inventoryEntries`, `equippedSlots`, `quickSlotAssignments`, `openedChestIds`, `permanentUpgrades`, `saveVersion` fields are all populated with sensible values.

### Final E2E (after Phase 6)
- New Game → Intro slideshow plays → Town_01 → traverse all 5 towns and 4 dungeons via world map → defeat boss → Ending slideshow plays → return to MainMenu. Total runtime target: ~3–4 hours.
