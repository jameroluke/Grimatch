# GLOAMKEEP: THE LAST LANTERN
# MVP DEVELOPMENT MASTER PROMPT

## PROJECT OVERVIEW

Develop a playable MVP of **Grimatch**, an original dark-fantasy, cartoon-style, single-player roguelite dungeon crawler.

The game takes inspiration from the core match-based dungeon combat gameplay of 10,000,000, while introducing original mechanics, enemies, progression, visual identity and game systems.

### Game Configuration

- Engine: Unity
- Language: C#
- Game Type: Single-player
- Genre: Match-Based Dungeon Crawler / Roguelite
- Art Style: Dark Fantasy Cartoon
- Gameplay: Grid-based tile matching and real-time combat
- Initial Target: PC prototype with architecture suitable for mobile adaptation
- Development Approach: Modular, data-driven and phase-based

### Core Gameplay Concept

Players control a Lantern Keeper who explores a dangerous dungeon.

Combat is performed through a tile-matching board. Matching different tiles triggers corresponding character actions.

Players fight monsters, collect resources, discover relics and attempt to descend through increasingly difficult dungeon floors.

Each expedition is temporary. Players retain selected progression rewards after death or extraction and use them to unlock new equipment and improve their Sanctuary.

### Core Design Principles

1. Preserve the match-based dungeon combat gameplay.
2. Make matching decisions directly affect combat.
3. Introduce meaningful combos and cascading matches.
4. Make enemies have distinct attack patterns.
5. Make every expedition offer different encounters and rewards.
6. Build a satisfying roguelite progression loop.
7. Keep all systems modular and expandable.
8. Prioritize playable functionality over unnecessary complexity.

---

# PHASE 0: PROJECT FOUNDATION AND ARCHITECTURE

## Objective

Establish the Unity project structure and technical foundation before implementing gameplay.

## Requirements

### 0.1 Project Setup

- Create a Unity 2D project.
- Configure the initial game resolution and aspect ratio.
- Establish sorting layers and rendering configuration.
- Set up the main scene.
- Create a basic camera setup.
- Establish a consistent naming convention.

### 0.2 Folder Structure

Organize the project into the following structure:

Assets/
- Art/
  - Characters/
  - Enemies/
  - Tiles/
  - Environment/
  - UI/
  - VFX/
- Audio/
  - Music/
  - SFX/
- Materials/
- Prefabs/
  - Characters/
  - Enemies/
  - Tiles/
  - UI/
- Scenes/
  - MainMenu/
  - Dungeon/
  - Sanctuary/
- Scripts/
  - Core/
  - Combat/
  - Matching/
  - Enemies/
  - Dungeon/
  - Roguelite/
  - Progression/
  - UI/
  - Data/
- ScriptableObjects/
  - Tiles/
  - Enemies/
  - Relics/
  - Equipment/
  - Encounters/
- Settings/

### 0.3 Architecture

Implement a modular architecture.

Create the following primary systems:

- GameManager
- SceneManagerController
- ExpeditionManager
- CombatManager
- MatchBoardManager
- EnemyManager
- PlayerManager
- UIManager
- AudioManager
- SaveManager

Use ScriptableObjects for configurable gameplay data.

Avoid creating one large manager that handles every gameplay responsibility.

### Phase 0 Deliverable

- Functional Unity project.
- Organized folder structure.
- Basic scene navigation.
- Initial architecture.
- No gameplay implementation required yet.

### Completion Criteria

The project must compile without errors, and the main scenes must load correctly.

---

# PHASE 1: MATCHING BOARD AND CORE COMBAT

## Objective

Create the fundamental gameplay mechanic inspired by 10,000,000.

This is the highest-priority phase.

Do not proceed to advanced progression systems until matching and combat work correctly.

## 1.1 Matching Board

Create a 6-column × 5-row matching board.

Requirements:

- Generate a randomized board.
- Prevent initial accidental matches where practical.
- Allow players to swap adjacent tiles.
- Support horizontal and vertical matches.
- Require at least three identical tiles.
- Reject invalid swaps.
- Remove successfully matched tiles.
- Allow tiles above cleared spaces to fall.
- Generate replacement tiles.
- Prevent player input while the board is resolving.
- Ensure the board can always produce a valid move.

