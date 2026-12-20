# Arboriculteur

Grow ten wild cooking ingredients with Valheim's Cultivator. Crop recipes stay hidden until the boss of their first biome has been defeated in your world. Earlier victories in an existing world count.

## Plant and harvest

Select a crop in the Cultivator's Misc tab. The placement preview marks unsuitable sites and the game gives the reason when you try to plant. Aim at a planted crop to see whether it is growing, ready to harvest or dormant. Use the Cultivator's normal remove control to uproot a crop planted with this mod. Uprooting ends its harvest cycle.

Plant one mushroom in a Bear Cave, Troll Cave or stone shelter. A stone, black marble or grausten roof must provide the game's Shelter coverage at the planting site. Bare ground and solid floors work for mushrooms. If the shelter is lost, the crop goes dormant until it is restored.

Each mushroom planting produces one, two or three separate mushrooms at maturity, with equal odds. Pick them individually and save what you want to replant. The world saves which mushrooms have been picked. The other seven crops stay in place and regrow after harvest. Planting always uses the same item you harvest.

| Crop | Boss | Site | Spacing | First / next harvest | Cost → yield |
| --- | --- | --- | ---: | ---: | ---: |
| Raspberry | Eikthyr | Soil under open sky | 1.5 m | 3 / 4 days | 3 → 2 |
| Red mushroom | Eikthyr | Stone shelter or a Bear or Troll Cave | 0.8 m | 2 days | 1 → 1–3 |
| Dandelion | Eikthyr | Soil | 0.6 m | 2 / 2 days | 2 → 1 |
| Blueberry | The Elder | Soil | 1.5 m | 3 / 4 days | 3 → 2 |
| Yellow mushroom | The Elder | Stone shelter or a Bear or Troll Cave | 0.8 m | 3 days | 1 → 1–3 |
| Thistle | The Elder | Soil | 0.8 m | 3 / 3 days | 2 → 1 |
| Cloudberry | Yagluth | Soil under open sky | 1.2 m | 3 / 4 days | 3 → 2 |
| Fiddlehead | Fader | Ashlands soil away from lava | 1.0 m | 3 / 3 days | 2 → 1 |
| Smoke Puff | Fader | Stone shelter or a Bear or Troll Cave | 0.8 m | 3 days | 1 → 1–3 |
| Lingonberry | Kall Fimbulbringer | Mountain or Deep North soil | 1.2 m | 4 / 5 days | 3 → 2 |

Days refer to the in-game clock. Spacing is measured between plantings. The mushrooms from a single planting grow closer together.

## Installation

Install BepInExPack for Valheim and import the ZIP as a local mod in your mod manager. For manual installation, place `Arboriculteur.dll` in `BepInEx/plugins/Arboriculteur/`. In multiplayer, install the same release on the host or dedicated server and all players' clients because planted crops are saved as shared world objects.

Built against Valheim 1.0.32 and BepInExPack 5.4.2360.

## Changelog

### 1.0.6 (2026-12-20)

- The Cultivator shows crop recipes only after the required boss has been defeated in the current world.

### 1.0.5 (2026-12-13)

- Player weapons and monster attacks can destroy planted crops. Any ripe produce left on the plant drops where it breaks.
- Seedlings gradually grow to full size, a little faster as they approach maturity. Dormant plants pause at their current size, and mature bushes stay full-sized while their berries regrow.

### 1.0.2 (2026-12-06)

- Crop hover text shows the growth, harvest, or dormancy status beside the crop name, in Valheim's usual style. The status replaces the maturity and regrowth countdowns.

### 1.0.1 (2026-12-04)

- Fixed a roof check that could mistake a crop for shelter and pause growth for plants that need open sky.

### 1.0.0 (2026-12-01)

- Added ten plantable wild ingredients to the Cultivator, with crop unlocks tied to boss victories. Mushrooms grow in caves or stone shelters, and berries and other plants regrow after harvest.

## Local build

Set `VALHEIM_DIR` to the Valheim installation and `BEPINEX_DIR` to the active profile's BepInEx folder. Run `make` to build and install into that profile, `make build` for the Release DLL, or `make package` for the tested local ZIP.
