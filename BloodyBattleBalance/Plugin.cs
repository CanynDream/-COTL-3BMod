using BepInEx;
using BepInEx.Logging;
using HarmonyLib;
using System;
using System.Linq;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace BloodyBattleBalance
{
    [BepInPlugin(PluginGuid, PluginName, PluginVersion)]
    public sealed class Plugin : BaseUnityPlugin
    {
        public const string PluginGuid = "local.cultofthelamb.bloodybattlebalance";
        public const string PluginName = "Bloody Battle Balance (3BMod)";
        public const string PluginVersion = "0.1.0";

        internal static ManualLogSource Log;
        private static Harmony runtimeHarmony;
        private static bool isInitialized;

        private void Awake()
        {
            Log = Logger;
            Debug.Log($"3BMod plugin Awake ({PluginVersion}).");

            try
            {
                SceneManager.sceneLoaded += OnSceneLoaded;
                EnsureRuntimeInitialized();
                TestRoom.TestRoomController.Initialize();

                Logger.LogInfo(
                    $"{PluginName} {PluginVersion} loaded for Unity {Application.unityVersion}.");
            }
            catch (Exception exception)
            {
                Logger.LogError($"Could not initialize {PluginName}: {exception}");
                Debug.LogException(exception);
            }
        }

        internal static void EnsureRuntimeInitialized()
        {
            if (isInitialized)
            {
                return;
            }

            isInitialized = true;
            runtimeHarmony = new Harmony(PluginGuid);

            try
            {
                runtimeHarmony.PatchAll(typeof(Plugin).Assembly);
                TestRoom.TestRoomBlunderAmmoPatch.Apply(runtimeHarmony);
                TestRoom.TestRoomThrownAxePatch.Apply(runtimeHarmony);
                TestRoom.TestRoomThrownDaggerPatch.Apply(runtimeHarmony);
                Weapons.BlunderbussHeavyChargeMechanic
                    .LogCurveCheckpoints();
            }
            catch (Exception exception)
            {
                Log?.LogError($"Could not install runtime patches: {exception}");
                Debug.LogException(exception);
                return;
            }

            var patchedMethods = runtimeHarmony.GetPatchedMethods().ToArray();
            Log?.LogInfo($"Harmony patched {patchedMethods.Length} methods.");
            Debug.Log(
                "3BMod Harmony methods: " +
                string.Join(
                    ", ",
                    patchedMethods.Select(
                        method => $"{method.DeclaringType?.Name}.{method.Name}")));

            var harmonyReady = HarmonySmokeTest.Run();
            if (!harmonyReady)
            {
                Log?.LogError("Harmony preflight failed; detours may not work.");
                Debug.LogError("3BMod Harmony preflight failed; detours may not work.");
            }
        }

        private void OnSceneLoaded(Scene scene, LoadSceneMode mode)
        {
            if (scene.name == "Main Menu")
            {
                TestRoom.TestRoomController.Initialize();
            }
        }

        private void OnDestroy()
        {
            SceneManager.sceneLoaded -= OnSceneLoaded;
            runtimeHarmony?.UnpatchSelf();
            runtimeHarmony = null;
            isInitialized = false;
        }
    }
}
