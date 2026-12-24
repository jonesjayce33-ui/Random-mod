# BladeCombo (untested in game)

A hit-combo mod with code-drawn VFX for Blade & Sorcery: Nomad (1.0.x).

Download `BladeCombo-mod.zip` from Releases. Unzip and copy the `BladeCombo` folder to
`Android/data/com.Warpfrog.BladeAndSorcery/files/Mods/`

- Hit enemies within 3 seconds of each other to build a combo. Getting hit resets it.
- From 2 hits you get a light flash, shockwave ring, sparks and a floating number.
- Colors and size step up at 3, 6 and 9 hits.
- Any hard hit on an enemy within 2.5 m of you counts.

No game files are needed to build: `stubs/` holds compile-time declarations. GitHub Actions builds on every push.
