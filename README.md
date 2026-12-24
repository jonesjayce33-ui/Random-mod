# BladeCombo (not yet fully tested in game)

A combat combo mod for Blade & Sorcery: Nomad (1.0.x).

## Install
Download `BladeCombo-mod.zip` from Releases, unzip it, and copy the `BladeCombo` folder to
`Android/data/com.Warpfrog.BladeAndSorcery/files/Mods/` (delete the old copy first).

## Moves
Punches, kicks and weapon hits chain together. Repeating the exact same move adds nothing.

| Finisher | How |
|---|---|
| Cyclone Kick | punch, punch, kick |
| Rising Dragon | punch, punch, uppercut |
| Breaker | kick, kick (two different kicks) |
| Flurry | four punches, alternating hands |
| Meteor | third hit or later, downward on an airborne enemy |

- Uppercut launches. Airborne hits keep the enemy up. A downward hit spikes and bounces it.
- Telekinesis slams also bounce.
- Lightning strike: with the lightning spell selected, hold that hand above your head for half a second, face an enemy, pull down.

## Settings
Edit `config.txt` in the mod folder. Changes are picked up within 5 seconds.

## Architecture
| File | Job |
|---|---|
| `ComboScript.cs` | entry point, listens for damage, feedback |
| `Attacks.cs` | which hand or foot hit, and in which direction |
| `ComboEngine.cs` | chains, repetition, difficulty, finishers (no game code) |
| `Combat.cs` | stagger, knockdown, juggle, bounce, finisher motion |
| `Lightning.cs`, `LightningSpell.cs` | lightning strike |
| `Vfx.cs`, `MoreVfx.cs` | effects drawn in code |
| `Config.cs` | settings file |

`stubs/` holds compile-time declarations, so no game files are needed to build. The mod patches nothing and overrides no game data, which helps it sit alongside other combat mods.

## Limits
- No new stagger animations (needs Unity assets): a short animation slowdown plus knockback is used.
- The camera is never shaken (motion sickness); the edge flash shakes instead.
- Settings are a text file, not an in-game menu.
