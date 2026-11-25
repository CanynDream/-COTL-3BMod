# 2026-11-17 context compression 2

This snapshot preserves the full project context immediately before the second
17 November compression, after:

- `3B86.0-3B86.1` were explicitly accepted and closed.
- `3B87.0` reached a final test log that satisfies its lock-health hit criteria.
- The latest installed build was `6CEC4C4A...741`.

`3B87.0` was still awaiting explicit designer acceptance when this snapshot was
taken. It must not be treated as accepted merely because its log passed the
technical criteria.

Current evidence at snapshot time:

- Release: 2026-11-17 22:16 Asia/Shanghai.
- Plugin/patcher: 0 warnings, 0 errors.
- Harmony explicit targets: 313.
- Plugin SHA-256:
  `6CEC4C4A0CDC7BFA93C83C78F43DC7D40F1D4AB2D5DFAEA2A4B24F3E8A727441`.
- Patcher SHA-256:
  `E4C69643B07674C1CA8681EB69A5B66F3CCE625C2AA8E02A4C924F72F3024DFC`.
- Last valid `3b87.0-runtime.log` test segment through 22:21: 171 lines,
  SHA-256 `5CA5DA8B358D522B08D2484FA0F4BCDCAC1AC6BDD443BE045FFB009234F219F0`.
- At snapshot time the live log had four later startup-only lines appended:
  175 lines, SHA-256
  `47C2110B222487DB9F8513DB21D58FA4C178359F22C034420B63D7AD096BA3E4`.
  Those lines contain no new gameplay test.

Files:

- `HANDOFF.pre-compression.md`
- `DECISIONS.pre-compression.md`
- `VERIFICATION.pre-compression.md`
- `WORKLOG.pre-compression.md`
- `GLOSSARY.pre-compression.md`
- `TASKS-INDEX.pre-compression.md`
- `3B86.0.pre-compression.md`
- `3B86.1.pre-compression.md`
- `3B87.0.pre-compression.md`
- `3BAI-HANDOFF.pre-compression.md`
- `ENEMY-ENHANCEMENT-MATRIX.pre-compression.md`

The previous snapshot remains:

- `docs/archive/2026-11-17-context-compression/`

Use task files for exact parameters. Use this snapshot and `WORKLOG.md` history
by keyword when implementation detail or diagnostic chronology is needed.
