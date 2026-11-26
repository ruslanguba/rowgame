# STATUS — the only carrier of status

Rewritten completely at the end of every session (`ai/rules/01-PIPELINE.md` §5). Keep it short; history goes to `LOG.md`.

## Where we are

| Field | Value |
|---|---|
| In progress | M4: reviewer pass on the code, then fixes; WebGL build |
| Last closed step | M3.5 (meta, stubs, analytics, debug panel), 2026-11-26 |
| Next step | **Apply the reviewer's findings**, then **M4.3 WebGL build** (`Hourglass > Build > WebGL`) |
| Blockers | **WebGL Build Support module is not installed** in Unity 6000.5.10f1 (`BuildPipeline.IsBuildTargetSupported` = false). The user installs it (Unity Hub > Installs > Add modules > WebGL), or approves the agent installing it. |
| HEAD | `4cd5c27` on `main` (local, unpushed; origin has only `6df1b06`) |
| Left uncommitted | README.md, docs/AI_WORKFLOW.md, the WebGL template, BuildTool, plan updates: to commit after the review fixes |
| Session | 2026-11-26, Claude Code (desktop), orchestrator, autonomous mode (D07) |

## How to continue
- **Playable now:** open `sortgame/Assets/_Project/Scenes/Main.unity` and press Play. The DEV tab opens the debug panel. 79/79 EditMode tests are green, 30 levels are validated.
- **Next action:**
  1. read the reviewer report;
  2. fix BLOCKING and SHOULD items;
  3. re-run tests;
  4. commit;
  5. build WebGL once the module exists;
  6. size report into LOG;
  8. gif into `docs/media/`.
- **Do not:**
  - run long synchronous editor commands through MCP (D10);
  - run `Hourglass > Levels > Validate All` through MCP: it is synchronous, so use the `ShippedLevelsTests` test job instead;
  - name new files `*LifetimeScope.cs` (VContainer overwrites them);
  - edit `.unity`/`.asset` as text: use the `Hourglass > Setup` menus;
  - stop MCP server processes (refused as destructive).

## Known environment facts
- The global git email is a work address. The repo-local identity is set; check it before every commit.
- `core.autocrlf=false` and `core.eol=lf` are set repo-locally.
- The MCP screenshot tool sometimes leaves Play Mode paused: call `EditorApplication.isPaused = false` after a capture.
- The editor runs throttled when unfocused, so Play Mode checks through MCP are slow (a few fps).
- Game View is set to a custom "Portrait 1080x1920" size.
