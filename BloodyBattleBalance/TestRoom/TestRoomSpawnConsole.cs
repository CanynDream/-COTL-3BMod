using System;
using System.Collections.Generic;
using UnityEngine;

namespace BloodyBattleBalance.TestRoom
{
    internal sealed class TestRoomSpawnConsole : MonoBehaviour
    {
        private const string InputControlName = "3BModSpawnConsoleInput";
        private const string CommandName = "spawn";
        private const string BarrierCommand = "barrier";
        private const string DvdCommand = "dvd";
        private const string EyeCommand = "eye";
        private const string UsageArguments =
            "<excel-index>|barrier|dvd|eye [count]";
        private const string UsageFeedback =
            "Type " + CommandName + " " + UsageArguments;
        private const string EyeOnlyFeedback =
            "Bloody Battle is off. Only " +
            CommandName + " " + EyeCommand + " [count] is available.";
        private const int MaxHistoryLines = 6;

        private readonly List<string> history = new List<string>();
        private readonly List<string> commandHistory = new List<string>();
        private TestRoomController owner;
        private PlayerFarming player;
        private bool isOpen;
        private string input = string.Empty;
        private string feedback = UsageFeedback;
        private int commandHistoryIndex = -1;
        private int openedFrame = -1;

        internal bool IsOpen => isOpen;

        internal void Initialize(
            TestRoomController controller,
            PlayerFarming ownerPlayer)
        {
            owner = controller;
            player = ownerPlayer;
        }

        // Returns true when the console owns input this frame, including the
        // frame in which it closes.
        internal bool HandleInput()
        {
            if (!isOpen)
            {
                if (Input.GetKeyDown(KeyCode.Return) ||
                    Input.GetKeyDown(KeyCode.KeypadEnter))
                {
                    Open();
                    return true;
                }

                return false;
            }

            if (Input.GetKeyDown(KeyCode.Escape))
            {
                Close();
                return true;
            }

            return true;
        }

        internal void Open()
        {
            if (isOpen)
            {
                return;
            }

            isOpen = true;
            openedFrame = Time.frameCount;
            input = string.Empty;
            feedback = GameModes.BloodyBattleDifficulty.IsEnabled
                ? UsageFeedback
                : EyeOnlyFeedback;
            commandHistoryIndex = -1;
            Time.timeScale = 0f;
            SimulationManager.Pause();
        }

        internal void Close()
        {
            if (!isOpen)
            {
                return;
            }

            isOpen = false;
            input = string.Empty;
            commandHistoryIndex = -1;
            Time.timeScale = 1f;
            SimulationManager.UnPause();
        }

        internal void Shutdown()
        {
            Close();
        }

        private void OnGUI()
        {
            if (!isOpen)
            {
                return;
            }

            var eventData = Event.current;
            var commandHistoryChanged = false;
            if (eventData != null &&
                eventData.type == EventType.KeyDown &&
                Time.frameCount != openedFrame)
            {
                if (eventData.keyCode == KeyCode.Return ||
                    eventData.keyCode == KeyCode.KeypadEnter)
                {
                    ExecuteCommand(input);
                    eventData.Use();
                }
                else if (eventData.keyCode == KeyCode.Escape)
                {
                    Close();
                    eventData.Use();
                    return;
                }
                else if (eventData.keyCode == KeyCode.UpArrow)
                {
                    NavigateCommandHistory(-1);
                    eventData.Use();
                    commandHistoryChanged = true;
                }
                else if (eventData.keyCode == KeyCode.DownArrow)
                {
                    NavigateCommandHistory(1);
                    eventData.Use();
                    commandHistoryChanged = true;
                }
            }

            var width = Mathf.Min(980f, Screen.width - 80f);
            var height = 290f;
            var panel = new Rect(
                (Screen.width - width) * 0.5f,
                54f,
                width,
                height);

            GUI.Box(panel, GUIContent.none);
            GUILayout.BeginArea(
                new Rect(
                    panel.x + 20f,
                    panel.y + 16f,
                    panel.width - 40f,
                    panel.height - 32f));
            GUILayout.Label(
                "3BMOD CONSOLE    " +
                CommandName + " " + UsageArguments + "    " +
                "Up/Down: command history    " +
                "Enter: execute    Esc: close",
                GUI.skin.label);

            GUILayout.Space(8f);
            GUI.SetNextControlName(InputControlName);
            input = GUILayout.TextField(
                input,
                GUILayout.Height(32f));

            if (GUI.GetNameOfFocusedControl() != InputControlName)
            {
                GUI.FocusControl(InputControlName);
            }

            if (commandHistoryChanged)
            {
                MoveInputCursorToEnd();
            }

            GUILayout.Space(8f);
            GUILayout.Label(feedback, GUI.skin.label);
            GUILayout.Space(4f);
            for (var index = 0; index < history.Count; index++)
            {
                GUILayout.Label(history[index], GUI.skin.label);
            }
            GUILayout.EndArea();
        }