## 1.2 Initial Tile Types

Implement five tile categories.

| Tile | Action |
|---|---|
| Sword | Attack enemy |
| Shield | Defend against attacks |
| Magic | Deal magical damage |
| Food | Restore player health |
| Gold | Collect expedition currency |

Each tile must have:

- Unique identifier.
- Tile category.
- Sprite reference.
- Match effect.
- Animation reference.
- Configurable gameplay values.

Use ScriptableObjects for tile definitions.

## 1.3 Matching Effects

Implement the following basic effects:

**Sword**
- Three matches deal normal damage.
- Four matches deal increased damage.
- Five matches deal critical damage.

**Shield**
- Three matches provide basic defense.
- Four matches provide increased defense.
- Five matches provide temporary armor.

**Magic**
- Three matches deal magical damage.
- Four matches deal increased magical damage.
- Five matches trigger an area attack.

**Food**
- Three matches restore health.
- Four matches provide increased healing.
- Five matches restore additional health.

**Gold**
- Three matches collect gold.
- Four and five matches provide bonus gold.

## 1.4 Board Resolution

Implement a proper board-resolution sequence:

1. Player selects a tile.
2. Player selects an adjacent tile.
3. Tiles swap.
4. Matching logic evaluates the board.
5. Invalid swaps are reverted.
6. Valid matches are cleared.
7. Matching effects are triggered.
8. Tiles fall into empty spaces.
9. New tiles spawn.
10. Cascading matches are evaluated.
11. Board becomes available for another move.

Ensure that cascading matches resolve automatically.

## 1.5 Basic Combat

Create a simple combat encounter.

The player fights one enemy while interacting with the matching board.

Implement:

- Player health.
- Enemy health.
- Player attack damage.
- Enemy attack damage.
- Turn or action resolution.
- Damage feedback.
- Death detection.

For the MVP, use a simple enemy attack cycle.

The player should be able to attack, defend, heal and collect gold.

## Phase 1 Deliverable

A playable combat prototype containing:

- One player character.
- One enemy.
- A functional matching board.
- Five tile categories.
- Matching effects.
- Cascading matches.
- Health and damage systems.
- Basic combat UI.

### Completion Criteria

The player can complete a full combat encounter using the matching board.

No progression or dungeon generation is required yet.

---

# PHASE 2: COMBO SYSTEM AND SPECIAL TILES

## Objective

Make the matching system more strategic and satisfying.

## 2.1 Combo Meter

Implement a combo meter.

The meter increases when players successfully create consecutive matches.

Possible bonuses:

- Increased attack damage.
- Increased critical chance.
- Bonus gold.
- Increased magic damage.

The combo meter should gradually decrease when players fail to maintain their matching streak.

## 2.2 Match Bonuses

Implement:

| Match Size | Effect |
|---|---|
| 3 tiles | Normal action |
| 4 tiles | Enhanced action |
| 5 tiles | Powerful action |
| 6+ tiles | Special action |

Make the effects configurable.

## 2.3 Cascading Combos

When tiles fall and automatically create additional matches:

- Resolve the additional matches.
- Trigger their corresponding actions.
- Increase combo count.
- Display cascade animations.
- Award appropriate combo bonuses.

Ensure cascading matches cannot create an infinite resolution loop.

## 2.4 Special Tiles

Implement three initial special tiles.

**Bomb Tile**
- Clears surrounding tiles.
- Can trigger additional matches.

**Lightning Tile**
- Clears an entire row or column.

**Lantern Tile**
- Restores lantern energy.

Special tiles should be generated through matching conditions or configurable gameplay rules.

## 2.5 Visual Feedback

Add:
- Tile selection animation.
- Tile swapping animation.
- Match destruction animation.
- Damage numbers.
- Combo notifications.
- Special tile effects.
- Cascading match effects.
- Screen feedback for powerful attacks.

## Phase 2 Deliverable

A polished matching prototype with combos, cascading matches and special tiles.

### Completion Criteria

Different matching strategies must produce noticeably different combat outcomes.

---

# PHASE 3: ENEMY AI AND COMBAT ENCOUNTERS

