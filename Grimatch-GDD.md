# Grimatch
## Game Design Document (GDD)

**Version:** 0.1
**Genre:** Match-Based Dungeon Crawler / Roguelite
**Platform:** Mobile (target platforms)
**Engine:** Unity
**Game Mode:** Single-player
**Art Style:** Dark Fantasy Cartoon / Stylized 2D
**Business Model:** Premium or Free-to-Play with optional monetization (to be decided)

---

# 1. GAME OVERVIEW

## 1.1 Game Description

Grimatch is a single-player, match-based dungeon crawler with roguelite progression.

Players control a Lantern Keeper who explores procedurally assembled dungeons, fights monsters through a tile-matching combat system, collects resources, discovers relics and attempts to reach increasingly dangerous dungeon floors.

Unlike conventional match-3 games, matching tiles directly controls the character's actions during combat.

Players must make tactical decisions under pressure:
- Match weapons to attack enemies.
- Match shields to defend against incoming attacks.
- Match magical symbols to cast spells.
- Match food to restore health.
- Match materials to collect resources and activate dungeon interactions.

The objective is to survive as long as possible, defeat powerful dungeon bosses and recover valuable treasures.

## 1.2 Core Design Pillars

1. **Simple but Strategic:** Matching is easy to understand, but tile combinations, enemy behavior and limited time create meaningful decisions.
2. **Every Run Is Different:** Relics, encounters, dungeon routes and available equipment create different builds.
3. **Risk Versus Reward:** Players decide whether to continue deeper or return with their collected rewards.
4. **Meaningful Progression:** Every expedition contributes to unlocking new content and improving future opportunities.
5. **Distinctive Visual Identity:** A dark fantasy world presented through expressive, stylized cartoon visuals.

## 1.3 Target Audience

- Players who enjoy match-3 puzzle games.
- Roguelite and dungeon-crawling enthusiasts.
- Casual players who enjoy short gameplay sessions.
- Players who enjoy character builds, loot and replayability.

Target session length: approximately 5–15 minutes per expedition, with longer sessions possible for successful runs.

---

# 2. GAME WORLD AND STORY

## 2.1 Setting

The kingdom of Eldermere was once protected by an enormous magical lantern known as the Everlight.

One night, the Everlight shattered.

Darkness spread throughout the kingdom, consuming villages, forests and entire civilizations.

The ruins of the kingdom eventually became connected to Grimatch, an ancient dungeon that exists beneath the world.

The dungeon contains the fragments of the Everlight, but it is guarded by creatures that have been corrupted by the darkness.

## 2.2 Player Character

**The Lantern Keeper**

The protagonist is an unnamed adventurer carrying the last surviving lantern.

The lantern serves three purposes:
- Provides light in the dungeon.
- Protects the player from the darkness.
- Stores fragments of magical energy recovered during expeditions.

The player character can be customized through equipment, outfits and cosmetic items.

## 2.3 Narrative Delivery

The story should be delivered through gameplay rather than long dialogue sequences.

Narrative elements include:
- Environmental storytelling.
- NPC encounters.
- Relic descriptions.
- Boss introductions.
- Dungeon discoveries.
- Unlockable journal entries.

The story gradually explains why Grimatch exists and what happened to the Everlight.

---

# 3. CORE GAMEPLAY LOOP

The game follows a repeating expedition-based gameplay loop.

1. Prepare at the Sanctuary.
2. Select equipment and available upgrades.
3. Enter the dungeon.
4. Fight monsters using tile-matching combat.
5. Collect resources, relics and treasures.
6. Choose dungeon paths and encounters.
7. Defeat bosses and descend deeper.
8. Escape or die.
9. Spend retained resources on permanent unlocks.
10. Begin another expedition.

## 3.1 Main Gameplay Flow

SANCTUARY → DUNGEON ENTRY → MATCH COMBAT → LOOT → ENCOUNTERS → BOSS → DEEPER FLOORS → DEATH OR EXTRACTION → SANCTUARY

