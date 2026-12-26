# Cursed Knight

<p align="center">
  <img src="docs/cursed-knight/title.gif" width="100%" alt="Cursed Knight — Title Screen">
</p>

A dark fantasy deck-building roguelike developed solo by **Alejandro Cruz-Garcia** in **Unity 6.6 and C#**.

Build your deck, collect powerful Relics, and navigate branching encounters while balancing limited Energy against the power and consequences of Corruption.

**Version:** v1.0.0 · **Status:** Released

## Gameplay

- **Strategic Card Combat** — Manage Energy across Attack, Defense, Utility, and Power cards while adapting to enemy intentions.
- **Corruption System** — Harness powerful cards at the cost of accumulating Corruption, triggering Curse Surge and obscuring enemy intent values.
- **Deck Building** — Expand your deck through card rewards, remove unwanted cards, and independently upgrade individual card copies.
- **Relic Synergies** — Discover 15 unique Relics that influence combat and enable different builds.
- **Branching Progression** — Navigate three Acts through interconnected Battles, Elites, Rest Sites, and Boss encounters.
- **Dynamic Enemy Behavior** — Encounter enemies with distinct attack patterns, summoning abilities, counterattacks, support actions, and multi-phase behavior.
- **Checkpoint System** — Save and resume runs while preserving your deck, upgrades, Relics, player state, and map progression.

## Combat

Every turn requires balancing offense, defense, and resource management. Enemy intents reveal upcoming actions, allowing players to anticipate threats and plan their strategy.

Corruption introduces an additional layer of risk. Powerful cards can provide immediate advantages while creating consequences that persist throughout the run.

<p align="center">
  <img src="docs/cursed-knight/dark-pact.gif" width="800" alt="Cursed Knight — Act III Combat">
</p>

| Act I — Forgotten Crypt | Act II — Corrupted Wilds |
| :---: | :---: |
| ![Forgotten Crypt](docs/cursed-knight/crypt.webp) | ![Corrupted Wilds](docs/cursed-knight/wilds.webp) |

## Deck Building and Progression

After completing encounters, players can acquire new cards and Relics to strengthen their build. Each card offers different opportunities for synergy, resource management, and combat strategy.

Players can also skip card rewards to maintain a smaller, more consistent deck.

<p align="center">
  <img src="docs/cursed-knight/card-rewards.gif" width="800" alt="Card Reward Selection">
</p>

### Map and Rest Sites

Choose your route through branching encounters and prepare for increasingly difficult enemies.

At Rest Sites, players must choose between recovering health, removing a card, or upgrading an existing card.

| Branching Map | Rest Site |
| :---: | :---: |
| ![Branching Map](docs/cursed-knight/map.webp) | ![Rest Site](docs/cursed-knight/rest.webp) |

## Engineering Highlights

Cursed Knight was developed as a solo project, with an emphasis on modular gameplay systems, data-driven architecture, runtime state management, and reusable components.

| System | Implementation |
| --- | --- |
| **Card Architecture** | ScriptableObjects define shared card data while persistent runtime instances maintain independent upgrades and mutable state for each card copy. |
| **Combat Sequencing** | Coroutine-based action resolution coordinates enemy animations, damage timing, status triggers, death handling, and player input restrictions. |
| **Enemy AI** | Fixed-pattern and weighted-random action selection with validation, dynamic intent generation, and phase-based action replacement. |
| **Status Effect System** | Manages combat modifiers, effect duration, stacking behavior, and turn-based effect resolution. |
| **Relic System** | Trigger-based effects modify gameplay through combat events and persistent run progression. |
| **Run Persistence** | JSON serialization reconstructs runtime state using stable Card, Relic, and Map Node IDs while separating temporary combat state from persistent progression. |
| **Reusable UI** | Shared card viewers support deck inspection, combat piles, card removal, upgrades, confirmation, and side-by-side previews. |
| **Player Preferences** | Independent settings persistence manages audio, graphics, accessibility, and gameplay preferences. |

## Technology

| Category | Technology |
| --- | --- |
| Game Engine | Unity 6.6 |
| Programming Language | C# |
| Rendering | Universal Render Pipeline (URP) |
| User Interface | Unity UI (uGUI), TextMeshPro |
| Data Architecture | ScriptableObjects |
| Action Sequencing | Coroutines |
| Data Persistence | JSON Serialization |
| 2D Artwork and UI Design | Inkscape |
| Version Control | Git, GitHub |

## Saving and Accessibility

Run progression is saved through checkpoints between encounters. Leaving during combat resumes from the last completed checkpoint.

Additional settings include:

- Configurable audio levels
- Graphics and display settings
- Reduce Motion
- Optional End Turn confirmation
- Persistent player preferences

## Development

Cursed Knight is my first independently released game, developed from initial concept through release.

The project provided hands-on experience in gameplay programming, software architecture, enemy AI, procedural progression, user interface development, data persistence, game balancing, and 2D asset creation.

### Development History

| Version | Milestone | Status |
| --- | --- | --- |
| v0.1.0 | Playable Prototype | Complete |
| v0.2.0 | Combat Foundation and Enemy Systems | Complete |
| v0.3.0 | Combat Polish | Complete |
| v0.4.0 | Run Progression | Complete |
| v0.5.0 | Relics and Card Upgrades | Complete |
| v0.6.0 | Run Data and Persistence | Complete |
| v0.7.0 | Presentation | Complete |
| v1.0.0 | Official Release | Released |

## Developer

**Alejandro Cruz-Garcia**

Solo Game Developer and Computer Science Student  
San Francisco State University

---

*Developed in Unity and C#.*