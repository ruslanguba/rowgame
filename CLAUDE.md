@AGENTS.md

## Claude Code specifics
- **Subagents** live in `.claude/agents/`: `unity-runner`, `reviewer` and `game-designer`. They are thin wrappers over the roles in `ai/rules/01-PIPELINE.md` §6. Built-in `Explore` covers read-only search.
- **Unity MCP** is configured in `.mcp.json` (`uvx mcpforunityserver==9.7.3`).
  - Load the `unity-mcp-skill` skill before the first MCP call in a session.
  - Read `mcpforunity://instances` and confirm the instance path is `C:/Belka/rowgame/sortgame` before acting. Other Unity projects may be connected on this machine.
- **Filesystem guard:** `.claude/hooks/guard_writes.py` (PreToolUse on Bash and PowerShell). It is registered in `.claude/settings.json` only after the user's OK. Self-test: `python .claude/hooks/guard_writes.py --self-test`.
- **Long files:** use the Write tool, not shell heredocs.
- **Memory:** project facts belong in `ai/`, not in Claude's private memory. The next session may be another tool.
