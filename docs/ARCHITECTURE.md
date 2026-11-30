# Sandflip: architecture

A small Unity 6 (URP) project. The game is built in layers: a pure C# model, thin views, services behind interfaces, and one composition root. UI, icons and sounds are generated in code at startup; the hourglass shell is a handful of sprite layers rendered in Blender by a script in the repo; the sand is drawn by two shaders. The build ships six small textures and two shaders as its only art assets.

## Modules
One asmdef per folder under `sortgame/Assets/_Project/Scripts/`. An arrow means "references".

```mermaid
flowchart TB
    subgraph EngineFree["engine-free (noEngineReferences)"]
        Core["Core<br/>SandBoard · Materials · GameSession · SandSolver / SolverRun<br/>LevelGenerator · LevelCodec"]
        Meta["Meta<br/>Wallet · Boosters · Lives · Progress<br/>InterstitialPolicy · PlayerProfile · SaveData"]
    end
    Services["Services<br/>IAds/FakeAds · IIap/FakeIap · IAnalytics<br/>ISoundService (procedural + SoundBank) · IHaptics · Save/Clock"]
    Gameplay["Gameplay<br/>BoardView · GlassView · BoardPresenter<br/>PointerInput · SpriteFactory · GameConfig/LevelCatalog/HourglassArt"]
    UI["UI<br/>GameFlow (entry point, navigator) · flows: Level · Win · Loss · Boosters · Ads · Shop · Season · Hub · Tutorial<br/>UiRoot · UiKit · Hub (Shop · Home · Events) · Levels overlay · HUD · Popups · Ad overlay · Debug panel"]
    Bootstrap["Bootstrap<br/>GameCompositionRoot (VContainer LifetimeScope)"]
    Editor["Editor (editor-only)<br/>SetupTool · LevelTools · LevelCurve · ArtTool · BuildTool"]
    Tests["Tests.EditMode<br/>Core + Meta + Services, hand-written fakes"]

    Meta --> Core
    Services --> Meta
    Gameplay --> Services
    UI --> Gameplay
    Bootstrap --> UI
    Editor --> Gameplay
    Tests --> Meta
```

