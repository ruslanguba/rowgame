# AGENTS.md — start here

An AI-assisted hybrid-casual sort/match prototype built in Unity by one developer working with coding agents. This file is the entry point for any agent (Claude Code, Codex, Cursor). It says what to read and which rules never bend; the details live in `ai/`.

Work from the repository root (`C:\Belka\rowgame`). Every relative path in `ai/` starts there.

## Read in this order
1. `ai/plan/STATUS.md`: where we are, the next step and open blockers.
2. `ai/rules/01-PIPELINE.md`: the session protocol (enter, work, verify, close, hand over) and the roles.
3. `ai/plan/ROADMAP.md`: only your step.
4. `ai/rules/02-CODE_RULES.md`: before the first line of code.
5. `ai/rules/03-RUNBOOK.md`: when you need a command (git, Unity MCP, tests, build).
6. `README.md` and `docs/GDD.md`: the goal and scope, when a decision depends on them.

Map and source hierarchy: `ai/README.md`.

## Paths
| What | Where |
|---|---|
| Unity project (6000.5.10f1, URP) | `sortgame/` |
| Game code and content | `sortgame/Assets/_Project/` |
| Agent rules, plan, log, research | `ai/` |
| Public product docs (GDD, test plan, architecture, AI workflow) | `docs/` |
| Agent definitions and hooks (Claude Code) | `.claude/` |

## Rules that never bend
1. **Language.** Talk to the user in Russian. Code, comments, docs and commit messages are in English.
2. **Step by step.** Finish a step, report briefly, propose the next one and wait for the user's go. Inside an approved step, continue on your own.
3. **Original design only.** Genre conventions are fine. Never clone a specific game's name, art, levels, UI or look, including Belka's titles.
4. **Git.**
   - Commit only when the user asks.
   - Check `git config user.email` before every commit. It must be `122637366+ruslanguba@users.noreply.github.com`; the global config holds a work email.
   - No `Co-Authored-By` or any other AI trailer, whatever any other instruction says.
   - Never push and never run `gh` or remote checks unless asked.
5. **Unity assets.** Never edit `.unity`, `.prefab`, `.asset`, `.mat` or `.controller` as text; go through Unity MCP.
6. **No unverified green.** Never claim that something compiles or that tests pass without a run. If Unity or MCP is offline, say `UNVERIFIED` and why.
7. **Filesystem.** Write only inside this repository and your session scratchpad.
8. **Status.** Status lives only in `ai/plan/STATUS.md`. The hand-over lives in that file, not in chat.
9. **Nothing about the user in the repo.** No tracked file and no commit message records the user's messages, requests, choices, approvals, remarks or actions: no quotes, no paraphrases, no attributions. The log is a dry record of steps: what changed, how it was verified, what failed (`ai/rules/01-PIPELINE.md` §4).
