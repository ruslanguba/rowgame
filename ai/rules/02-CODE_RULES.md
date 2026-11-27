# 02 — Code rules and Definition of Done

The style authority for every agent. When code and a rule disagree, the rule wins and the code gets fixed. When a rule turns out wrong, change it here first and log why. Adapted from the author's earlier Unity project conventions, simplified for a small prototype; DI via VContainer (D05).

## 1. Assemblies and layering
One asmdef per folder under `sortgame/Assets/_Project/Scripts/`. An arrow means "may reference". Anything not listed is forbidden.

```
Core        → nothing of ours, no UnityEngine (noEngineReferences: true)
              board model, move rules, win/fail, solver, level data model, deterministic RNG
Meta        → Core                      (no UnityEngine where practical)
              lives timer, wallet/economy, boosters inventory, progress
Services    → Core, Meta, UnityEngine, PrimeTween (fake SDK latency via Tween.Delay only)
              interfaces + fakes: IAds, IIap, IAnalytics, ISaveStorage, IClock, IHaptics, IAudio
Gameplay    → Core, Meta, Services, UnityEngine, Input System, tween package
              board/item views, presenters, input
UI          → Core, Meta, Services, Gameplay (public events/interfaces only), UGUI, TMP, tween package
              screens, HUD, popups, debug panel
Bootstrap   → everything + VContainer   (LifetimeScopes only)
Editor      → Core, Meta, Services, Gameplay, Bootstrap, VContainer, UnityEditor
              (setup tool wires the composition root into the scene; level tools write LevelCatalog; editor-only)
Tests.EditMode → Core, Meta, Services, Gameplay (content gate reads LevelCatalog; editor-only)
```

Rules:
- `Core` and `Meta` are plain C#, testable without the engine. Time comes from `IClock`, randomness from a seeded RNG, persistence from `ISaveStorage`.
- Nothing at runtime references `Bootstrap`; the editor-only `Editor` assembly may (it builds the scene). Every asmdef except `Bootstrap` sets `autoReferenced: false`. Exceptions to this graph are recorded in DECISIONS (D12).
- **DI: VContainer** (D05).
  - Registrations live only in `LifetimeScope` classes under `Bootstrap`: a root scope for app-lifetime services, and a game scope for the level.
  - Plain classes take constructor parameters and never reference VContainer (`Core` and `Meta` must not reference it).
  - MonoBehaviours receive dependencies through `[Inject] public void Construct(...)`, so `Services`, `Gameplay` and `UI` may reference VContainer for the attribute.
  - Register interfaces (`builder.Register<FakeAds>(Lifetime.Singleton).As<IAds>()`); entry points use `RegisterEntryPoint`.
  - No `IObjectResolver.Resolve` outside scopes and factories. No static service locators, no singletons with mutable state.

## 2. Naming
| Thing | Style | Example |
|---|---|---|
| Types, methods, properties, events | PascalCase | `BoardState`, `TryMove`, `IsSolved`, `MoveApplied` |
| Interfaces | `I` + PascalCase | `IAnalytics`, `IClock` |
| Private fields | `_camelCase` | `_wallet` |
| Serialized fields | `[SerializeField] private T _camelCase;` | `[SerializeField] private float _pourDuration;` |
| Constants, static readonly | PascalCase | `MaxLayers` |
| Locals, parameters | camelCase | `movesLeft` |
| Events | past tense, no `On` prefix | `event Action<int> CoinsChanged;` |
| Handlers | `On` + event | `OnCoinsChanged(int coins)` |
| ScriptableObjects | suffix by role: `*Config` (tunables), `*Definition` (identity), `*Catalog` (ordered set) | `EconomyConfig`, `LevelDefinition`, `LevelCatalog` |
| Tests | `Method_Condition_Expected` | `TryMove_OntoDifferentColor_IsRejected` |
| Files | one public type per file, file name = type name | |
| Classes | `sealed` unless something derives from it | |
| Namespaces | `<Root>.<Assembly>[.<Folder>]` = folder path; root chosen at M0 | |