| Module | Responsibility | Unity? |
|---|---|---|
| **Core** | Board rules (pour, flip, win; sand and liquids settle by density), session (move/flip budgets, undo, continue, extra glass), BFS solver on packed glasses, seeded generator, text codec for layouts and move lists | no |
| **Meta** | Coins, boosters, lives on a lazy timer, stars and unlocks, interstitial frequency rules, the save DTO and the resilient save (checksummed records, a backup of the last readable save, a held slot for a newer build's save, legacy migration) | no |
| **Services** | Facades for SDKs a real launch needs, each with a fake: ads, IAP (plus a fulfiller), analytics, sound, haptics, save storage, a debuggable clock | yes |
| **Gameplay** | World-space board: glass views, layout, pour/flip animations, particles, pointer input; config ScriptableObjects | yes |
| **UI** | `GameFlow`, the entry point that builds the flows and routes input to them; one flow per concern (below); every screen built in code with `UiKit` | yes |
| **Bootstrap** | The only place where services are created and wired (VContainer) | yes |
| **Editor** | One-click setup (configs, materials, TMP font, Main scene), level generation and validation, importing the Blender renders, the WebGL build | editor |

## Data flow of one move
```mermaid
sequenceDiagram
    participant P as PointerInput
    participant BP as BoardPresenter
    participant S as GameSession (Core)
    participant V as BoardView
    participant F as LevelFlow
    P->>BP: Tapped(world pos)
    BP->>S: TryApply(Pour a→b)
    S-->>BP: applied (board mutated, moves--)
    BP->>V: PlayPour(...) (input locked)
    V-->>BP: animation done
    BP->>F: TurnFinished (routed by GameFlow)
    F->>S: State? (Won / OutOfMoves / Stuck / Playing)
    F->>F: WinFlow / LossFlow / TutorialGuide: rewards, popups, ads, analytics
```

The model always changes first and the view catches up, so animation bugs cannot corrupt game state. Undo and the extra-glass booster raise `BoardReset`, and the view redraws everything.

## The flows (UI/Flow, D26)
`GameFlow` is the VContainer entry point. In `Start` it creates the screens (`UiRoot`) and then the flows, each with one job and at most eight constructor parameters:

| Flow | Job |
|---|---|
| `LevelFlow` | a campaign attempt: lives at the door, the turn loop, leaving and restarting with their life cost |
| `WinFlow` / `LossFlow` | stars, coins and the win popup, the way on after a win / out of moves, stuck, continues, failing a level |
| `BoosterFlow` | Undo, Extra Glass, Hint from the inventory or for an ad or coins |
| `AdOffers` / `LivesFlow` | rewarded offers, the interstitial after a win, input lock during an ad / the out-of-lives offer |
| `StorePurchases` / `ShopFlow` / `ShopCards` | the store pipeline (catalogue, one purchase at a time, granting) / coin offers, gifts, jar and starter popups / the Shop tab's cards |
| `SeasonFlow` / `EventCards` / `MetaHooks` | the Sand Season / the Events tab and its claims / what the core loop feeds into the meta |
| `HubFlow` / `HomeFlow` | tabs, settings, timers and badges / the sand-art bottle and its chest |
| `SideModes` / `LevelStage` / `TutorialGuide` | the lab and the Level of the Day / putting an attempt on screen and the HUD numbers / the solver-driven hand |
| `SceneBackdrop` / `CoinFlight` / `DebugTools` | camera fit and background / flying coins / the developer panel |

State that several flows read lives in `PlayState`; a counter only one flow needs stays in that flow and is reset on `PlayState.AttemptStarted`. Flows hold direct references along an acyclic graph (a flow is built after the flows it uses); the calls back up that graph (show home, start a level, refresh the HUD, re-present the level's offer) go through `IFlowNavigator`, implemented by `GameFlow`, so no two flows reference each other in a circle; what nearly all of them need (config, profile, screens, sound, haptics, analytics, state, navigator) comes in one `FlowContext`, and everything else is an explicit constructor parameter. The container passes three parameter objects: `BoardRig` (view, presenter, input, camera), `MonetizationServices` (ad and store facades, interstitial policy, debug controls) and `PresentationServices` (UI kit, sprites, sound, haptics).

## How a glass is drawn (2.5D)
A glass is a stack of sprites under one `SortingGroup`, back to front:

| Order | Layer | Source |
|---|---|---|
| 0 | bottom cap (its top face shows through the glass foot) | `hourglass_cap.png` |
| 1 | the sand: one quad, `Hourglass/SandContent` | shader |
| 5–6 | glass shell, brass posts | `hourglass_glass.png`, `hourglass_posts.png` |
| 6–7 | top collar (the mouth's rim), lid | `hourglass_collar.png`, `hourglass_lid.png` |

- **Blender, scripted.** `tools/blender/render_hourglass.py` builds the hourglass from the same profile curve as the game, renders each layer headless (Cycles) at 200 px per unit with an ortho camera tilted 8° down, so Blender units equal world units. The bottom cap and the collar are holdouts for the glass, posts and mask, which makes the back-to-front order above correct. `Hourglass > Art > Use Rendered / Use Procedural Hourglass` switches between the renders and the procedural fallback.
- **The sand is a shader, not sprites.** `GlassView` keeps one slot per unit (colour, amount 0..1, amount still above the neck) and pushes cumulative heights and colours through a `MaterialPropertyBlock` every frame. `SandContent.shader` computes the glass profile itself and draws: layer boundaries as front arcs of tilted circles, the top surface as an ellipse, side light following the profile, a heap while sand lands, a free surface that slumps to the angle of repose when the glass tilts, the tongue of sand running to the lip during a pour, the flow through the neck after a flip, and the stream falling from the mouth to the sand.
- **The stream between glasses** is a `LineRenderer` along the grains' ballistic arc, shaded by `SandStream.shader` (grains running down, frayed edges). Its head grows from the source's lower lip; the target's sand only rises once the stream reaches it, and the turn ends after the tail has fallen in.
- **Pours open the lids.** Each lid hinges on the side away from the other glass and swings past upright, so neither hangs in the stream. Flips keep them closed.

## Key decisions
Full records are in `ai/plan/DECISIONS.md`.
- **VContainer**, with factory lambdas for engine-free classes. Their constructors are called directly, so IL2CPP stripping cannot break injection. `link.xml` keeps our assemblies whole.
- **2.5D on a 2D pipeline (D15, D17).** Static parts are pre-rendered, moving sand is a shader; gameplay, animation and the solver never touch 3D.
- **UI is built in code.** `UiKit` builds every screen, and `SpriteFactory` draws signed-distance sprites (icons, rounded panels, the fallback hourglass) at startup. The scene contains only the camera, the board, input and the composition root, and an editor menu creates it. No prefab or scene file is ever edited by hand, and every change to the UI is a reviewable C# diff.
- **Audio: synthesised, with three authored clips.** `ProceduralSoundService` synthesises every sound at startup; a `SoundBank` swaps in three short CC0 clips (lids, landing sand). The board raises cues when its animation reaches a moment (`LidMoved`, `StreamStarted`, `StreamLanded`, `NeckFlowStarted`) and the presenter plays sounds from them, so sound follows what the player sees (D18).
- **The solver is a product feature, not just a test.** It sets each level's move limit (minimum + slack), drives the tutorial hand (it always points at the next optimal move) and powers the Hint booster. It searches packed glass codes (~150k states/s in the editor), and the catalog stores one shortest solution per level, so a hint on that path is a lookup (D19). Off the path, `HintFinder` advances a resumable search (`SolverRun`) about 8 ms per frame, because one search can take over a second and WebGL has only the main thread; any move cancels it (D28).
- **Density (spike, D20, spec 08).** Colour ids 11–14 are liquids: sand rests in landing order, water under oil. A pour must land on the floor or on its own colour, so water can slide under oil to reach water; flips reverse the sand and let liquids float back. The five lab levels live in their own catalog, behind the DEV panel, outside progression and economy.
- **WebGL-safe by construction:** no VFX Graph or compute; particles use Shuriken; a TMP dynamic font asset is built from LiberationSans (Latin and Cyrillic); the Canvas Scaler is 1080×1920 with match = width; Gzip with decompression fallback for GitHub Pages.

## Testing
- 243 EditMode tests cover the board rules, the session (win, out of moves, undo, continue, extra glass), the solver (minimum moves, path replay, node budget), generator determinism, the codec, wallet, lives timer (including a clock moving backwards), stars, the interstitial policy, the meta hub (calendar, quests, jar, sprint, daily level, gifts, offers, shelf) and its purchases, and the save round trip.
- A size gate (`CodeSizeTests`, D25) fails on a file over 400 lines, a body over 40 (methods, constructors, operators, accessors, lambda members) or a constructor over 8 parameters, and on any file it cannot read with balanced braces; code that broke a limit before the rule is listed in `CodeSizeDebt` and may only shrink.
- `Hourglass > Levels > Validate All` re-solves every shipped level and fails if a level is unsolvable or its stored minimum is wrong; the `ShippedLevelsTests` suite does the same in the test run.
- Visuals are checked in Play Mode: DEV > "Board speed" slows the board to 0.25x or 0.1x, or pauses it, while the UI keeps running.
