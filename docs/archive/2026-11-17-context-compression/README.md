# 2026-11-17 context compression

This snapshot preserves the complete pre-compression project context after the
3B85 series was accepted.

Accepted tasks:

- `3B85.0`: every Blood Wall generates a shared 27-style blood pool.
- `3B85.1`: small ring walls fire five center-relative bullets; the final
  implementation uses per-collider collision probes instead of per-frame wall
  filtering.
- `3B85.2`: ring-wall count cap is bypassed and the previous live ring is
  destroyed when a new ring actually starts.
- `3B85.3`: normal small ring walls do not deal the extra 25% max-health enemy
  damage; large, close-range and directional walls retain it.
- `3B85.4`: a ring wall cannot repeat consecutively; the next eligible outer
  attack becomes the native large tracking wall.

Final accepted build:

- Release build: 2026-11-17 12:30 Asia/Shanghai.
- Plugin/patcher: 0 warnings, 0 errors.
- Harmony explicit targets: 303.
- Installed plugin SHA-256:
  `66344F78DB11E58A07936DC602F518ED52274EFE5B1C964DC3CA5B3B68965E86`.
- Installed patcher SHA-256:
  `E4C69643B07674C1CA8681EB69A5B66F3CCE625C2AA8E02A4C924F72F3024DFC`.

Latest accepted runtime capture:

- `3b85.0-runtime.log` SHA-256:
  `2E775E8275AD6AB79CD5CF123388F69DD83089A616AD6DD80F21AF1C453AEB6E`.
- `3b85.1-runtime.log` SHA-256:
  `0D576AC42CF24EAC721AE51A9CB1C81834168C283DD0EAFC61599CC883398B6A`.
- `3b85.2-runtime.log` SHA-256:
  `1C99C3EF99755C2BD8C8608C0BB1DCC5698E60CA23921C594DB6436D4DBF51AD`.

Files:

- `HANDOFF.pre-compression.md`
- `DECISIONS.pre-compression.md`
- `VERIFICATION.pre-compression.md`
- `WORKLOG.pre-compression.md`
- `TASKS-INDEX.pre-compression.md`
- `3B85.0.pre-compression.md` through `3B85.4.pre-compression.md`

Note: `HANDOFF.pre-compression.md` was copied immediately before the final
acceptance status lines were written. The accepted state is authoritative in
`VERIFICATION.pre-compression.md`, `WORKLOG.pre-compression.md`, the archived
3B85 task files, and the compressed current `HANDOFF.md`.
