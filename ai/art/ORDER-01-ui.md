# Art order 01 — UI illustrations for the meta hub (Sandflip)

**For:** an image generator. **From:** the Sandflip prototype (`ai/specs/09-meta-hub.md`).
**Deliver to:** `sortgame/Assets/_Project/Art/UI/` with exactly the file names below. Missing files are fine: the game falls back to its own flat icons.

## Style (applies to every item)
- Casual mobile game illustration, painted, soft and clean, slightly 3D (2.5D), readable at small size.
- World: a warm **sand-and-hourglass workshop**. Materials: warm honey-coloured wood with visible grain, polished brass, clear glass with bright rim highlights, coloured sand (coral red, sky blue, sun yellow, leaf green, violet).
- Light from the **upper left**, soft shadow to the lower right, gentle rim light. Camera slightly from above (about 8°).
- **Transparent background** (PNG with alpha), the object centred, about 8 % empty margin, no cast shadow on the background.
- **No text, no numbers, no letters, no logos, no UI frames, no characters, no brand references.** Original design: do not imitate any existing game.
- Colour palette: warm golds and browns, accents of the five sand colours; avoid pure black outlines (use dark brown, thin).

## Items
| File | Size | What |
|---|---|---|
| `tab_home.png` | 256×256 | A small hourglass with golden sand standing on a round wooden base. Icon for the Home tab. |
| `tab_shop.png` | 256×256 | A small wooden market crate with a brass coin leaning against it. Icon for the Shop tab. |
| `tab_events.png` | 256×256 | A wooden desk calendar block with a brass ring on top and a small star on its face. Icon for the Events tab. |
| `coins_pile.png` | 512×512 | A small pile of shiny gold coins with a few grains of golden sand. |
| `coins_pouch.png` | 512×512 | A leather pouch tied with brass wire, gold coins spilling out. |
| `coins_chest.png` | 512×512 | An open wooden chest with brass corners overflowing with gold coins. |
| `chest_reward.png` | 512×512 | A closed wooden treasure chest with brass straps, glowing light through the seam, a little sand on top (the day-7 reward). |
| `gift_box.png` | 512×512 | A small wooden gift box with a sand-coloured ribbon and bow (free gift). |
| `sand_jar.png` | 512×512 | A round glass jar with a brass screw lid, half full of golden sand with a few coins inside (piggy bank). |
| `sand_jar_full.png` | 512×512 | The same jar, full to the top, coins glinting, a soft glow. |
| `booster_undo.png` | 512×512 | A brass curved arrow looping back around a tiny hourglass (undo). |
| `booster_glass.png` | 512×512 | An empty hourglass glass with a small brass plus sign floating beside it (extra glass). |
| `booster_hint.png` | 512×512 | A glass light bulb with glowing yellow sand inside, brass base (hint). |
| `no_ads.png` | 512×512 | A brass megaphone with a soft red "no" ring across it (no letters). |
| `starter_pack.png` | 512×512 | A bundle: a coin pouch, a light-bulb booster and a small hourglass, tied together with a sand-coloured ribbon. |
| `daily_level.png` | 512×512 | An hourglass in front of a rising sun disc, warm morning light (level of the day). |
| `sprint_flame.png` | 256×256 | A flame made of swirling golden sand grains (win streak). |
| `quest_scroll.png` | 256×256 | A rolled parchment scroll with a brass clasp (daily quests). |

## Acceptance
- Exact file names and sizes; PNG with alpha; no text anywhere.
- One consistent style across all items (generate them as a set if possible).
- The agent checks each delivery against this list (size, alpha, margins) before importing.