The central attraction is that players are constantly balancing combat, survival and resource collection.

---

# 4. MATCH-BASED COMBAT SYSTEM

## 4.1 Combat Overview

Combat takes place on a grid-based matching board.

The player does not directly control attacks through traditional movement or attack buttons.

Instead, players swap adjacent tiles to create matching combinations.

Each successful match triggers an action performed by the Lantern Keeper.

Combat takes place in real time with a limited expedition timer, requiring players to make decisions quickly.

## 4.2 Matching Board

**Recommended initial board size: 6 columns × 5 rows.**

The board contains different tile categories.

| Tile | Function |
|---|---|
| Sword | Physical attacks |
| Shield | Defense |
| Magic | Magical attacks |
| Food | Health restoration |
| Gold | Currency collection |
| Material | Crafting resources |

The board should be readable and visually distinguishable.

Each tile should have:
- Unique icon.
- Unique color.
- Match animation.
- Sound effect.
- Clear activation feedback.

## 4.3 Basic Matching Rules

Players swap two adjacent tiles.

A successful match requires at least three identical tiles in a horizontal or vertical line.

Examples:

- Three swords trigger an attack.
- Three shields activate defense.
- Three magic tiles cast a spell.
- Three food tiles restore health.
- Three gold tiles collect currency.

Successful matches clear the tiles and generate new tiles from above.

Unsuccessful swaps return to their original positions.

## 4.4 Combo System

This is one of the game's most important features.

Rather than relying exclusively on standard matching, Grimatch will reward players for creating larger combinations.

| Match | Effect |
|---|---|
| 3 tiles | Standard action |
| 4 tiles | Enhanced action |
| 5 tiles | Powerful action |
| 6+ tiles | Special action |

Examples:

**Sword combinations**
- 3 swords: Normal attack.
- 4 swords: Heavy attack.
- 5 swords: Critical strike.
- 6+ swords: Execute attack with bonus damage.

**Shield combinations**
- 3 shields: Basic block.
- 4 shields: Stronger defense.
- 5 shields: Reflect a portion of incoming damage.
- 6+ shields: Temporary defensive barrier.

**Magic combinations**
- 3 magic: Basic magic projectile.
- 4 magic: Area damage.
- 5 magic: Elemental explosion.
- 6+ magic: Powerful magical burst.

These effects can be expanded through relics and equipment.

## 4.5 Cascading Combos

When a successful match causes other tiles to fall into new matching combinations, additional actions are triggered.

Example:

1. Player matches four swords.
2. The swords disappear.
3. New tiles fall.
4. Three magic tiles automatically align.
5. The player performs a magical attack.

Cascading matches should reward players with bonus damage or combo points.

The system should clearly communicate which actions were player-created and which were automatically triggered.

## 4.6 Combo Meter

Introduce a combo meter that increases whenever players successfully create consecutive matches.

Possible rewards:
- Increased damage.
- Additional critical chance.
- Bonus gold.
- Temporary attack speed.
- Special abilities.

The meter gradually decreases when the player fails to create a match or takes too long to act.

This encourages players to maintain momentum.

## 4.7 Special Tiles

Special tiles are created through specific matching conditions.

Examples:

**Bomb Tile**
- Created by matching five or more tiles.
- Clears surrounding tiles when matched.
- Can trigger additional combinations.

**Lightning Tile**
- Clears an entire row or column.
- Useful for difficult board situations.

**Lantern Tile**
- Restores lantern energy.
- Provides protection against dungeon darkness.

**Cursed Tile**
- Appears through certain enemies and encounters.
- Occupies space and disrupts matching.
- Must be cleared or managed strategically.

---

# 5. ENEMY AND MONSTER SYSTEM

## 5.1 Enemy Design Philosophy

Enemies should not simply have different health values.

Each enemy should introduce a different combat challenge.

Enemies have:
- Health.
- Attack damage.
- Attack cooldown.
- Special behavior.
- Weaknesses.
- Loot rewards.

