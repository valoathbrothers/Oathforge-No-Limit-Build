# Build Oathforge No Limit Build 1.0.0

## Requirements

- Windows x64 and PowerShell 7
- Visual Studio 2022 Build Tools with the Roslyn C# compiler
- A local copy of Valheim with its managed reference libraries
- BepInExPack Valheim 5.4.2360, including HarmonyX 2.9.0
- Python 3 x64 for testing and packaging. The package builder uses the existing icon. Only regenerating the artwork requires Pillow and NumPy.

## Build

Run from the source root. The defaults use the standard Steam installation, Visual Studio Build Tools and the Thunderstore BepInExPack cache. The build does not download dependencies, launch Valheim or install anything.

```powershell
.\build.ps1 -Package
```

To use different local references, pass their full paths.

```powershell
.\build.ps1 -Game 'D:\SteamLibrary\steamapps\common\Valheim' -Core 'D:\Tools\BepInEx\core' -Python 'python' -Package
```

Use `-Csc` to select a different Roslyn compiler. With no switches the script builds only the DLL. With `-Test` it also runs the offline checks. With `-Package` it tests, assembles the ZIP and checks the contents against the local files.

| Output | Purpose |
| --- | --- |
| `build/OathforgeNoLimitBuild.dll` | Manual installation |
| `dist/Oathforge_No_Limit_Build-1.0.0.zip` | Mod manager or Thunderstore |
| `build/CheckSupport.exe` | Test runner only. Keep it outside the game. |

The install ZIP contains the DLL under `BepInEx/plugins` and four root files. The package builder uses [THUNDERSTORE.md](THUNDERSTORE.md) as the player-facing README.

## Verification

The release build passed 919 offline checks using Valheim 1.0.32, BepInEx 5.4.23.6 and HarmonyX 2.9.0. The harness runs in a separate Mono process and supplies stand-ins for native Unity calls. The tests load the compiled plugin and isolate the game's collapse decision from scene simulation.

- [Support and color](tests/CheckSupport.cs) covers the plugin identity, nine materials, player attribution, raw support, ownership changes, unloading and reloading.
- [Contact tests](tests/ContactsFixture.cs) cover a single loose piece, a closed ring, multiple supports, losing and restoring the last connection, terrain changes, dense contacts, an active-area boundary and a 4,096-piece chain.
- [Compatibility](tests/Compatibility.cs) checks competing Harmony patches in both loading orders, independent cleanup and simulated vehicle hosts. Third-party plugins are not required for the tests.

Real physics, rendering, multiplayer, other mod combinations and performance on large builds need in-game verification. Test in a disposable world. Check a tall tower and a diagonal bridge, then remove one support and the final support. Confirm detached sections fall and connected ones stay blue. Reload the area and repeat with a second player.

## Reference checksums

These SHA-256 values identify the reviewed build. Different compilers or local references can change the bytes.

| File | SHA-256 |
| --- | --- |
| `OathforgeNoLimitBuild.dll` | `01BA2776047C143CD42CDF1C5394882A73AB88DC2D8FE471BE5D8C74F8E0E25D` |
| `Oathforge_No_Limit_Build-1.0.0.zip` | `122B3CFBE339C54EB122CD8EF68A0545777218D9AAE06A57B3834E627FE59F7F` |
