# Grimatch

Grimatch is a single-player, dark fantasy match-based dungeon crawler built with Unity. Play as the Lantern Keeper, matching tiles to fight enemies, survive the darkness, and collect treasure during dungeon expeditions.

## Play in your browser

**[Play Grimatch](https://jameroluke.github.io/Grimatch/)**

The browser edition uses HTML, CSS, and JavaScript. Open [`docs/index.html`](docs/index.html) to play the local copy in a browser. GitHub Pages serves the same files from `docs/` with no build step.

## How to play

1. Choose a route into the dungeon.
2. Click or tap a tile, then an adjacent tile to swap them, or drag a tile toward its neighbor.
3. Match at least three identical tiles in a horizontal or vertical line to trigger their effects.
4. Balance attacks, defense, and healing while watching your health, lantern energy, and expedition timer.
5. Explore further, face the boss, or extract when available. Start another run with **New Expedition** on the results screen.

| Tile | Effect |
| --- | --- |
| Sword | Physical attacks |
| Shield | Armor |
| Magic | Magical attacks |
| Food | Restore health |
| Gold | Collect gold |

Larger matches and cascades strengthen your actions. Special tiles include bombs, lightning, and lanterns to help clear the board and restore lantern energy.

## Run locally in Unity

1. Clone or download this repository.
2. Open the project through Unity Hub using **Unity 6000.3.19f1**.
3. Allow Unity to import assets and resolve packages.
4. Open `Assets/Scenes/GameScene.unity` and press **Play**.

The project uses the **Input System Package (New)**.

## Project documents

- [Game Design Document](Grimatch-GDD.md)
- [Development Phases](Grimatch_Development_Phases.md)

Grimatch is under active development; the design documents also describe planned features.
