# Repository guidance — Blind Protocol

- Read `PHASE_1_SPEC.md` and `ASSET_POLICY.md` before Phase 1 work; read `GDD.md` only when broader game context is needed.
- Scope is Phase 1 only unless the user explicitly changes it. No networking, Hacker UI, chemistry, Two-Man Switch, final escape, or final art.
- Greybox only. Reuse suitable existing assets; never download/import asset packs. Keep gameplay logic independent of placeholder visuals.
- Inspect before editing. Preserve project conventions and unrelated files. Do not perform destructive changes without approval.
- Prefer small, modular, inspector-configurable components; avoid unnecessary dependencies, abstractions, refactors and duplicated systems.
- Validate compilation and relevant behavior. Never claim tests ran/passed unless they did. Clearly separate code inspection, compilation, and Editor playtesting.
- Keep updates concise. Do not dump whole files, directories, or logs; show only relevant excerpts.
- Maintain `FINAL_PROJECT_REPORT.md` and `ASSET_REPLACEMENT_LIST.md`; record durable project discoveries once rather than rediscovering them.
