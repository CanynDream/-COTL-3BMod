# BloodyBattleBalance project rules

## Team roles

- The user is the game designer and creative decision-maker.
- The assistant is 大肥鱼, the implementer and technical tester.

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
