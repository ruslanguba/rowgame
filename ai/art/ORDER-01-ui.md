# Art order 01 — UI illustrations for the meta hub (Sandflip)

**For:** an image generator. **From:** the Sandflip prototype (`ai/specs/09-meta-hub.md`).
**Deliver to:** `sortgame/Assets/_Project/Art/UI/`, exactly the file names below. Missing files are fine: the game keeps its own flat icons for anything not delivered.
**Version 2 (2026-11-28):** matched to the finished hub; every item names the place in the game it replaces.
**ChatGPT version:** `ai/art/ORDER-01-chatgpt.md` is the same order as one self-contained instruction to paste into a ChatGPT chat (24 requests: the 256-px icons come as 2×2 sheets the agent slices). Downloads go to `ai/tmp/art_inbox/` under any names; the agent identifies, keys, slices, renames and imports them.

## How to run it
1. **Style sheet first.** Generate item 0 (one image with six sample objects). Pick the best one and use it as the style reference (image prompt / style reference / same seed) for everything else. Send the chosen sheet back with the batch.
2. **Then the items by priority:** P1 makes the hub look finished; P2 replaces the remaining placeholder icons; P3 is for the store page and the README.
3. **Size:** generate at 1024×1024 (or the generator's square default). The agent scales down to the sizes in the table; do not upscale small outputs.
4. **Background:** transparent PNG if the generator supports it. If not, a **flat pure magenta background (#FF00FF)** with no gradient, no shadow on it and no magenta in the object; the agent keys it out. Never white or grey: the glass highlights are white.
5. **One object per image**, centred, about 10 % empty margin on every side, nothing cut by the frame.

## Style block (paste at the start of every prompt)
> Casual mobile game icon, painted 2.5D illustration, soft and clean, readable at small size. A warm sand-and-hourglass workshop: honey-coloured wood with visible grain, polished brass, clear glass with bright rim highlights, coloured sand in coral red, sky blue, sun yellow, leaf green and violet. Light from the upper left, soft shade to the lower right, gentle warm rim light, camera slightly from above (about 8 degrees). Thin dark-brown outlines, never pure black. One object, centred, no text, no letters, no numbers, no logos, no UI frame, no characters, no brand. Original design, not in the style of any existing game.

Add to the end of every prompt: **"transparent background"** (or **"on a flat pure magenta #FF00FF background"**).

## Items

### 0. Style sheet
| File | Prompt (after the style block) |
|---|---|
| `style_sheet.png` | A neat row of six small objects on a plain background, evenly spaced: a small hourglass with golden sand, a gold coin, a leather coin pouch, a wooden gift box with a sand-coloured ribbon, a glass jar with a brass lid half full of golden sand, a glass light bulb with glowing yellow sand inside. |

### P1 — the hub looks finished
| File | Size | Replaces in the game | Prompt (after the style block) |
|---|---|---|---|
| `tab_shop.png` | 256 | Shop tab (cart icon) | A small wooden market crate with a brass coin leaning against it. |
| `tab_home.png` | 256 | Home tab (drop icon) | A small hourglass with golden sand on a round wooden base. |
| `tab_events.png` | 256 | Events tab, "Daily" side button | A wooden desk calendar block with a brass ring on top and a small golden star on its face. |
| `coin.png` | 256 | Coin counter, coin prices, rewards | A single shiny gold coin, slightly tilted, with an engraved hourglass on its face. |
| `heart.png` | 256 | Lives counter | A glossy coral-red heart made of glass, filled with red sand. |
| `star.png` | 256 | Stars counter, level stars | A plump golden star with a soft shine and a few sand grains on it. |
| `coins_pile.png` | 512 | Free gift, "100 coins" rewards | A small pile of shiny gold coins with a few grains of golden sand. |
| `coins_pouch.png` | 512 | "Pouch of Coins" IAP | A leather pouch tied with brass wire, gold coins spilling out. |
| `coins_chest.png` | 512 | "Chest of Coins" IAP | An open wooden chest with brass corners overflowing with gold coins. |
| `chest_reward.png` | 512 | Day-7 reward, full-bottle chest | A closed wooden treasure chest with brass straps, warm light glowing through the seam, a little sand on the lid. |
| `gift_box.png` | 512 | Free gift card | A small wooden gift box with a sand-coloured ribbon and bow. |
| `sand_jar.png` | 512 | Sand Jar card and side button | A round glass jar with a brass screw lid, half full of golden sand with a few coins inside (a piggy bank). |
| `sand_jar_full.png` | 512 | Sand Jar ready to break | The same jar, full to the top, coins glinting, a soft golden glow around it. |
| `booster_undo.png` | 512 | Undo booster (shop and level) | A brass curved arrow looping back around a tiny hourglass. |
| `booster_glass.png` | 512 | Extra Glass booster | An empty hourglass glass with a small brass plus sign floating beside it. |
| `booster_hint.png` | 512 | Hint booster | A glass light bulb with glowing yellow sand inside and a brass base. |
| `starter_pack.png` | 512 | Starter offer card, popup and "Offer" side button | A bundle: a coin pouch, a light-bulb booster and a small hourglass, tied together with a sand-coloured ribbon. |
| `no_ads.png` | 512 | No Ads IAP | A brass megaphone with a soft red ring and slash across it. |
| `daily_level.png` | 512 | Level of the Day card | An hourglass in front of a rising sun disc, warm morning light. |
| `sprint_flame.png` | 256 | Sand Sprint card | A flame made of swirling golden sand grains. |
| `quest_scroll.png` | 256 | Daily quests (bonus card) | A rolled parchment scroll with a brass clasp. |

### P2 — the remaining placeholder icons
| File | Size | Replaces in the game | Prompt (after the style block) |
|---|---|---|---|
| `levels_map.png` | 256 | "Levels" side button (opens the level path) | A small unrolled parchment map with a dotted path winding between tiny hourglass markers. |
| `settings_gear.png` | 256 | Settings button | A brass cog wheel with a small hourglass in its centre. |
| `workshop_kit.png` | 512 | "Workshop kit" (3 of each booster) | A small open wooden toolbox holding a light bulb with yellow sand, a tiny empty hourglass glass and a brass curved arrow. |
| `booster_pack.png` | 512 | "Booster Pack" IAP | A bundle of three boosters tied with ribbon: a light bulb with yellow sand, a small empty glass, a brass curved arrow. |
| `quest_pour.png` | 256 | Quest "Pour sand N times" | A small hourglass glass tipped over, a ribbon of coral-red sand pouring from its lip. |
| `quest_flip.png` | 256 | Quest "Flip a glass" | A small hourglass upside down, two curved brass arrows circling it. |
| `quest_win.png` | 256 | Quest "Win N levels" | A small golden trophy cup filled with sand. |
| `quest_stars.png` | 256 | Quest "Win with 3 stars" | Three small golden stars in a slight arc. |
| `quest_fill.png` | 256 | Quest "Fill N glasses" | A small glass filled to the top with one colour of sky-blue sand, a tiny sparkle on the rim. |
| `quest_booster.png` | 256 | Quest "Use 2 boosters" | A small glass light bulb with yellow sand and a tiny brass arrow beside it. |

### P3 — store page and README (optional)
| File | Size | Use | Prompt (after the style block) |
|---|---|---|---|
| `app_icon.png` | 1024, **opaque** | App icon, README | A single hourglass tilted mid-flip, coral red and sky blue sand inside, on a warm honey-gold rounded-square background with a soft glow. No text. Fill the whole square (no transparency). |
| `key_art.png` | 1920×1080, **opaque** | README banner, store feature graphic | A cosy wooden workbench at dusk with a row of glass hourglasses filled with coloured sand layers, one glass pouring a stream of sand into another, warm bokeh lights in the background. Leave the left third calm for a title added later. No text. |
| `hub_background.png` | 1080×2400, **opaque** | Hub backdrop (behind the tabs) | A softly blurred warm workshop wall at dusk: wooden shelves with glass bottles of layered coloured sand, a warm lamp glow at the top fading to soft coral at the bottom. Low detail and low contrast so white cards stay readable on top. No objects in the centre. |
| `sand_bottle_glass.png` | 512×800 | Glass overlay on the Home bottle (optional) | An empty clear glass bottle with a rounded rectangular body, short neck and cork, front view, only rim highlights and reflections, the inside fully transparent so coloured sand drawn behind it shows through. Body about 84 % of the width, neck about one third of the width. |

## Acceptance (the agent checks every file before wiring it)
- Exact file name; PNG; transparent or flat #FF00FF background (P3 opaque where marked).
- No text, letters or numbers anywhere; no logos or likeness of an existing game.
- One consistent style across the batch (the chosen style sheet).
- Object centred with margin; readable at 96 px for 256-px items and at 160 px for 512-px items.
- The agent keys out magenta, trims or pads to the target size, imports the sprites (`Hourglass > Art`), and the game falls back to its procedural icon for any file that is missing or rejected.

## Later orders
- `ORDER-02-chatgpt.md`: painted frames (tile, pill, tab bar, active tab).
- `ORDER-03-chatgpt.md`: the rest of the kit (cards, popup window, buttons, bars, badge, level tokens, calendar tag).
- `ORDER-04-chatgpt.md`: small button glyphs (play, close, retry, plus, check, watch-an-ad). `ArtIds.ForIcon` maps each procedural icon kind to its picture, so a delivered glyph replaces its placeholder everywhere at once.