## Objective

Create enemies with unique behaviors that require players to adapt their matching strategies.

## 3.1 Enemy Framework

Create a reusable enemy system.

Each enemy should support:

- Health.
- Damage.
- Attack cooldown.
- Attack pattern.
- Special abilities.
- Weaknesses.
- Loot rewards.
- Enemy animations.

Use ScriptableObjects for enemy configuration.

## 3.2 Initial Enemy Types

Implement five enemies.

**Gloomling**
- Basic melee enemy.
- Low health.
- Simple attack.

**Boneguard**
- Armored skeleton.
- Reduces physical damage.
- Vulnerable to magic.

**Cave Stalker**
- Fast enemy.
- Short attack cooldown.
- Low health.

**Hex Witch**
- Uses magical attacks.
- Can curse tiles.
- Can be interrupted.

**Rotting Brute**
- High health.
- Heavy attacks.
- Slow attack wind-up.

## 3.3 Enemy Attack Telegraphing

Before attacking, enemies must display a warning.

Examples:

- Red indicator for physical attacks.
- Purple indicator for magical attacks.
- Skull indicator for special attacks.

Players should be able to understand the enemy's next action and respond appropriately.

## 3.4 Combat Balance

Make enemies progressively harder through:

- Increased health.
- Increased damage.
- Faster attack patterns.
- Special abilities.
- Different combinations of enemy types.

## Phase 3 Deliverable

Five functional enemies with different behaviors and a reusable enemy framework.

### Completion Criteria

The player must use different matching strategies depending on the enemy.

---

# PHASE 4: DUNGEON EXPEDITION SYSTEM

## Objective

Turn individual combat encounters into a complete dungeon expedition.

## 4.1 Expedition Manager

Create an ExpeditionManager that handles:

- Expedition initialization.
- Current floor.
- Encounter selection.
- Player expedition state.
- Resource tracking.
- Expedition timer.
- Death and extraction.
- Expedition results.

## 4.2 Dungeon Structure

For the MVP, implement a sequence of dungeon floors.

Each floor contains one encounter.

After defeating an enemy, players can proceed to the next floor.

Increase encounter difficulty as the player descends.

## 4.3 Dungeon Rooms

Implement these room types:

| Room | Function |
|---|---|
| Combat | Fight normal enemies |
| Elite | Fight stronger enemies |
| Treasure | Receive rewards |
| Rest | Recover health |
| Merchant | Purchase supplies |
| Boss | Fight a major enemy |

For the first implementation, prioritize Combat, Treasure, Rest and Boss rooms.

## 4.4 Dungeon Route Selection

Create a simple route-selection interface.

Players choose their next room before entering it.

Display the room type and its potential reward or danger.

## 4.5 Expedition Timer

Implement a dungeon timer.

Requirements:

- Timer decreases during the expedition.
- Defeating enemies can grant bonus time.
- Large combos can provide additional time.
- Certain relics can modify timer behavior.
- Timer reaching zero triggers a defined expedition consequence.

Use a configurable timer rather than hardcoding values.

## 4.6 Lantern Energy

Implement a secondary survival resource.

Lantern energy decreases during an expedition.

Players can recover energy through Lantern tiles and special encounters.

When energy reaches zero, apply configurable darkness penalties.

For the first prototype, keep the penalties simple.

## Phase 4 Deliverable

A complete playable dungeon expedition with multiple floors, different rooms, a timer and lantern energy.

### Completion Criteria

The player can enter a dungeon, complete encounters, collect rewards and eventually die or extract.

---

# PHASE 5: RELICS, EQUIPMENT AND ROGUELITE BUILDS

## Objective

Introduce temporary progression systems that make every expedition different.

## 5.1 Relic System

Create a relic framework using ScriptableObjects.

Each relic should support:

- Unique ID.
- Name.
- Description.
- Icon.
- Rarity.
- Gameplay effect.
- Stack rules.
- Unlock conditions.

## 5.2 Initial Relics

Implement ten relics.

