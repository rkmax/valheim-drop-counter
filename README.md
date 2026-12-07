# DropCounter

Valheim's rare drops are not pure luck. For any drop at 30% or less (trophies, Hexen moulds and the like) the game keeps a hidden countdown of kills, and the item drops when it reaches zero. This mod shows you that countdown.

## How it works

- Press `F10`, or the **Drop counter** button in the inventory, to open the list. `Esc` closes it.
- **Drops** says on which kill the item comes: `next kill`, `in 4 kills`. `1-40` means the countdown hasn't started yet: your first kill picks a random number in that range.
- **Kills since** and **Drops seen** count your kills and drops since you installed the mod.
- Search by item or creature. Untick **Only started counters** to see every rare drop.

The countdown is saved with your character.

## Playing with others

Only the player whose game runs a creature rolls its drops, and only that player's countdown moves. A kill your friend's game runs doesn't move yours. The item still drops for everyone to pick up.

- Over the health bar of a creature with a rare drop you see whose game runs it: `Hexen [you]`, `Hexen [Bjarki]`, `[server]` (in Spanish: `[tú]`, `[servidor]`).
- When one of them dies in another player's game, a message tells you your countdown didn't move.

## Install

Only you need it, nothing on the server. Needs [BepInExPack Valheim](https://thunderstore.io/c/valheim/p/denikson/BepInExPack_Valheim/).

Download `DropCounter-<version>.zip` from [Releases](../../releases), then:

- **r2modman / Thunderstore Mod Manager:** Settings > Import local mod, pick the zip.
- **Manual:** copy `plugins/DropCounter.dll` from the zip into `BepInEx/plugins` of your Valheim folder.

Settings: `BepInEx/config/rkmax.dropcounter.cfg` (`ToggleKey`, `ShowOwnerTag`, `ShowNotYoursMessage`).

## Build

```sh
dotnet build src/DropCounter -c Release -p:Deploy=true   # close the game first
```

Valheim installed somewhere else: add `-p:ValheimDir=<path to Valheim>`. `scripts/package.sh` needs bash (Linux, macOS or WSL).

## More mods

Part of [NO fun mods](https://rkmax.github.io/valheim-no-fun-mods/), the index of my Valheim mods: each one removes something the game makes you suffer.

## Credits

Original mod: made from scratch, not based on or inspired by any other mod.

## License

[MIT](LICENSE)
