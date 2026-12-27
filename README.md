<img align="right" src="art/icon.png" width="144" alt="A mead hall standing on one post">

# OathforgeNoLimitBuild

**One post. An entire mead hall.** Build over a fjord, up through the pines, or out from a cliff. Every connected beam stays blue under the hammer. Cut the last support and the detached section comes down.

**Version 1.0.0** · Valheim · BepInEx · [Build from source](BUILD.md) · [Changelog](CHANGELOG.md)

## How it works

The mod follows physical connections between supporting pieces until it reaches terrain or another solid anchor. A bridge can stand from either bank. A ring of beams floating by itself can't. Normal placement rules, material costs, workbenches, wards, repairs and damage still apply. Connected blue pieces pass the weak-support snow check.

The effect is automatic on new and existing player builds. World-generated ruins keep their normal behavior. No settings, commands or other Oathforge mods are required.

## Install

1. Install BepInExPack Valheim 5.4.2360.
2. With Valheim closed, import `OathforgeNoLimitBuild-1.0.0.zip` in your mod manager or put `OathforgeNoLimitBuild.dll` in `BepInEx/plugins`. Keep only one copy of the mod. GitHub's **Download ZIP** contains source files. To create the installable ZIP, follow the [build guide](BUILD.md).
3. For shared worlds, install the same version on the server or host and every player's client. An unmodded owner can apply normal collapse rules.

**Before removing the mod**, back up your world and reinforce long spans and tall builds. They can collapse when ordinary structural limits return.

## Compatibility

ValheimRAFT keeps control of vehicle-mounted pieces when its vehicle host component is present. Other mods that disable collapse can keep detached sections standing. [Player guide](THUNDERSTORE.md)

## Testing and feedback

Offline tests against Valheim 1.0.32 include a simulated 4,096-piece chain, cutting the last support, competing Harmony patches and vehicle hosts. In-game building and multiplayer have not yet been verified. [Test coverage](BUILD.md#verification)

If a piece behaves unexpectedly, [open an issue](https://github.com/valoathbrothers/Oathforge-No-Limit-Build/issues) with your game and mod versions, a short description of the build and which support you removed.

Free, unofficial Valheim mod developed with AI assistance. Oathforge No Limit Build is independent of Iron Gate.