1. Bloodstone: Sword matches restore a small amount of health.
2. Broken Hourglass: Combos provide additional expedition time.
3. Cursed Coin: Increases gold rewards but increases incoming damage.
4. Frozen Heart: Shield matches slow enemy attacks.
5. Arcane Eye: Magic matches have increased special tile generation.
6. Last Spark: Prevents the first fatal attack during an expedition.
7. Iron Tooth: Increases physical attack damage.
8. Empty Chalice: Increases healing effectiveness.
9. Lucky Charm: Increases treasure rewards.
10. Dark Lantern: Reduces lantern energy consumption.

## 5.3 Relic Acquisition

Relics can be obtained through:

- Treasure rooms.
- Elite enemies.
- Boss rewards.
- Special encounters.

Display three relic choices when appropriate and let the player select one.

## 5.4 Equipment System

Implement four equipment categories:

- Weapon.
- Armor.
- Lantern.
- Charm.

Equipment affects starting stats and available bonuses.

## 5.5 Roguelite Run Structure

Temporary relics and expedition equipment should reset when an expedition ends.

Permanent unlocks remain available.

This creates meaningful differences between individual runs.

## Phase 5 Deliverable

A functional relic and equipment system with different possible builds.

### Completion Criteria

Two expeditions with different relic combinations should produce noticeably different gameplay experiences.

---

# PHASE 6: BOSS ENCOUNTER

## Objective

Create a memorable boss fight that tests the player's understanding of matching, combos and enemy attack patterns.

## 6.1 Initial Boss

Implement the Hollow Knight as the first boss.

## 6.2 Boss Mechanics

The Hollow Knight has three phases.

**Phase 1: Armored**
- High defense.
- Basic physical attacks.
- Requires players to build attack combos.

**Phase 2: Exposed**
- Armor breaks.
- Increased attack speed.
- Takes additional damage.

**Phase 3: Desperation**
- More powerful attacks.
- Faster attack telegraphs.
- Reduced opportunities for recovery.

## 6.3 Boss Requirements

- Unique health bar.
- Boss introduction.
- Distinct animations.
- Attack telegraphing.
- Phase transitions.
- Special attack effects.
- Victory and defeat presentation.
- Boss rewards.

## Phase 6 Deliverable

One complete boss encounter.

### Completion Criteria

The boss must be beatable, have distinct attack phases and provide a meaningful reward.

---

# PHASE 7: SANCTUARY AND PERMANENT PROGRESSION

## Objective

Create the long-term progression system between expeditions.

## 7.1 Sanctuary

Build a simple Sanctuary hub.

The player returns to this area after death or extraction.

The Sanctuary should contain three upgradeable buildings.

## 7.2 Blacksmith

Functions:

- Unlock weapons.
- Upgrade equipment options.
- Unlock weapon modifiers.

## 7.3 Alchemist

Functions:

- Unlock potions.
- Improve consumable effectiveness.
- Unlock additional potion recipes.

## 7.4 Lantern Workshop

Functions:

- Improve starting lantern energy.
- Unlock new lantern variants.
- Unlock lantern effects.

## 7.5 Permanent Progression

Create a permanent resource system.

Players retain designated rewards after expeditions.

Use these resources to unlock content and improve the Sanctuary.

Avoid unlimited stat upgrades that make the game too easy.

## 7.6 Death and Extraction Rewards

Define clear reward rules.

On death:
- Lose most unbanked expedition loot.
- Retain permanent unlocks and designated discoveries.

On extraction:
- Secure eligible collected resources.
- Retain discovered relic and equipment unlocks.
- Receive rewards based on expedition performance.

## Phase 7 Deliverable

A functional Sanctuary, permanent upgrades and persistent player progression.

### Completion Criteria

The player can complete an expedition, return to the Sanctuary, spend resources and start another expedition with their saved progress intact.

---

# PHASE 8: UI, AUDIO AND GAME POLISH

## Objective

Make the MVP visually understandable, responsive and presentable.

## 8.1 Main Menu

Implement:
- Start Expedition.
- Continue.
- Sanctuary.
- Equipment.
- Relic Collection.
- Settings.

## 8.2 Dungeon HUD

Display:

- Player health.
- Lantern energy.
- Expedition timer.
- Current floor.
- Enemy health.
- Matching board.
- Combo meter.
- Active relics.
- Consumable items.
- Pause button.

