# BladeCombo (untested in game)

A hit-combo mod with code-drawn VFX for Blade & Sorcery: Nomad (1.0.x).

Download `BladeCombo-mod.zip` from Releases. Unzip and copy the `BladeCombo` folder to
`Android/data/com.Warpfrog.BladeAndSorcery/files/Mods/`

- Hit enemies within 3 seconds of each other to build a combo. Getting hit resets it.
- From 2 hits you get a light flash, shockwave ring, sparks and a floating number.
- Colors and size step up at 3, 6 and 9 hits.
- Hit an airborne enemy to hold it in the air for 3 seconds.
- Hit it with a downward swing to spike it. It bounces off the ground and floats about a second.
- Hit an enemy lying on the ground to bounce it.
- Slam an enemy with telekinesis to bounce it.
- Uppercut an enemy to launch it about 2 m up, where it hangs for 3 seconds.
- Other hits shove standing enemies back.
- Lightning strike: with the lightning spell selected, hold that hand above your head for half a second, face an enemy, then pull it down. The normal spell is unchanged.
- Hands crackle during a combo: blue, then purple at 5 hits, red at 9.
- Ground bounces throw up rock chunks.
- Only hits made while your hand is swinging near the enemy count, so thrown weapons don't.

No game files are needed to build: `stubs/` holds compile-time declarations. GitHub Actions builds on every push.
