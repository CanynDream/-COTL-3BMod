using BepInEx;
using BepInEx.Logging;
using HarmonyLib;
using System;
using UnityEngine;

namespace BloodyBattleBalance
{
    [BepInPlugin(PluginGuid, PluginName, PluginVersion)]
    public sealed class Plugin : BaseUnityPlugin
    {
        public const string PluginGuid = "local.cultofthelamb.bloodybattlebalance";
        public const string PluginName = "Bloody Battle Balance (3BMod)";
        public const string PluginVersion = "0.0.1";

        internal static ManualLogSource Log;
        private Harmony harmony;

        private void Awake()
        {
            Log = Logger;

            try
            {
                harmony = new Harmony(PluginGuid);

                harmony.PatchAll(typeof(Plugin).Assembly);

                var harmonyReady = HarmonySmokeTest.Run();
                if (harmonyReady)
                {
                    Logger.LogInfo(
                        $"Harmony {typeof(Harmony).Assembly.GetName().Version} preflight passed.");
                }
                else
                {
                    Logger.LogError("Harmony preflight failed; detours may not work.");
                }

                Logger.LogInfo(
                    $"{PluginName} {PluginVersion} loaded for Unity {Application.unityVersion}.");
            }
            catch (Exception exception)
            {
                Logger.LogError($"Could not initialize {PluginName}: {exception}");
            }
        }

        private void OnDestroy()
        {
            harmony?.UnpatchSelf();
        }
    }
}