## 5.2 Initial Enemy Roster

### Gloomling
Basic dungeon creature.

- Low health.
- Simple physical attacks.
- Introduces basic combat.

### Boneguard
Armored skeleton.

- High defense.
- Reduces incoming physical damage.
- Vulnerable to magic.

### Cave Stalker
Fast-moving creature.

- Attacks frequently.
- Has relatively low health.
- Encourages quick defensive matches.

### Hex Witch
Magic-based enemy.

- Charges magical attacks.
- Can curse random board tiles.
- Can be interrupted through attacks.

### Rotting Brute
Heavy enemy.

- High health.
- Slow but powerful attacks.
- Has a visible attack wind-up.

### Mimic
Treasure disguised as a chest.

- Appears during exploration.
- Initiates combat when approached.
- Provides valuable loot when defeated.

## 5.3 Enemy Attack Telegraphing

Enemies must communicate their upcoming actions.

Examples:
- Red warning icon: Incoming physical attack.
- Purple warning icon: Incoming magical attack.
- Skull icon: Special attack.
- Shield icon: Defensive stance.

Players should have a reasonable opportunity to react using the matching board.

---

# 6. PLAYER HEALTH AND SURVIVAL

## 6.1 Health System

The player has a maximum health value.

Health decreases when enemies successfully attack.

Health can be restored through:
- Food matches.
- Potions.
- Healing relics.
- Rest rooms.
- Certain character upgrades.

## 6.2 Lantern Energy

Lantern energy is a unique survival mechanic.

The lantern protects the player from the dungeon's darkness.

Lantern energy gradually decreases during an expedition.

When energy reaches zero:
- The player begins receiving darkness penalties.
- Enemy attacks become more dangerous.
- Certain special tiles become harder to generate.

Players can restore lantern energy by:
- Matching lantern tiles.
- Finding lantern fuel.
- Defeating specific enemies.
- Discovering special rooms.

Lantern energy creates an additional resource-management decision beyond health.

It should be tuned carefully so it does not overwhelm the matching gameplay.

## 6.3 Death

When player health reaches zero, the expedition ends.

The player loses most unbanked expedition loot.

However, certain discoveries and progression rewards are retained.

Death should feel like a setback rather than a complete loss of progress.

---

# 7. ROGUELITE EXPEDITION SYSTEM

## 7.1 Expedition Structure

Each expedition consists of multiple dungeon floors.

Each floor contains:
- Enemy encounters.
- Random rewards.
- Possible treasure rooms.
- Environmental hazards.
- Optional encounters.
- Exit to the next floor.

The dungeon should progressively increase in difficulty.

## 7.2 Dungeon Biomes

Initial planned biomes:

**The Forgotten Halls**
- Introductory dungeon.
- Skeletons and basic monsters.
- Stone corridors and abandoned rooms.

**The Rotting Caverns**
- Poisonous environments.
- Mutated creatures.
- Environmental hazards.

**The Ashen Crypt**
- Undead enemies.
- Cursed tiles.
- Strong magical enemies.

**The Hollow Throne**
- Late-game dungeon.
- Elite enemies.
- Powerful bosses.
- High-value rewards.

Each biome introduces new enemy types, visual themes and encounter mechanics.

## 7.3 Dungeon Route Selection

After completing an encounter, players can select their next destination.

Possible room types:

| Room | Function |
|---|---|
| Combat | Standard enemy encounter |
| Elite | Strong enemy with better rewards |
| Treasure | Loot and equipment |
| Merchant | Purchase supplies |
| Rest | Recover health |
| Event | Random encounter |
| Boss | Major combat encounter |

The player should see possible room types before choosing a route.

This creates risk-versus-reward decisions.

## 7.4 Extraction System

Players can choose to extract after reaching designated extraction points.

Extraction allows players to secure collected resources.

Continuing deeper offers greater rewards but increases the risk of losing unbanked loot.

This mechanic should create meaningful tension.

---

# 8. RELIC AND EQUIPMENT SYSTEM