Forbidden: abbreviations (`lvl`, `cnt`), `Manager` for new classes (use `Service`, `Presenter`, `Registry`, `Controller` for input), `Test`/`New`/`Temp` in shipped names.

## 3. Language and comments
- English everywhere in code, logs and docs.
- Comments explain **why**, never what the code already says or what an earlier version did.
- XML `<summary>` on public types and on public members whose name doesn't explain them.

## 4. MonoBehaviours and views
- A MonoBehaviour exists only when something must live on a GameObject (rendering, input, lifecycle, scene references). Logic lives in plain classes.
- Views are passive: they render state and raise input events. Presenters translate between model and view.
- No public fields. `[SerializeField] private` plus a read-only property if needed. Runtime state is never stored in serialized fields.
- No `Find*`, no `GetComponent` in `Update`, no `Camera.main` in hot paths.
- Every `+=` has its `-=` (`OnEnable`/`OnDisable`, or `Construct`/`OnDestroy`).
- Buttons are bound in code by the view. Inspector UnityEvents may only toggle presentation.

## 5. Async and tweens
- Tweens come from one UPM package, chosen at M0 (PrimeTween or LitMotion). Wrap the package behind a tiny internal helper only if a second call style appears.
- No UniTask unless a concrete need appears (record it in DECISIONS). Use callbacks or tween completion handlers otherwise.
- No coroutines for logic. Visual-only coroutines are tolerated but tweens are preferred.
- Anything delayed must survive the object being destroyed: kill its tweens in `OnDestroy`.

## 6. Data
- Levels are data: a `LevelDefinition` asset or JSON produced by the editor generator, validated by the solver. Shipped levels are never edited by hand without re-validation.
- Tunables shared by many objects live in a `*Config` ScriptableObject under `Assets/_Project/Configs/`. Runtime code never mutates an SO.
- No magic numbers in logic: use a named `const`, a serialized field, or a config field. Bare `0`/`1` and loop bounds are fine.
- Persistence goes through `ISaveStorage` (`PlayerPrefsSaveStorage` in production, `InMemorySaveStorage` in tests). UI never touches PlayerPrefs.

## 7. Errors, logging, tests
- Fail loudly at composition time (`Debug.LogError(..., this)` with context) rather than hiding a missing reference behind `if (x == null) return;`.
- Logs start with `[ClassName]`. No debug leftovers in hot paths.
- Tests live in `Assets/_Project/Tests/EditMode/<Module>/<Class>Tests.cs`, use NUnit with Arrange/Act/Assert, test one behaviour each, and use hand-written fakes.
- Every bug fix ships with a test that fails before and passes after.
- The solver test suite runs over **every shipped level**: solvable, min-move count matches the stored value.

## 8. Definition of Done (every roadmap step)
1. Compiles with zero errors and zero new warnings, checked through the Unity console.
2. EditMode tests green, with the count reported. New logic has tests.
3. Visual or scene work: entered Play Mode, no console errors, Play Mode exited, evidence attached (screenshot path or console excerpt).
4. Mobile portrait sanity for UI work: checked at 1080×1920 and at one wide and one tall aspect.
5. WebGL-safe: no VFX Graph, no compute shaders, no system fonts, no threads.
6. Reviewer verdict is `APPROVE` or `APPROVE_WITH_NITS`, with nits logged.
7. `STATUS.md`, `LOG.md` and `ROADMAP.md` updated; commit message proposed.

## 9. Git
- Conventional commits: `feat|fix|refactor|test|docs|chore(scope): imperative summary`. Scope = module (`core`, `solver`, `meta`, `ui`, `levels`, `build`, `ai`).
- One logical change per commit; scene and prefab changes go with the code that needs them. Every commit compiles.
- No AI co-author or attribution trailers.
