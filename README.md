<img align="right" src="art/icon.png" width="144" alt="A mead hall standing on one post">

# Oathforge No Limit Build

**One post can hold up an entire mead hall.**

Build a tower above the pines, a longhouse on a cliff, or a bridge across a fjord. Every connected beam stays blue under the hammer, no matter how high or far you build.

**Version 1.0.0** · Valheim · BepInEx · [Build from source](BUILD.md) · [Changelog](CHANGELOG.md)

## How it works

**Keep one connection to solid ground.** A bridge anchored on both banks stays up if you remove one end. Cut the last connection to terrain or another solid anchor and the detached span collapses. A floating ring of beams can't support itself.

Normal placement rules, material costs, workbenches, wards, repairs and damage still apply. Connected blue pieces pass the weak-support snow check.

The effect is automatic on new and existing player builds. World-generated ruins keep their normal behavior. No settings, commands or other Oathforge mods are required.

## Install

Close Valheim and install BepInExPack Valheim 5.4.2360. Choose one installation method.

- **Mod manager** — Import `OathforgeNoLimitBuild-1.0.0.zip` into your Valheim profile.
- **Manual install** — Place `OathforgeNoLimitBuild.dll` in `BepInEx/plugins`.

Keep only one copy of the mod. GitHub's **Download ZIP** contains the source code. Follow the [build guide](BUILD.md) to create the installable package.

**Multiplayer** — Install the same version on the server or host and every player's client. An unmodded owner can apply normal collapse rules.

**Before removing the mod**, back up your world and reinforce long spans and tall builds. They can collapse when ordinary structural limits return.

## Compatibility

ValheimRAFT keeps control of vehicle-mounted pieces when its vehicle host component is present. Other mods that disable collapse can keep detached sections standing. [Player guide](THUNDERSTORE.md)

## Testing and feedback

Offline tests against Valheim 1.0.32 include a simulated 4,096-piece chain, cutting the last support, competing Harmony patches and vehicle hosts. In-game building and multiplayer have not yet been verified. [Test coverage](BUILD.md#verification)

If a piece behaves unexpectedly, [open an issue](https://github.com/valoathbrothers/Oathforge-No-Limit-Build/issues) with your game and mod versions, a short description of the build and which support you removed.

Free, unofficial Valheim mod developed with AI assistance. Oathforge No Limit Build is independent of Iron Gate.