## 8.1 Relics

Relics are temporary items acquired during expeditions.

They modify gameplay and create different builds.

Examples:

**Bloodstone**
- Sword matches restore a small amount of health.

**Broken Hourglass**
- Successful combo chains provide additional expedition time.

**Cursed Coin**
- Increases gold rewards but increases enemy damage.

**Frozen Heart**
- Shield matches slow enemy attack cooldowns.

**Arcane Eye**
- Magic matches have an increased chance to trigger special tiles.

**The Last Spark**
- Prevents the first fatal attack during an expedition.

## 8.2 Relic Rarity

Relics have four rarity tiers:

- Common.
- Rare.
- Epic.
- Legendary.

Higher rarity relics provide stronger or more unusual effects.

Relics should encourage different strategies instead of simply increasing damage.

## 8.3 Equipment

Equipment determines the player's starting capabilities.

Equipment categories:

| Equipment | Function |
|---|---|
| Weapon | Attack damage and sword effects |
| Armor | Defense and health |
| Lantern | Darkness resistance |
| Charm | Passive bonuses |

Equipment is selected before starting an expedition.

Some equipment can also be discovered during a run.

## 8.4 Build Variety

Players should be able to create different playstyles.

Examples:

**Warrior Build**
- Strong sword matches.
- High physical damage.
- Heavy attacks.

**Guardian Build**
- Strong shield matches.
- Defensive abilities.
- Counterattacks.

**Arcanist Build**
- Powerful magic matches.
- Elemental damage.
- Special tile generation.

**Survivor Build**
- Healing bonuses.
- Increased lantern efficiency.
- Longer expeditions.

---

# 9. SANCTUARY AND META PROGRESSION

## 9.1 Sanctuary

The Sanctuary is the player's permanent hub between expeditions.

It serves as the main progression and preparation area.

The Sanctuary contains several upgradeable facilities.

## 9.2 Buildings

**Blacksmith**
- Unlock weapons.
- Improve equipment options.
- Unlock new weapon modifiers.

**Alchemist**
- Unlock potions.
- Improve consumable effectiveness.
- Discover new potion recipes.

**Library**
- Unlock new relics.
- Reveal dungeon information.
- Unlock new magical abilities.

**Lantern Workshop**
- Unlock lantern variations.
- Improve lantern starting energy.
- Unlock additional lantern effects.

## 9.3 Meta Progression Philosophy

The game should prioritize unlocking new possibilities rather than giving players unlimited permanent stat increases.

Players should become more versatile as they progress.

Examples:
- Unlock new weapons.
- Discover additional relics.
- Access new dungeon biomes.
- Unlock new starting equipment.
- Discover additional encounters.

This ensures the game remains challenging even after substantial progression.

---

# 10. BOSSES

Bosses should serve as major milestones in each dungeon biome.

Unlike regular enemies, bosses introduce unique mechanics that challenge the player's understanding of matching and resource management.

## 10.1 Initial Bosses

**The Hollow Knight**
- First major boss.
- Heavy physical attacks.
- Defensive armor phases.
- Requires sword and magic combinations.

**The Plague Mother**
- Introduces poisonous board tiles.
- Summons smaller enemies.
- Requires careful board management.

**The Lantern Eater**
- Attacks the player's lantern.
- Drains lantern energy.
- Forces players to balance offense and survival.

**The Forgotten King**
- Final planned boss.
- Multiple combat phases.
- Uses several board-disruption mechanics.
- Requires mastery of combo systems.

Bosses should have:
- Unique introductions.
- Distinct attack animations.
- Telegraph indicators.
- Multiple attack patterns.
- Special victory rewards.

---

# 11. ART DIRECTION AND AUDIO

## 11.1 Visual Style

The game uses a dark fantasy cartoon aesthetic.

The world should feel mysterious and dangerous without becoming excessively realistic or graphically violent.

Visual characteristics:
- Exaggerated character proportions.
- Expressive monster designs.
- Strong silhouettes.
- Rich environmental details.
- Glowing magical effects.
- Dark environments contrasted by warm lantern light.

