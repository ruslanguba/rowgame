# STATUS — the only carrier of status

Rewritten completely at the end of every session (`ai/rules/01-PIPELINE.md` §5). Keep it short; history goes to `LOG.md`.

## Where we are

| Field | Value |
|---|---|
| In progress | — |
| Last closed step | M0.1 Environment check and repo layout (2026-11-26) |
| Next step | **M0.2 Choose the concept.** Start with `ai/research/2026-11-26-concepts.md`; the user picks one. |
| Blockers | The concept choice is the user's (recommendation: Hourglass Sort). |
| HEAD | `30fcfd2` on `main` (`6df1b06` is on origin; `30fcfd2` is local, unpushed) |
| Left uncommitted | `sortgame/Packages/manifest.json` and `packages-lock.json` (the Unity MCP package, waiting for a verified connection); `.mcp.json`; the whole agent workspace (`AGENTS.md`, `CLAUDE.md`, `.claude/`, `ai/`), waiting for the user's review. |
| Session | 2026-11-26, Claude Code (desktop), orchestrator |

## How to continue
- **Done:**
  - environment checked;
  - repo root moved to `C:\Belka\rowgame`, the Unity project now lives in `sortgame/`;
  - the template commit was rebuilt as `30fcfd2`;
  - agent workspace written;
  - market scan and three concepts in `ai/research/`.
- **Next action:**
  1. the user chooses a concept;
  2. verify Unity MCP (`03-RUNBOOK.md` §2);
  3. commit the MCP package and the agent workspace when the user says so;
  4. start M0.3 setup.
- **Do not:**
  - put `.claude/settings.local.json` or `ai/tmp/` in git;
  - re-add `--offline` or an absolute `uvx` path to `.mcp.json`: the file is public and must work on other machines.

## Known environment facts
- The global git email is a work address. The repo-local identity is set; check it before every commit.
- The global `core.autocrlf=true` is overridden repo-locally to `false`.
- Unity template bloat to remove at M0.3: `com.unity.ai.assistant`, `ai.inference`, `ai.navigation`, `collab-proxy`, `multiplayer.center`, `visualscripting`, `com.unity.pipeline`; also `Assets/TutorialInfo/` and `Assets/Readme.asset`.
