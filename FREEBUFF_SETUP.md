# Freebuff Setup — Blind Protocol (Windows + Unity 6)

## 1. Open the correct project

1. Install/update **Freebuff Desktop** from https://freebuff.com/ and sign in.
2. Select the actual Unity project root: the folder containing `Assets/`, `Packages/`, and `ProjectSettings/`. Do not open only the folder containing these handoff documents.
3. Enable **Project instructions** for this project. Freebuff Desktop has this setting disabled by default; without it, root `AGENTS.md` may be ignored.
4. Confirm the root `AGENTS.md` is visible to the agent.
5. Use **Build** mode for implementation. Plan mode is read-only.
6. Keep Git enabled and review every diff. Freebuff Desktop runs commands with your Windows user permissions; selecting a folder is not an OS sandbox.

Official guides: https://docs.freebuff.page/getting-started/ · https://docs.freebuff.page/project-rules/ · https://docs.freebuff.page/working-with-the-agent/

## 2. Skills

Skills are reusable instruction sets; they do not add Editor tools by themselves.

1. Open Freebuff's **Skills** area/settings and inspect which project-level skill management is available in the installed version.
2. Create or register one project skill named **Blind Protocol Unity Sprint**, using `FREEBUFF_PROJECT_SKILL.md` as its full instruction content.
3. If Freebuff offers an existing Unity 6 / C# / URP skill, inspect its contents before enabling it. Prefer one useful Unity skill over installing many overlapping skills.
4. Do not assume Claude Code or Codex plugin manifests are compatible. Do not spend sprint time installing a large community skill bundle.
5. If project-level skill registration is not exposed in this version, keep `FREEBUFF_PROJECT_SKILL.md` in the project and rely on `AGENTS.md`; do not invent a CLI command or claim a skill was installed.

Freebuff documents account skills and project skills, managed through its own settings/configuration. They provide instructions, not new tools: https://docs.freebuff.page/working-with-the-agent/

## 3. Unity MCP — recommended integration

Use **MCP for Unity by CoplayDev** only if it is not already installed. It is free/open source (MIT) and advertises Unity Editor tools for scenes, GameObjects, assets, scripts, tests, profiling and builds. It supports Unity 6. It is an additional Unity package, so inspect the manifest and Git status before adding it.

Official project: https://github.com/CoplayDev/unity-mcp

### Install inside Unity

1. Open the Unity project in Unity `6000.5.6f1` (or the version confirmed by the live project).
2. Open **Window → Package Manager**.
3. Choose **+ → Add package from git URL**.
4. Use the official repository URL and a stable compatible release tag. The project page currently lists v10.3.0; confirm the tag/release and Unity compatibility before pinning it:

```text
https://github.com/CoplayDev/unity-mcp.git?path=/MCPForUnity#v10.3.0
```

5. Let Unity resolve it. Inspect the `manifest.json` and `packages-lock.json` diff. If it causes version conflicts or changes unrelated packages, stop and report rather than upgrading packages broadly.
6. Ensure the MCP prerequisites listed by the current release are installed (the CoplayDev project currently documents Python 3.10+ via `uv`).
7. In Unity, open **Window → MCP for Unity** and use **Configure All Detected Clients** if Freebuff is listed.

### Connect Freebuff Desktop

1. In Freebuff, open **Integrations → Custom**.
2. Add the local MCP server definition produced/documented by the installed CoplayDev Unity package. Do not guess the executable path or command: inspect the installed package's current setup instructions and generated client config.
3. Select **Review → Run it and show me its tools**.
4. Review the tool list before approval. Enable the read/inspect, asset/script edit, compile/test and build tools needed for this sprint.
5. Do **not** enable or call tools that enter Play Mode, launch the player, delete assets, reset the project, or run destructive bulk operations. The project plan explicitly reserves runtime/manual acceptance for the user.
6. Confirm the server is Connected and ask Freebuff to list the Unity MCP tools it can actually see.

Freebuff's current MCP config and approval steps: https://docs.freebuff.page/mcp-servers/ . The Unity MCP project documents the Unity package, Editor menu and supported capabilities: https://github.com/CoplayDev/unity-mcp .

### If automatic detection does not recognize Freebuff

Do not keep retrying. Ask Freebuff to inspect CoplayDev's current installation docs and generate the correct local stdio MCP configuration for Freebuff Desktop on Windows. Desktop supports local stdio and HTTP MCP servers; its configuration is managed through Integrations → Custom. Never paste tokens into project JSON or chat.

## 4. Plugins

Do not install additional plugins for this one-day sprint. Freebuff skills, MCP servers and third-party Agent Plugin bundles are different things. Unity MCP is the essential Editor integration; it provides the tools required for Unity interaction. The project can be completed using Freebuff's built-in filesystem, terminal and MCP tools.

Only install another native Freebuff integration if the agent proves that a specific missing capability blocks the plan and it is free. Do not assume Claude Code/Codex `plugin.json` packages work in Freebuff.

## 5. First-session checklist

- [ ] Freebuff Desktop updated and signed in.
- [ ] Correct Unity project root opened.
- [ ] Project instructions enabled; `AGENTS.md` loaded.
- [ ] `IMPLEMENTED_STATUS.md` and `DEVELOPMENT_PLAN.md` read.
- [ ] One project skill registered, or documented as unavailable.
- [ ] Unity MCP installed only if absent and version-compatible.
- [ ] MCP connected; tools reviewed and approved selectively.
- [ ] Play Mode/launch/destructive tools excluded.
- [ ] Git working tree reviewed before any code changes.
- [ ] Start `FREEBUFF_FIRST_PROMPT.md` in Build mode.