The visual identity should be recognizable even when viewed at a small mobile screen size.

## 11.2 Color Direction

Suggested palette:

- Deep navy and charcoal for dungeon environments.
- Muted purple for cursed magic.
- Warm orange and gold for lantern light.
- Emerald green for poison.
- Bright red for enemy attack warnings.
- Pale blue for defensive effects.

## 11.3 Audio

Audio should communicate combat events clearly.

Required sounds:
- Tile swapping.
- Successful matching.
- Combo activation.
- Sword attacks.
- Shield blocking.
- Magic spells.
- Enemy attacks.
- Loot collection.
- Boss introductions.
- Dungeon transitions.

Music should be atmospheric, with increasing intensity during boss fights.

---

# 12. USER INTERFACE

## 12.1 Main Menu

Contains:
- Continue.
- Start Expedition.
- Sanctuary.
- Equipment.
- Relics Collection.
- Settings.

## 12.2 Dungeon HUD

The dungeon screen should contain:

**Top section**
- Player health.
- Lantern energy.
- Expedition timer.
- Current floor.
- Current enemy health.

**Center section**
- Enemy character and animations.
- Matching board.
- Combat effects.

**Bottom section**
- Current relics.
- Available consumables.
- Combo meter.
- Pause button.

## 12.3 Shop UI

The Sanctuary shop allows players to acquire:
- Cosmetic skins.
- Lantern appearances.
- Weapon appearances.
- Optional premium currency.
- Optional adventure content.

Purchases must not be required to complete the game.

---

# 13. ECONOMY AND MONETIZATION

The game should be designed so that its core gameplay is enjoyable without spending money.

Possible monetization:

**Cosmetics**
- Character outfits.
- Weapon appearances.
- Lantern skins.
- Special effects.

**Remove Ads**
- Removes forced advertisements.
- Keeps optional rewarded advertisements available.

**Premium Currency**
- Purchases cosmetic content.
- Used for optional customization.

**Optional Rewarded Advertisements**
- Earn additional resources.
- Obtain an optional post-run reward.
- Receive a bonus after a failed expedition.

Avoid selling powerful combat advantages or exclusive gameplay progression that creates pay-to-win mechanics.

Monetization should be finalized based on the selected publishing model and platform requirements.

---

# 14. TECHNICAL REQUIREMENTS

## 14.1 Engine

Unity.

Recommended implementation:
- Unity 2D.
- C#.
- ScriptableObjects for game data.
- Object pooling for frequently spawned objects.
- Event-driven combat architecture.
- Local save system.

## 14.2 Suggested Architecture

**Core Systems**
- GameManager
- ExpeditionManager
- DungeonManager
- CombatManager
- PlayerManager
- EnemyManager

**Matching Systems**
- MatchBoardManager
- TileManager
- MatchDetection
- ComboManager
- SpecialTileManager

**Roguelite Systems**
- RelicManager
- EquipmentManager
- LootManager
- DungeonGenerationManager
- EncounterManager

**Progression Systems**
- SanctuaryManager
- UpgradeManager
- InventoryManager
- SaveManager

**UI Systems**
- MainMenuUI
- DungeonHUD
- InventoryUI
- ShopUI
- ExpeditionResultsUI

## 14.3 Data-Driven Design

Use ScriptableObjects for:
- Tile definitions.
- Enemy configurations.
- Relic definitions.
- Equipment definitions.
- Dungeon biome configurations.
- Encounter definitions.
- Upgrade definitions.

This allows designers to add and balance content without modifying core gameplay code.

## 14.4 Save System

The initial release should support local saving.

Save data should include:
- Player progression.
- Unlocked content.
- Equipment collection.
- Relic collection.
- Sanctuary upgrades.
- Settings.
- Purchase entitlements if applicable.

The save system should use versioning and basic corruption protection.

---

# 15. MVP DEVELOPMENT SCOPE

The first milestone should focus on proving the core gameplay loop.

