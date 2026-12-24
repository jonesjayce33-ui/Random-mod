# BladeCombo

A hit-combo mod with code-generated VFX for Blade & Sorcery: Nomad (1.0.x).

**Status: source only. It has not been compiled against the game or tested in VR.**

- Land hits within 3 seconds to build a combo; getting hurt resets it.
- Ranks: NICE (x2), BRUTAL (x3), SAVAGE (x6), UNSTOPPABLE (x9).
- Each hit from x2 shows a light flash, shockwave ring, sparks and a floating counter.

## Build (needs a computer)

1. Install the .NET SDK.
2. Create a `refs` folder here. Copy into it `ThunderRoad.dll`, `Unity.TextMeshPro.dll` and the `UnityEngine*.dll`
   files from a game install's `BladeAndSorcery_Data/Managed` folder (PC version, ideally on the 1.0 branch).
3. Run `dotnet build -c Release`. This puts `BladeCombo.dll` in the `BladeCombo` folder.

## Install on Quest

Copy the `BladeCombo` folder (`BladeCombo.dll` and `manifest.json`) to
`Android/data/com.Warpfrog.BladeAndSorcery/files/Mods/`
