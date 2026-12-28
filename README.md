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
- `src/`: the window. `Ship.cs` turns the starter ship (C-3 Catamaran), drawn with `HoloRaster.cs` of Holo Glass HUD. `ShipModel.cs` is our own model of it, built by hand from measurements; never put the game's model files in the exe.
- MelonLoader downloads its own Cpp2IL, which cannot read this game, unless `Config.cfg` already names the version it expects. So the installer writes `DumperVersion` there. **A new MelonLoader version can expect another number**: see `_latestVersion` in its `Cpp2IL.cs`, and change `LOADER` and `CPP2IL` in `build.py`.
- The installer never goes online: Nexus only allows that in exe files when it is crucial.

## Tests

- `tests`: installs into and removes from a pretend game folder. `Tests.exe into <folder>` / `outof <folder>` does it with a real copy of the game, `Tests.exe find` prints the game folder it finds.
- `tests-ui`: presses the buttons of the real window, off-screen, and photographs it.
