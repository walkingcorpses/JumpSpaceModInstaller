# Jump Space Mod Installer

One exe that installs and removes our Jump Space mods, with MelonLoader 0.7.5 ready to work. Shown on Nexus Mods beside the mods' own pages.

## Add a mod, or a new version of one

1. Build the mod's own release as always: `release/<version>/pkg/Mods/<file>.dll` and a picture.
2. Add or change its entry in `mods.json`. `name` must be the name in the mod's `MelonInfo`. Raise `installer`.
3. `python tools/build.py` packs, compiles, runs both tests and puts the exe in `release/<installer version>/`.
4. Update `description.bbcode`, then upload **both** to Nexus: the mod on its own page, the installer on its page.

## How it works

- `payload.zip` (made by `build.py`, inside the exe): the official MelonLoader and .NET 6 downloads, the newer Cpp2IL, our mods, pictures, licences. `vendor/` holds the three downloads; `build.py` checks their hashes. They are not in git.
- `src/Core`: finds the game (`GameFinder`), reads mod versions from the DLLs (`MelonInfo`), installs and removes (`Setup`). No window code.
- `src/`: the window. `Ship.cs` turns the starter ship (C-3 Catamaran), drawn with `HoloRaster.cs`, a copy of the file in Holo Glass HUD. `ShipModel.cs` is our own model of it, built by hand from measurements; never put the game's model files in the exe.
- MelonLoader downloads its own Cpp2IL, which cannot read this game, unless `Config.cfg` already names the version it expects. So the installer writes `DumperVersion` there. **A new MelonLoader version can expect another number**: see `_latestVersion` in its `Cpp2IL.cs`, and change `LOADER` and `CPP2IL` in `build.py`.
- The installer never goes online: Nexus only allows that in exe files when it is crucial.

## Tests

- `tests`: installs into and removes from a pretend game folder. `Tests.exe into <folder>` / `outof <folder>` does it with a real copy of the game, `Tests.exe find` prints the game folder it finds.
- `tests-ui`: presses the buttons of the real window, off-screen, and photographs it.

## What is inside the exe

| Part | From | sha256 of the download |
|---|---|---|
| MelonLoader 0.7.5 (Lava Gang, Apache 2.0) | [GitHub release](https://github.com/LavaGang/MelonLoader/releases/tag/v0.7.5), `MelonLoader.x64.zip` | `d9907a43f57b8301e5564273e06c143b2acff10df1dfa3722f07ef7ad628e9fc` |
| .NET 6.0.36 runtime (Microsoft, .NET Library terms) | [Microsoft](https://dotnet.microsoft.com/download/dotnet/6.0), `dotnet-runtime-6.0.36-win-x64.zip` | `c077ccc342c5571ceb7a3c06d1dfbc99b989ed5a6e0f3a0b0b450531c1259615` |
| Cpp2IL (Samboy063, MIT) | [its own GitHub build](https://github.com/SamboyCoding/Cpp2IL/actions/runs/51661816589), net9 win-x64 | `280460f5f499405a524cae98c69f08cb7e9e919642ce0ef9699dcb7fde4cffcc` |
| Holo Glass HUD, Mission Report, Holo Jukebox | [Nexus 50](https://www.nexusmods.com/jumpspace/mods/50), [Nexus 51](https://www.nexusmods.com/jumpspace/mods/51), [Nexus 53](https://www.nexusmods.com/jumpspace/mods/53) | |
| NVorbis 0.10.5 (Andrew Ward, MIT), inside Holo Jukebox | [NuGet](https://www.nuget.org/packages/NVorbis/0.10.5) | |

`tools/build.py` refuses any other download. The mods themselves are not in this repository, so `mods.json` points to folders that you do not have; the installer code is complete.

Some virus scanners report "DLL sideloading". That is how MelonLoader starts: its `winhttp.dll` lies in the game folder and is loaded by the game.

The installer's own code may be read and checked here. All other rights are reserved. The parts by others keep their own licences, see `licences/`.