## Phase 1: Core Prototype

**Goal:** Make matching combat enjoyable.

Features:
- 6 × 5 matching board.
- Sword, shield, magic and food tiles.
- Basic matching rules.
- Combo system.
- One playable character.
- Three basic enemies.
- Basic health system.
- Simple dungeon timer.

Deliverable: A playable combat prototype.

## Phase 2: Complete Dungeon Run

**Goal:** Create a complete playable expedition.

Features:
- Dungeon floor progression.
- Five enemy types.
- One boss.
- Loot collection.
- Expedition timer.
- Player death.
- Expedition results screen.

Deliverable: One complete dungeon run from start to finish.

## Phase 3: Roguelite Systems

**Goal:** Introduce replayability.

Features:
- Relics.
- Equipment.
- Randomized encounters.
- Dungeon room selection.
- Temporary upgrades.
- Different combat builds.

Deliverable: Multiple different runs with meaningful gameplay variation.

## Phase 4: Sanctuary

**Goal:** Introduce persistent progression.

Features:
- Sanctuary hub.
- Three upgradeable buildings.
- Permanent unlocks.
- Relic collection.
- Equipment collection.
- Local save system.

Deliverable: A functional roguelite progression loop.

## Phase 5: Content and Polish

**Goal:** Prepare the game for release.

Features:
- Additional dungeon biomes.
- Additional enemies.
- Additional bosses.
- UI polish.
- Sound effects.
- Music.
- Tutorials.
- Balancing.
- Performance optimization.
- Platform integration.

---

# 16. MVP FEATURE PRIORITIES

| Feature | Priority |
|---|---|
| Match-based combat | Critical |
| Combo system | Critical |
| Enemy attack patterns | Critical |
| Player health | Critical |
| Dungeon timer | Critical |
| Dungeon progression | Critical |
| Loot and rewards | Critical |
| Relic system | High |
| One boss encounter | High |
| Equipment | High |
| Sanctuary | High |
| Save system | High |
| Multiple biomes | Medium |
| Multiple playable characters | Future |
| Daily challenges | Future |
| IAP and advertisements | Future |
| Additional bosses | Future |

---

# 17. DESIGN RISKS AND CONSIDERATIONS

**Matching system complexity**

Too many tile categories can make the board difficult to understand. Start with a small number of core tiles and expand only when necessary.

**Combat pacing**

The game should feel active without making the player feel rushed constantly. Enemy attack timings and the expedition timer need careful balancing.

**Roguelite progression**

Permanent upgrades should not make early content trivial. Focus on variety and unlocks instead of unlimited stat increases.

**Lantern energy**

The lantern mechanic should add tension without becoming another frustrating timer. Its interaction with combat needs playtesting.

**Replayability**

Random room layouts alone are insufficient. Relics, enemies, equipment and encounter combinations must create meaningful differences between runs.

**Mobile accessibility**

If mobile is supported, matching tiles must be large enough for comfortable touch input.

---

# 18. SUCCESS CRITERIA

The game should meet the following goals before expanding its scope:

1. Players understand the matching system without extensive tutorials.
2. Combat feels responsive and satisfying.
3. Different matches produce meaningful gameplay outcomes.
4. Enemy attacks encourage strategic decisions.
5. Players can complete a full expedition.
6. Relics meaningfully change playstyles.
7. Death encourages another attempt instead of discouraging players.
8. Players have clear reasons to unlock additional content.

---

# 19. FINAL GAME VISION

Grimatch aims to combine the accessibility of match-based puzzle games with the depth and replayability of roguelite dungeon crawlers.

The matching board remains the heart of the experience.

Everything else exists to make each match more meaningful.

Players should enter the dungeon looking for treasure, stay because they want to discover what lies deeper, and return because they want to try a different build.

**Core identity:**

A dark fantasy dungeon crawler where every match is a decision, every expedition is a gamble, and every descent brings players closer to the truth behind the darkness.

---

**END OF DOCUMENT**
