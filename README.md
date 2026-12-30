# DR3 First Person

[简体中文](README.zh-CN.md) · [Download for Windows x64](https://github.com/Nxxccl/DR3-FirstPerson/releases/latest)

Press **P** to play **Dead Rising 3: Apocalypse Edition** in first person on foot. Press it again to return to the original camera. Each launch starts in third person.

This unofficial ReShade add-on follows the player's eye position while smoothing head movement. It keeps the game's aiming controls, adjusts the view for the Tactical Axe and Riot Shield and Baton, and gives helmets extra clearance during sprints. Vehicles, cutscenes, grabs and knockdowns use the game's camera. First person resumes when normal movement returns.

## Gameplay screenshots

| Standing still | Walking | Sprinting |
| --- | --- | --- |
| [![Standing in the garage](standing.jpg)](standing.jpg) | [![Walking toward the garage exit](walking.jpg)](walking.jpg) | [![Sprinting down the street](sprinting.jpg)](sprinting.jpg) |

Click any screenshot for the full frame. Driving uses the original chase camera. First person returns automatically on foot.

## Install or update

**v1.2.0 updates the installer and keeps the v1.1.0 camera plug-in.** If v1.1.0 is already installed, no reinstall is needed. Setup uses native Windows buttons and starts in the system language. The top-right menu switches between Simplified Chinese, Traditional Chinese, English, Japanese, Korean, Russian, French, German, Spanish and Brazilian Portuguese without losing the selected folder. Hover over the folder field to see the full path.

Close the game. Download **DR3-FirstPerson-v1.2.0-Setup.exe** from [Releases](https://github.com/Nxxccl/DR3-FirstPerson/releases/latest), check the detected game folder and click **Install** or **Update / Repair**. Use **Browse…** to select `deadrising3.exe` if needed. Press **P** on foot in single player. This replaces F11.

Setup uses .NET Framework 4.8 and recognizes PC build 1.0.0.6. If ReShade is missing it downloads the full add-on build of ReShade 6.8.0 from [reshade.me](https://reshade.me/), verifies SHA-256 and installs only the x64 runtime. Existing compatible installations work offline. For custom add-on paths, unknown files or conflicting graphics components, use the manual instructions below. **Uninstall** keeps ReShade, presets and other mods.

## Manual ZIP installation

1. Close the game. Install [ReShade with full add-on support](https://reshade.me/#download) for `deadrising3.exe`. Choose the DirectX 10/11/12 option. If the correct ReShade build is already installed, keep it. No shader packs are required.
2. Download **DR3-FirstPerson-v1.2.0-win64.zip** from [Releases](https://github.com/Nxxccl/DR3-FirstPerson/releases/latest). GitHub's automatic source archives are for building the project.
3. Extract **DR3View.addon64** next to `deadrising3.exe` in a standard ReShade installation. If ReShade uses a custom add-on directory, put the file there instead. Keep one copy.
4. Start the game, load a single-player save, stand on foot and tap **P** without any modifier keys.

To uninstall, close the game and remove `DR3View.addon64`. No changes to game files or saves are needed.

## Compatibility and limitations

- Tested with the Windows x64 PC build **1.0.0.6** and ReShade **6.8.0** with full add-on support. Other builds are unverified. The add-on checks the executable name, window class and expected game code before enabling its hooks.
- Designed for single player. Co-op is unsupported.
- Heavy attacks with some weapons can briefly switch to third person. The game controls the camera during rolls, grabs, knockdowns, driving and cutscenes.
- This uses the existing third-person animations. Large equipment can still obstruct the view, especially **Mecha Dragon**. Switch manually with P when using it. Looking down or standing close to a wall can expose clipping.
- The original aiming logic is unchanged. At short range the crosshair and impact point may differ. Other camera mods may conflict.
- If P does nothing, check the ReShade overlay's **Add-ons** tab for **DR3 First Person**. Look for `DR3 First Person 1.1.0 ready` in `ReShade.log`. An unrecognized build stays in third person. If another tool uses P, resolve that conflict first.

## Build from source

Use Visual Studio 2022 with **Desktop development with C++**, a Windows SDK and CMake 3.24 or later. Run these commands from the source directory in a VS developer shell. The first configure downloads pinned archives of MinHook 1.3.4 and the ReShade 6.8.0 SDK and verifies their SHA-256 hashes.

```powershell
cmake -S . -B build -G "Visual Studio 17 2022" -A x64
cmake --build build --config Release
ctest --test-dir build -C Release --output-on-failure
cmake --install build --config Release --prefix build/package
```

The Windows installer is in `build/Release`. The manual package files are in `build/package`. CTest uses synthetic camera and inventory samples. It does not launch the game.

## License

[MIT](LICENSE) © 2026 Nxxccl. See [third-party notices](THIRD-PARTY-NOTICES.txt) for MinHook, HDE and the ReShade SDK. The game and ReShade runtime are separate downloads. This project is independent of Capcom.

## Star History

<a href="https://www.star-history.com/?repos=Nxxccl%2FDR3-FirstPerson&amp;type=date&amp;legend=top-left">
  <picture>
    <source media="(prefers-color-scheme: dark)" srcset="https://api.star-history.com/chart?repos=Nxxccl/DR3-FirstPerson&amp;type=date&amp;theme=dark&amp;legend=top-left" />
    <source media="(prefers-color-scheme: light)" srcset="https://api.star-history.com/chart?repos=Nxxccl/DR3-FirstPerson&amp;type=date&amp;legend=top-left" />
    <img alt="Star History Chart for Nxxccl/DR3-FirstPerson" src="https://api.star-history.com/chart?repos=Nxxccl/DR3-FirstPerson&amp;type=date&amp;legend=top-left" />
  </picture>
</a>
