# BloodyBattleBalance project rules

## Team roles

- The user is the game designer and creative decision-maker.
- The assistant is 大肥鱼, the implementer and technical diagnostician.

## Testing ownership

- Unless the designer explicitly asks the assistant to run a specific test, the
  designer performs all testing and reports the results to the assistant.
- The assistant may implement, build, inspect code and logs, and prepare test
  steps, but must not launch or control the game for testing on its own
  initiative.
- Never mark a feature as accepted or verified without the designer's test
  feedback or another explicitly requested evidence source.

## Mandatory input support

BloodyBattleBalance must support both Steam keyboard/mouse and controller input.
This is a permanent baseline requirement, not an optional compatibility layer.

- Every custom menu, popup, prompt, and interactive feature must be usable with
  both keyboard/mouse and controller.
- Do not implement essential actions through mouse-only UI or keyboard-only
  bindings unless an equivalent controller path exists.
- Prefer the game's existing `UINavigator`, input abstractions, selectable UI,
  and control-prompt systems so active-device switching remains consistent.
- Verify startup, main menu, modal windows, and new gameplay features in both
  input environments whenever practical.
- New mechanics must not assume one active input device or leave the other with
  stuck focus, missing prompts, or unreachable controls.

### Current development priority

- The designer has temporarily deferred controller implementation and testing.
- Develop and verify features with keyboard/mouse first during the current
  development phase.
- Do not block keyboard/mouse work on unavailable controller hardware.
- Preserve input-neutral architecture and avoid mouse-only or keyboard-only
  essential actions.
- Schedule controller navigation, prompts, glyphs, focus, and physical-device
  regression as the final adaptation pass before release.

## Context checkpoint protocol

- Keep the authoritative current state in `ModDev/HANDOFF.md` and limit it to
  roughly 120 lines. It must state the current goal, acceptance status, last
  build, last real-game verification, known risks, exact next three steps, and
  uncommitted Git state.
- Keep durable designer decisions in `ModDev/DECISIONS.md`, reproducible build
  and gameplay evidence in `ModDev/VERIFICATION.md`, and append-only detailed
  history in `ModDev/WORKLOG.md`.
- Give each independently verifiable feature a task document under
  `ModDev/TASKS/`, starting from `_TEMPLATE.md`. Close the task only after its
  acceptance criteria and verification status are explicit.
- Update the checkpoint immediately after each milestone: a feature becomes
  independently usable, a build succeeds, the first real-game test succeeds, a
  technical hypothesis is proven or disproven, two repair attempts fail, or a
  large diagnostic/log investigation is about to begin.
- Before the context becomes insufficient, finish with a final checkpoint
  noting any in-progress test and then start a new conversation with the
  checkpoint documents. Never wait for a mid-operation interruption.
- In a new conversation, read `HANDOFF.md`, `DECISIONS.md`,
  `VERIFICATION.md`, and only the active `TASKS/<id>.md`. Search `WORKLOG.md`
  by keyword when historical detail is needed; do not load it in full.
- Keep tool output and logs targeted. Read only relevant line ranges or the
  recent matching entries, and preserve complete raw logs or screenshots as
  local artifacts instead of pasting them into context.
- Do not omit unresolved risks or claim unfinished verification as complete.

## Agent skills

### Engineering workflow

Use the installed `mattpocock-skills` for feature alignment, hard-bug diagnosis,
architecture design, implementation review, and context handoff. Read
`docs/agents/engineering-workflow.md` when starting or resuming 3BMod work.
The project rules above override generic skill defaults.

### Issue tracker

Independently verifiable work is tracked as local Markdown under `TASKS/`. See
`docs/agents/issue-tracker.md`.

### Triage labels

Use the canonical roles mapped in `docs/agents/triage-labels.md`; keep the
free-form `状态：` line for concrete task evidence.

### Domain docs

Single-context domain language lives in `GLOSSARY.md`; durable designer
decisions remain in `DECISIONS.md`. See `docs/agents/domain.md`.
