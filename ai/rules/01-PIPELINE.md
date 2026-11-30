# 01 — Pipeline: how an agent works on this project

One session = one or more roadmap steps, run by an orchestrator (the main agent the user talks to). The protocol is tool-agnostic. Claude Code adds subagent files that wrap the roles in §6.

## 1. Enter a session
1. **Start from the repository root** `C:\Belka\rowgame` and check with `Get-Location` / `pwd`.
2. **Read `ai/plan/STATUS.md`**: "Where we are", "Next step", "Blockers". If the next step is unclear, the previous session left a defect; fix the hand-over first, not the code.
3. **Check the repo:** `git log -3 --oneline`, `git status --short`. An uncommitted change not listed under "Left uncommitted" in STATUS means **stop and ask the user**: you don't know whose work it is.
4. **Check Unity:** read `mcpforunity://instances` and confirm the path is `C:/Belka/rowgame/sortgame`. If Unity is offline, take only static steps (docs, specs, research) and mark code `UNVERIFIED`.
5. **Read only your step** in `ai/plan/ROADMAP.md`, plus `02-CODE_RULES.md` before code.
6. **Write "In progress: `<step>`, `<date time>`, `<tool/agent>`"** into STATUS **before** the first edit. A broken session must leave a trace.

## 2. Work
- Small, verifiable increments. After every script change: compile → console → tests (`03-RUNBOOK.md` §3).
- Scenes, prefabs and assets change only through Unity MCP.
- A question only the user can answer (gameplay feel, scope, deleting content, money) goes to the user, not into a guess. Record it under "Blockers" if it stops the step.
- Non-trivial module (new interfaces, solver, economy model): write a short spec in `ai/specs/NN-title.md` first. Skip specs for small, obvious code.

## 3. Verify
A step is verified when its Definition of Done in `02-CODE_RULES.md` §8 holds, **with evidence from a run**: console output, test counts, a screenshot in `ai/tmp/` for visual work. "Should work" is not evidence.

## 4. Close a step
1. Run the `reviewer` role on the diff (§6). Fix everything BLOCKING; record NITS as debt in LOG.
2. Tick the step in `ROADMAP.md`.
3. Append to `LOG.md` (format in that file): a dry record of the step, namely what changed, how it was verified, what failed and how it was found by a check. Nothing about the user goes into `LOG.md`, `DECISIONS.md`, `STATUS.md`, `docs/` or commit messages: no quotes, no paraphrases, no record of the user's requests, choices, approvals or remarks (AGENTS.md rule 9).
4. Record decisions in `DECISIONS.md`.
5. Propose a conventional commit message. Commit only when the user says so (`03-RUNBOOK.md` §1).

## 5. Hand over (end of every session)
Rewrite the "Where we are" block of `STATUS.md` completely:

| Field | Content |
|---|---|
| Last closed step | id and date |
| Next step | id and where to start: a file or a command |
| Blockers | or "none" |
| HEAD | commit hash and branch at the end of the session |
| Left uncommitted | what and **why**; "nothing" is an answer too |
| Session | date, tool, agent |

Then "How to continue": what is in progress and exactly where (file and line, or command), the next concrete action, and **what not to do**, i.e. dead ends found along the way.

The last line to the user in chat repeats "next step: `<id>`, start with `<file or command>`", but the hand-over lives in the file.

## 6. Roles
Roles are procedures, not tool features. In Claude Code each role has a thin wrapper in `.claude/agents/`. Without subagents, the orchestrator runs the procedure itself in a separate pass.

**Orchestrator** (the main session). Keeps the goal and the roadmap, talks to the user, writes code, tests and docs, runs the other roles, accepts or rejects their reports, keeps STATUS, LOG and DECISIONS. Writing code itself is deliberate: for a prototype of this size, handing small modules off costs more context than it saves.

**`unity-runner`.** Compiles, runs named EditMode/PlayMode tests and editor commands through Unity MCP, does scene/prefab/settings edits from an exact task, and returns a compressed result. It doesn't fix `.cs` "to make it build" and doesn't decide whether a red test is acceptable. Purpose: compile → log → test cycles produce kilobytes of noise and about ten meaningful lines, and only those ten lines should reach the orchestrator.

**`reviewer`.** Runs once per step on the finished diff and checks it against `02-CODE_RULES.md` and the Definition of Done. Read-only; returns `VERDICT: APPROVE | APPROVE_WITH_NITS | REQUEST_CHANGES` with ranked findings (`path:line`, failure, fix). It doesn't fix anything. Purpose: it didn't write the code, so it has no memory of "how I meant it" and catches the forgotten magic number, the leaked subscription, the untested branch.

**`game-designer`.** Product and design work: GDD sections, core loop, difficulty curve, level parameters, economy numbers (prices, rewards, lives, booster grants), ad and IAP placement, the test plan with CPI/CTR/IPM and D1/D3/D7 targets, and the analytics event schema. It writes only under `docs/` and `ai/research/` and reasons from data and genre practice, never from one game it copies. Purpose: this is the R&D product skill the role is hired for, and it deserves its own careful pass, separate from implementation.

Adding a role needs a reason recorded in `DECISIONS.md`: a recurring task that pollutes the main context or needs an independent view.

### Task card (orchestrator → role)
```
TASK: <step id + short name>
GOAL: <one sentence: what is true afterwards>
CONTEXT: <files, spec, known traps>
SCOPE: <what may be touched>   OUT OF SCOPE: <what may not>
ACCEPTANCE: <checkable criteria>
REPORT: <the role's report format>
```
Every report ends with a status line: `COMPILE`, `RUN`, `SMOKE`, `VERDICT`, or `UNVERIFIED: <reason>`. A report without one is not accepted.

## 7. Stop conditions
Stop and ask the user when:
- the repo has unexplained uncommitted changes, or HEAD differs from STATUS;
- a step would delete content, change scope, or alter how the game feels;
- the same step fails review twice;
- Unity MCP points at a different project;
- a rule here conflicts with the user's latest instruction (the user wins; then fix the rule).
