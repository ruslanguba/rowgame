# ai/ — the agents' working base

This folder is how the game gets built: the rules agents follow, the plan, the status, the session log, and the research behind product decisions. It is committed on purpose. The process is part of the portfolio, and every claim in `docs/AI_WORKFLOW.md` should be traceable to a file here.

```
ai/
  README.md               this map
  rules/
    01-PIPELINE.md        session protocol: enter, work, verify, close, hand over; roles; stop conditions
    02-CODE_RULES.md      code conventions and the Definition of Done
    03-RUNBOOK.md         commands: git, Unity MCP, tests, solver, WebGL build, gh-pages
  plan/
    ROADMAP.md            milestones M0–M4 with steps, checkboxes and time budget
    STATUS.md             the only carrier of status: where we are, next step, blockers, hand-over
    LOG.md                one entry per session: times, agent vs user work, bugs, decisions
    DECISIONS.md          ADR-lite: decision, alternatives, why
  research/               market scans and concept proposals
  specs/                  short design specs for non-trivial modules (NN-kebab-title.md)
  reviews/                reviewer reports (YYYY-MM-DD-scope.md)
  tmp/                    scratch: screenshots, probes (git-ignored)
```

## Source hierarchy (when two files disagree)
2. `plan/BRIEF.md`: amendments first, then the original brief.
3. `plan/DECISIONS.md`.
4. `docs/GDD.md`, once the concept is chosen, for anything about the game itself.
5. `rules/*`.
6. Everything else.

`STATUS.md` reports state; it decides nothing. A disagreement between a lower and a higher source is fixed in the lower one, and noted in `LOG.md`.

## What is not a source
- `research/*`: inputs to decisions, which can go stale.
- `reviews/*`: they report defects and decide nothing.
- `tmp/*`.
