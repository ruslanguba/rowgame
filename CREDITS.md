# Credits

## Audio
Three short clips replace procedural sounds (`sortgame/Assets/_Project/Audio/`, listed in `SoundBank.asset`). All are **CC0 1.0** (public domain); credit is given anyway. Each was cut, faded and converted to mono 22.05 kHz with `tools/blender/cut_sound.py`.

| Clip | Used for | Source | Author | Licence |
|---|---|---|---|---|
| `lid_open.wav` | a lid hinging open | `switch17.wav` from [51 UI sound effects (buttons, switches and clicks)](https://opengameart.org/content/51-ui-sound-effects-buttons-switches-and-clicks) | Kenney | CC0 1.0 |
| `lid_close.wav` | a lid dropping shut | `switch_003.ogg` from [Interface Sounds](https://opengameart.org/content/interface-sounds) | Kenney | CC0 1.0 |
| `sand_land.wav` | the stream landing on sand | the first step of `sand_footsteps_0.mp3` from [Water splash and sand footsteps](https://opengameart.org/content/water-splash-and-sand-footsteps) | Peludo | CC0 1.0 |

Every other sound (taps, the pour hiss, the neck trickle, chimes, coins, fanfare) is synthesised at startup by `ProceduralSoundService`.

## Art
- The hourglass layers are rendered by `tools/blender/render_hourglass.py`, written for this project.
- UI illustrations in `sortgame/Assets/_Project/Art/UI/` (shop items, rewards, boosters, tabs, quest icons, the hub backdrop), the app icon and the key art in `docs/media/` were generated with **ChatGPT image generation** (OpenAI) from the project's own order (`ai/art/ORDER-01-chatgpt.md`): original prompts, no reference images of other games. Cut, keyed and sized by `tools/art/process_ui_art.py`.
- Panels, buttons, every icon not covered above and the fallback hourglass are drawn in code (`SpriteFactory`); they also stand in for any illustration that is missing.
- Font: Liberation Sans (SIL Open Font License 1.1), shipped with TextMesh Pro.

## Packages
VContainer (MIT), PrimeTween (see the licence in its package), MCP for Unity (MIT, editor only).
