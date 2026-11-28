# Image task: the rest of the UI kit for a mobile puzzle game (order 03, version 2)

Read this whole file before you start, then generate **all 12 images in one go**, in the order given, without stopping and without asking me anything between images. Make several images per reply if you can; if a reply runs out, continue in the next one on your own until item 12 is done.

## Style references: look at them first
These images already exist and define the style. **Every new image must look like it was painted by the same artist, in the same session:**

| Reference | Path in the repository | What to take from it |
|---|---|---|
| Square button tile | `C:\Belka\rowgame\sortgame\Assets\_Project\Art\UI\ui_tile.png` | brass rim, rivets, the depth and gloss of the metal |
| Capsule pill | `C:\Belka\rowgame\sortgame\Assets\_Project\Art\UI\ui_pill.png` | how a stretchable part is painted: grain and soft shading, brass end caps |
| Golden plate | `C:\Belka\rowgame\sortgame\Assets\_Project\Art\UI\ui_tab_active.png` | brass surface, bevel, warm glow |
| Wooden crate with a coin | `C:\Belka\rowgame\sortgame\Assets\_Project\Art\UI\tab_shop.png` | honey wood, chunky rounded shapes, thick dark-brown outline, glossy highlights |
| Gift box | `C:\Belka\rowgame\sortgame\Assets\_Project\Art\UI\gift_box.png` | how colour, ribbon and brass trim are painted |

If you can read files, open these images and use them as visual references. If you cannot, **I attach them to this message**; use the attached images as references. Do not start before you have seen them.

## The style in words
- **Painted, not flat.** Hand-painted casual mobile game art with real volume: every surface has soft light-to-shade gradients, a glossy highlight along the top edge, a darker lower edge, subtle material texture (fine wood grain, faint paper fibre, brushed metal) and a thick, slightly darker outline in dark brown.
- **Never** flat vector fills, never a single solid colour across a face, never clean "UI kit" vector style.
- Materials: honey and walnut wood, cream parchment, polished golden brass, glossy coloured enamel. Light from the upper left, soft shade to the lower right, warm rim light.
- Colours are warm and slightly muted, the way the gift box and the coin are painted: no pure, neon or fully saturated colours.

## Rules for every image
1. **Calm content area:** the centre of every item is evenly lit (no strong glare or ornament in the middle) because the game draws text and icons on it. Soft shading and fine texture are allowed there and expected.
2. **Stretchable items (marked "stretch"):** all decoration (corners, studs, rounded ends, rivets) sits in the corners or at the two ends. Between them, the **painting may vary only across the stretch direction, never along it.** Example: a horizontally stretched button may have a highlight band along its top edge and a darker band along its bottom edge, and fine horizontal grain, but every vertical slice of its middle looks the same. No spots, knots, cracks or single highlights in the middle.
3. **Background: transparent** around the object. If transparency is impossible, a **flat pure magenta (#FF00FF)** background: one solid colour, no shadow on it, no magenta in the object. Never white or grey. Either way the object itself is painted exactly the same.
4. **No text of any kind:** no letters, numbers, labels, logos or watermarks. No icons inside unless an item asks for one.
5. **Original design.** Do not imitate any existing game or brand.
6. **Straight-on view:** facing the camera, edges straight and parallel to the image borders.
7. **Files:** PNG, exactly the file names below, saved to `C:\Belka\rowgame\ai\tmp\art_inbox\` (overwrite the earlier versions). If you cannot write to my computer, give each image as a download with that file name.
8. Above each image write its number and file name. Only after the last image write the summary from "When you finish".

## Items
**1 — ui_card.png** (1024×512, stretch in both directions). A content card: cream parchment face with faint fibre and a soft vignette towards the edges, a rounded honey-wood frame with a glossy top edge, tiny brass studs in the four corners.

**2 — ui_panel.png** (1024×1280, stretch in both directions). A popup window: a chunky rounded walnut frame with glossy highlights and brass corner pieces like the tile's rivets, a large cream parchment centre with faint fibre. No ribbon, no title plate.

**3 — ui_button_green.png** (1024×384, stretch horizontally). A chunky rounded button: glossy leaf-green enamel (muted, like painted metal), a bright highlight band along the top, a darker band along the bottom, a thick polished brass rim like the tile's, a soft raised bevel.

**4 — ui_button_blue.png** (1024×384, stretch horizontally). The same button as item 3 in muted sky-blue enamel.

**5 — ui_button_red.png** (1024×384, stretch horizontally). The same button as item 3 in muted coral-red enamel.

**6 — ui_button_grey.png** (1024×384, stretch horizontally). The same button as item 3 in warm grey-beige enamel with a dull, matte finish: clearly inactive.

**7 — ui_bar_track.png** (1024×128, stretch horizontally). An empty progress bar: a recessed walnut groove with rounded ends, inner shadow at the top, a thin polished brass rim.

**8 — ui_bar_fill.png** (1024×128, stretch horizontally). The filling of that bar: a rounded capsule of glowing golden sand with fine grains, a light band along the top. It fits inside the groove of item 7.

**9 — ui_badge.png** (256×256). A small notification badge: a round glossy coral-red glass gem with a white specular highlight in the upper left, in a thin brass ring. Empty centre.

**10 — ui_node.png** (512×512). A level token for the level map: a chunky round honey-wood disc with visible grain, a glossy polished brass rim, a calm centre (the game draws the level number).

**11 — ui_node_locked.png** (512×512). The same token as item 10, darker and desaturated, with a small painted brass padlock in the centre.

**12 — ui_day_tile.png** (256×320, stretch in both directions). A small calendar tag for one day of the daily reward: a cream parchment card with rounded corners, faint fibre, a soft edge shade and a tiny brass pin at the top centre.

## When you finish
Check that the folder holds the 12 files named above. Then write **"All 12 images are done"** and list any item you could not make, could not save, or are unsure about.