        private void ExecuteCommand(string commandText)
        {
            var command = (commandText ?? string.Empty).Trim();
            input = string.Empty;
            if (command.Length == 0)
            {
                feedback = UsageFeedback;
                return;
            }

            commandHistory.Add(command);
            commandHistoryIndex = -1;
            AddHistory("> " + command);
            var parts = command.Split(
                new[] { ' ', '\t' },
                StringSplitOptions.RemoveEmptyEntries);
            if (!string.Equals(
                    parts[0],
                    CommandName,
                    StringComparison.OrdinalIgnoreCase))
            {
                feedback =
                    "Unknown command. Use " + CommandName + " " +
                    UsageArguments + ".";
                return;
            }

            if (parts.Length < 2 || parts.Length > 3)
            {
                feedback = "Invalid usage. Use " + CommandName + " " +
                    UsageArguments + ".";
                return;
            }

            var count = 1;
            if (parts.Length == 3 &&
                (!int.TryParse(parts[2], out count) || count <= 0))
            {
                feedback = "Invalid count. Enter a positive integer.";
                return;
            }

            var bloodyBattleEnabled =
                GameModes.BloodyBattleDifficulty.IsEnabled;

            if (string.Equals(
                    parts[1],
                    EyeCommand,
                    StringComparison.OrdinalIgnoreCase))
            {
                if (player == null)
                {
                    player = PlayerFarming.Instance;
                }

                if (player == null)
                {
                    feedback = "No player is available.";
                    return;
                }

                var variant = bloodyBattleEnabled
                    ? BarrierEyeVariant.Dvd
                    : BarrierEyeVariant.Native;
                var variantName = variant == BarrierEyeVariant.Dvd
                    ? "DVD"
                    : "native";
                feedback = count == 1
                    ? $"Loading {variantName} barrier eye group"
                    : $"Loading {variantName} barrier eye groups x{count}";
                Plugin.Log?.LogInfo(
                    $"[3B39.3] Barrier eye spawn requested: count={count}, " +
                    $"bloodyBattle={bloodyBattleEnabled}, variant={variant}.");
                Debug.Log(
                    $"[DEBUG-3b393] Barrier eye spawn requested: " +
                    $"count={count}, bloodyBattle={bloodyBattleEnabled}, " +
                    $"variant={variant}.");
                owner.SpawnBarrierEyeGroupAtPlayer(
                    player.transform.position,
                    count,
                    variant,
                    message =>
                    {
                        feedback = message;
                        AddHistory(message);
                    });
                return;
            }

            if (!bloodyBattleEnabled)
            {
                feedback = EyeOnlyFeedback;
                AddHistory(feedback);
                return;
            }

            if (string.Equals(
                    parts[1],
                    BarrierCommand,
                    StringComparison.OrdinalIgnoreCase))
            {
                if (player == null)
                {
                    player = PlayerFarming.Instance;
                }

                if (player == null)
                {
                    feedback = "No player is available.";
                    return;
                }

                var barrierEntry = EnemySpawnCatalog.BarrierTrio;
                feedback = count == 1
                    ? $"Loading barrier group: {barrierEntry.Name}"
                    : $"Loading barrier group: {barrierEntry.Name} x{count}";
                Plugin.Log?.LogInfo(
                    $"[3B39.0] Barrier group spawn requested: x{count}.");
                owner.SpawnEnemyAtPlayer(
                    "barrier group",
                    barrierEntry,
                    player.transform.position,
                    count,
                    message =>
                    {
                        feedback = message;
                        AddHistory(message);
                    });
                return;
            }

            if (string.Equals(
                    parts[1],
                    DvdCommand,
                    StringComparison.OrdinalIgnoreCase))
            {
                if (player == null)
                {
                    player = PlayerFarming.Instance;
                }

                if (player == null)
                {
                    feedback = "No player is available.";
                    return;
                }

                feedback = count == 1
                    ? "Loading DVD barrier group"
                    : $"Loading DVD barrier groups x{count}";
                Plugin.Log?.LogInfo(
                    $"[3B39.2] DVD barrier spawn requested: x{count}.");
                Debug.Log(
                    $"[DEBUG-3b392] DVD barrier spawn requested: x{count}.");
                owner.SpawnDvdBarrierGroupAtPlayer(
                    player.transform.position,
                    count,
                    message =>
                    {
                        feedback = message;
                        AddHistory(message);
                    });
                return;
            }

            int index;
            if (!int.TryParse(parts[1], out index))
            {
                feedback = "Invalid index. Enter a number from 1 to " +
                    $"{EnemySpawnCatalog.Count}.";
                return;
            }

            EnemySpawnEntry entry;
            if (!EnemySpawnCatalog.TryGet(index, out entry))
            {
                feedback = $"Index {index} is outside 1-{EnemySpawnCatalog.Count}.";
                return;
            }

            if (player == null)
            {
                player = PlayerFarming.Instance;
            }

            if (player == null)
            {
                feedback = "No player is available.";
                return;
            }

            feedback = count == 1
                ? $"Loading #{index}: {entry.Name}"
                : $"Loading #{index}: {entry.Name} x{count}";
            owner.SpawnEnemyAtPlayer(
                $"#{index}",
                entry,
                player.transform.position,
                count,
                message =>
                {
                    feedback = message;
                    AddHistory(message);
                });
        }

        private void NavigateCommandHistory(int direction)
        {
            if (commandHistory.Count == 0)
            {
                return;
            }

            if (direction < 0)
            {
                commandHistoryIndex = commandHistoryIndex < 0
                    ? commandHistory.Count - 1
                    : Math.Max(0, commandHistoryIndex - 1);
            }
            else
            {
                commandHistoryIndex =
                    commandHistoryIndex < 0 ||
                    commandHistoryIndex >= commandHistory.Count - 1
                        ? 0
                        : commandHistoryIndex + 1;
            }

            input = commandHistory[commandHistoryIndex];
        }

        private void MoveInputCursorToEnd()
        {
            var editor = GUIUtility.GetStateObject(
                    typeof(TextEditor),
                    GUIUtility.keyboardControl) as TextEditor;
            if (editor == null)
            {
                return;
            }

            editor.text = input;
            editor.MoveTextEnd();
            editor.SelectNone();
        }

        private void AddHistory(string message)
        {
            history.Add(message);
            while (history.Count > MaxHistoryLines)
            {
                history.RemoveAt(0);
            }
        }
    }
}
