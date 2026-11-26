# Sandflip: architecture

A small Unity 6 (URP) project. The game is built in layers: a pure C# model, thin views, services behind interfaces, and one composition root. Everything visual (sprites, UI, sounds) is generated in code at startup, so the build ships almost no assets.

## Modules
One asmdef per folder under `sortgame/Assets/_Project/Scripts/`. An arrow means "references".

```mermaid
flowchart TB
    subgraph EngineFree["engine-free (noEngineReferences)"]
        Core["Core<br/>SandBoard · GameSession · SandSolver<br/>LevelGenerator · LevelCodec"]
        Meta["Meta<br/>Wallet · Boosters · Lives · Progress<br/>InterstitialPolicy · PlayerProfile · SaveData"]
    end
    Services["Services<br/>IAds/FakeAds · IIap/FakeIap · IAnalytics<br/>ISoundService (procedural) · IHaptics · Save/Clock"]
    Gameplay["Gameplay<br/>BoardView · GlassView · BoardPresenter<br/>PointerInput · SpriteFactory · GameConfig/LevelCatalog"]
    UI["UI<br/>GameFlow (state machine) · UiRoot · UiKit<br/>Map · HUD · Popups · Ad overlay · Debug panel"]
    Bootstrap["Bootstrap<br/>GameCompositionRoot (VContainer LifetimeScope)"]
    Editor["Editor (editor-only)<br/>SetupTool · LevelTools · LevelCurve"]
    Tests["Tests.EditMode<br/>Core + Meta, hand-written fakes"]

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
| **Core** | Board rules (pour, flip, win), session (move/flip budgets, undo, continue, extra glass), BFS solver, seeded generator, text codec for layouts | no |
| **Meta** | Coins, boosters, lives on a lazy timer, stars and unlocks, interstitial frequency rules, the save DTO | no |
| **Services** | Facades for SDKs a real launch needs, each with a fake: ads, IAP (plus a fulfiller), analytics, sound, haptics, save storage, a debuggable clock | yes |
| **Gameplay** | World-space board: glass views, layout, pour/flip animations, particles, pointer input; config ScriptableObjects | yes |
| **UI** | `GameFlow`, the game's state machine, plus every screen built in code with `UiKit` | yes |
| **Bootstrap** | The only place where services are created and wired (VContainer) | yes |
| **Editor** | One-click setup (configs, TMP font, Main scene), level generation and validation menus | editor |

## Data flow of one move
```mermaid
sequenceDiagram
    participant P as PointerInput
    participant BP as BoardPresenter
    participant S as GameSession (Core)
    participant V as BoardView
    participant F as GameFlow
    P->>BP: Tapped(world pos)
    BP->>S: TryApply(Pour a→b)
    S-->>BP: applied (board mutated, moves--)
    BP->>V: PlayPour(...) (input locked)
    V-->>BP: animation done
    BP->>F: TurnFinished
    F->>S: State? (Won / OutOfMoves / Stuck / Playing)
    F->>F: rewards, popups, ads, analytics
```

The model always changes first and the view catches up, so animation bugs cannot corrupt game state. Undo and the extra-glass booster raise `BoardReset`, and the view redraws everything.

## Key decisions
Full records are in `ai/plan/DECISIONS.md`.
- **VContainer**, with factory lambdas for engine-free classes. Their constructors are called directly, so IL2CPP stripping cannot break injection. `link.xml` keeps our assemblies whole.
- **UI and art are built in code.** `UiKit` builds every screen, and `SpriteFactory` draws signed-distance sprites (hourglass, icons, rounded panels) at startup. The scene contains only the camera, the board, input and the composition root, and an editor menu creates it. No prefab or scene file is ever edited by hand, and every change to the UI is a reviewable C# diff.
- **Procedural audio.** `ProceduralSoundService` synthesises short clips at startup, so there are zero audio files in the WebGL download.
- **The solver is a product feature, not just a test.** It sets each level's move limit (minimum + slack), drives the tutorial hand (it always points at the next optimal move) and powers the Hint booster at runtime.
- **WebGL-safe by construction:** no VFX Graph or compute; particles use Shuriken; a TMP dynamic font asset is built from LiberationSans (Latin and Cyrillic); the Canvas Scaler is 1080×1920 with match = width; Gzip with decompression fallback for GitHub Pages.

## Testing
- 50+ EditMode tests cover the board rules, the session (win, out of moves, undo, continue, extra glass), the solver (minimum moves, path replay, node budget), generator determinism, the codec, wallet, lives timer (including a clock moving backwards), stars, the interstitial policy and the save round trip.
- `Hourglass > Levels > Validate All` re-solves every shipped level and fails if a level is unsolvable or its stored minimum is wrong.
