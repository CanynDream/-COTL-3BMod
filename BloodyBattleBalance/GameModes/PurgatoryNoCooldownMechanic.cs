using BepInEx;
using HarmonyLib;
using System;
using System.IO;

namespace BloodyBattleBalance.GameModes
{
    internal static class PurgatoryNoCooldownMechanic
    {
        private static void PrepareBypass(out bool __state)
        {
            __state = false;
            var data = DataManager.Instance;
            if (data == null || !data.EndlessModeOnCooldown)
            {
                return;
            }

            __state = true;
            data.EndlessModeOnCooldown = false;
        }

        private static void RestoreCooldown(bool __state)
        {
            var data = DataManager.Instance;
            if (data != null && __state)
            {
                data.EndlessModeOnCooldown = true;
            }
        }

        private static void TraceBypass()
        {
            if (!Plugin.EnableRuntimeTraces)
            {
                return;
            }

            try
            {
                var directory = Path.GetFullPath(
                    Path.Combine(
                        BepInEx.Paths.PluginPath,
                        "..",
                        "..",
                        "ModDev",
                        ".test-captures"));
                Directory.CreateDirectory(directory);
                File.AppendAllText(
                    Path.Combine(
                        directory,
                        "purgatory-no-cooldown-runtime.log"),
                    $"{DateTime.Now:yyyy-MM-dd HH:mm:ss.fff} " +
                    "Purgatory cooldown bypassed for interaction."
                    + Environment.NewLine);
            }
            catch
            {
            }
        }

        [HarmonyPatch(
            typeof(Interaction_EnterEndlessMode),
            "CheckState")]
        private static class CheckStatePatch
        {
            [HarmonyPrefix]
            private static void Prefix(out bool __state)
            {
                PrepareBypass(out __state);
            }

            [HarmonyPostfix]
            private static void Postfix(bool __state)
            {
                RestoreCooldown(__state);
            }
        }

        [HarmonyPatch(
            typeof(Interaction_EnterEndlessMode),
            nameof(Interaction_EnterEndlessMode.OnBecomeCurrent))]
        private static class OnBecomeCurrentPatch
        {
            [HarmonyPrefix]
            private static void Prefix(out bool __state)
            {
                PrepareBypass(out __state);
            }

            [HarmonyPostfix]
            private static void Postfix(bool __state)
            {
                RestoreCooldown(__state);
            }
        }

        [HarmonyPatch(
            typeof(Interaction_EnterEndlessMode),
            nameof(Interaction_EnterEndlessMode.GetLabel))]
        private static class GetLabelPatch
        {
            [HarmonyPrefix]
            private static void Prefix(out bool __state)
            {
                PrepareBypass(out __state);
            }

            [HarmonyPostfix]
            private static void Postfix(bool __state)
            {
                RestoreCooldown(__state);
            }
        }

        [HarmonyPatch(
            typeof(Interaction_EnterEndlessMode),
            nameof(Interaction_EnterEndlessMode.OnInteract))]
        private static class OnInteractPatch
        {
            [HarmonyPrefix]
            private static void Prefix(out bool __state)
            {
                PrepareBypass(out __state);
            }

            [HarmonyPostfix]
            private static void Postfix(bool __state)
            {
                if (__state)
                {
                    TraceBypass();
                }
                RestoreCooldown(__state);
            }
        }
    }
}