## 8.3 Expedition Results

Display:
- Floors completed.
- Enemies defeated.
- Bosses defeated.
- Gold collected.
- Permanent resources earned.
- Relics discovered.
- Death or extraction result.

## 8.4 Audio

Implement:
- Background music.
- Tile swapping.
- Matching.
- Cascading combos.
- Sword attacks.
- Shield blocking.
- Magic attacks.
- Enemy attacks.
- Loot collection.
- Boss encounters.

## 8.5 Visual Polish

Add:
- Character animations.
- Enemy animations.
- Tile effects.
- Dungeon backgrounds.
- Lighting and particle effects.
- UI transitions.
- Damage feedback.

## Phase 8 Deliverable

A visually polished and presentable MVP.

---

# PHASE 9: TESTING, BALANCING AND RELEASE PREPARATION

## Objective

Ensure the MVP is stable and ready for external playtesting.

## Requirements

### Functional Testing
- Matching validation.
- Board resolution.
- Cascading matches.
- Special tile behavior.
- Combat calculations.
- Enemy attack behavior.
- Relic effects.
- Expedition rewards.
- Death and extraction.
- Save and load.

### Balance Testing
- Enemy health and damage.
- Player health.
- Healing effectiveness.
- Combo bonuses.
- Timer duration.
- Lantern energy consumption.
- Relic strength.
- Dungeon difficulty progression.

### Technical Testing
- No runtime exceptions.
- No broken scene references.
- No missing gameplay data.
- No duplicate reward grants.
- No corrupted save data.
- Stable performance.
- Proper game restart behavior.

### Release Preparation
- Main menu.
- Tutorial.
- Game settings.
- Save system.
- Build configuration.
- Basic accessibility options.
- Initial store-ready screenshots and promotional materials.

## Phase 9 Deliverable

A stable, playable MVP suitable for internal and external testing.

---

# DEVELOPMENT RULES FOR THE AI CODING AGENT

Follow these instructions throughout development.

## 1. Phase-Based Development

- Work on only one phase at a time.
- Do not implement future phases prematurely.
- Do not skip completion criteria.
- Do not assume a system is complete without testing it.

## 2. Code Quality

- Use clean, modular C# code.
- Follow single-responsibility principles.
- Use ScriptableObjects for configurable data.
- Avoid unnecessary dependencies.
- Avoid large monolithic managers.
- Keep gameplay logic separate from UI logic.
- Use meaningful class and variable names.
- Add comments for complex gameplay calculations.

## 3. Existing Project Safety

Before modifying files:

- Inspect the existing project structure.
- Identify existing scripts and dependencies.
- Reuse working systems where appropriate.
- Avoid overwriting unrelated files.
- Do not replace working systems without explaining why.

## 4. Unity Compatibility

- Use APIs supported by the project's installed Unity version.
- Avoid deprecated APIs.
- Do not assume packages are installed.
- Clearly identify required packages.
- Ensure scenes and assets are correctly referenced.

## 5. Testing

After completing each phase:

- Compile the project.
- Fix all compilation errors.
- Test the implemented systems.
- Verify the phase completion criteria.
- Identify known limitations.
- Document any temporary placeholders.

## 6. Development Reports

At the end of each phase, provide:

1. Features implemented.
2. Scripts created or modified.
3. Scenes and prefabs created.
4. How to test the implementation.
5. Known issues.
6. Remaining tasks.
7. Confirmation of completion criteria.

Do not automatically proceed to the next phase.

Wait for approval before continuing.

---

# FINAL MVP DEFINITION

The MVP is considered complete when a player can:

1. Start the game.
2. Enter the Sanctuary.
3. Start an expedition.
4. Enter a dungeon.
5. Fight enemies using tile matching.
6. Create combos and cascading matches.
7. Use special tiles.
8. Collect loot and relics.
9. Navigate multiple dungeon floors.
10. Defeat a boss.
11. Die or extract.
12. Return to the Sanctuary.
13. Spend permanent progression resources.
14. Save their progress.
15. Start another expedition with a different build.

**The most important requirement: The game must be fun to play before additional content, monetization or advanced progression is introduced.**

Prioritize the core matching and combat experience above everything else.