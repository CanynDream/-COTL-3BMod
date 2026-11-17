#if false
// 3BAI2.1 legacy hazard registry. Kept disabled for reference.
using System.Collections.Generic;
using HarmonyLib;
using UnityEngine;

namespace BloodyBattleBalance.TestRoom
{
    internal static class TestRoomAiGoatDangerCache
    {
        internal static readonly HashSet<MortarBomb> MortarBombs =
            new HashSet<MortarBomb>();

        internal static readonly HashSet<KnockableMortarBomb>
            KnockableMortarBombs =
                new HashSet<KnockableMortarBomb>();

        internal static readonly HashSet<TrapPoison> PoisonPools =
            new HashSet<TrapPoison>();

        internal static readonly HashSet<TrapLava> LavaPools =
            new HashSet<TrapLava>();

        internal static void RebuildActive()
        {
            MortarBombs.Clear();
            KnockableMortarBombs.Clear();
            PoisonPools.Clear();
            LavaPools.Clear();

            foreach (var bomb in
                Object.FindObjectsOfType<MortarBomb>())
            {
                if (bomb != null && bomb.isActiveAndEnabled)
                {
                    MortarBombs.Add(bomb);
                }
            }

            foreach (var bomb in
                Object.FindObjectsOfType<KnockableMortarBomb>())
            {
                if (bomb != null && bomb.isActiveAndEnabled)
                {
                    KnockableMortarBombs.Add(bomb);
                }
            }

            foreach (var poison in
                Object.FindObjectsOfType<TrapPoison>())
            {
                if (poison != null && poison.isActiveAndEnabled)
                {
                    PoisonPools.Add(poison);
                }
            }

            foreach (var lava in
                Object.FindObjectsOfType<TrapLava>())
            {
                if (lava != null && lava.isActiveAndEnabled)
                {
                    LavaPools.Add(lava);
                }
            }
        }

        internal static void Clear()
        {
            MortarBombs.Clear();
            KnockableMortarBombs.Clear();
            PoisonPools.Clear();
            LavaPools.Clear();
        }

        [HarmonyPatch(typeof(MortarBomb), "OnEnable")]
        private static class MortarBombEnablePatch
        {
            [HarmonyPostfix]
            private static void Postfix(MortarBomb __instance)
            {
                if (__instance != null)
                {
                    MortarBombs.Add(__instance);
                }
            }
        }

        [HarmonyPatch(typeof(MortarBomb), "OnDisable")]
        private static class MortarBombDisablePatch
        {
            [HarmonyPostfix]
            private static void Postfix(MortarBomb __instance)
            {
                MortarBombs.Remove(__instance);
            }
        }

        [HarmonyPatch(typeof(KnockableMortarBomb), "OnEnable")]
        private static class KnockableMortarBombEnablePatch
        {
            [HarmonyPostfix]
            private static void Postfix(
                KnockableMortarBomb __instance)
            {
                if (__instance != null)
                {
                    KnockableMortarBombs.Add(__instance);
                }
            }
        }

        [HarmonyPatch(typeof(KnockableMortarBomb), "OnDisable")]
        private static class KnockableMortarBombDisablePatch
        {
            [HarmonyPostfix]
            private static void Postfix(
                KnockableMortarBomb __instance)
            {
                KnockableMortarBombs.Remove(__instance);
            }
        }

        [HarmonyPatch(typeof(TrapPoison), "OnEnable")]
        private static class TrapPoisonEnablePatch
        {
            [HarmonyPostfix]
            private static void Postfix(TrapPoison __instance)
            {
                if (__instance != null)
                {
                    PoisonPools.Add(__instance);
                }
            }
        }

        [HarmonyPatch(typeof(TrapPoison), "OnDisable")]
        private static class TrapPoisonDisablePatch
        {
            [HarmonyPostfix]
            private static void Postfix(TrapPoison __instance)
            {
                PoisonPools.Remove(__instance);
            }
        }

        [HarmonyPatch(typeof(TrapLava), "OnEnable")]
        private static class TrapLavaEnablePatch
        {
            [HarmonyPostfix]
            private static void Postfix(TrapLava __instance)
            {
                if (__instance != null)
                {
                    LavaPools.Add(__instance);
                }
            }
        }

        [HarmonyPatch(typeof(TrapLava), "OnDisable")]
        private static class TrapLavaDisablePatch
        {
            [HarmonyPostfix]
            private static void Postfix(TrapLava __instance)
            {
                LavaPools.Remove(__instance);
            }
        }
    }
}
#endif
