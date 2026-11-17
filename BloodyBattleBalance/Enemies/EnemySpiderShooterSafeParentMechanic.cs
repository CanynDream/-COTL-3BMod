using HarmonyLib;
using MMBiomeGeneration;
using System;
using System.Collections.Generic;
using System.Reflection;
using System.Reflection.Emit;
using UnityEngine;

namespace BloodyBattleBalance.Enemies
{
    internal static class EnemySpiderShooterSafeParentMechanic
    {
        private static readonly Dictionary<string, bool> TargetNames =
            new Dictionary<string, bool>(StringComparer.Ordinal)
            {
                { "Enemy Scorpion Shooter Big", true },
                { "Enemy Scorpion Shooter Medium", true },
                { "Enemy Scorpion Shooter Medium Variant", true }
            };

        internal static void Initialize()
        {
            Plugin.DebugLog(
                "[3B44.0] Scorpion Shooter safe projectile parent armed: " +
                "targets=104/105/106.");
        }

        private static bool IsTarget(
            EnemySpiderShooter enemy)
        {
            return enemy != null &&
                TargetNames.ContainsKey(
                    NormalizeTargetName(enemy.gameObject.name));
        }

        private static Transform ResolveProjectileParent(
            EnemySpiderShooter enemy)
        {
            if (enemy == null)
            {
                return null;
            }

            var generator = BiomeGenerator.Instance;
            if (!IsTarget(enemy))
            {
                return generator != null &&
                    generator.CurrentRoom != null &&
                    generator.CurrentRoom.generateRoom != null
                        ? generator.CurrentRoom.generateRoom.transform
                        : enemy.transform.parent != null
                            ? enemy.transform.parent
                            : enemy.transform;
            }

            var nativeParent =
                generator != null &&
                generator.CurrentRoom != null &&
                generator.CurrentRoom.generateRoom != null
                    ? generator.CurrentRoom
                        .generateRoom.transform
                    : null;
            var parent = nativeParent != null
                ? nativeParent
                : enemy.transform.parent != null
                    ? enemy.transform.parent
                    : enemy.transform;
            return parent;
        }

        private static string NormalizeTargetName(
            string rawName)
        {
            if (string.IsNullOrEmpty(rawName))
            {
                return string.Empty;
            }

            var name = rawName.Trim();
            if (name.StartsWith("[", StringComparison.Ordinal))
            {
                var closingBracket = name.IndexOf(
                    "] ",
                    StringComparison.Ordinal);
                if (closingBracket >= 0)
                {
                    name = name.Substring(closingBracket + 2);
                }
            }
            if (name.StartsWith("#", StringComparison.Ordinal))
            {
                var firstSpace = name.IndexOf(' ');
                if (firstSpace >= 0)
                {
                    name = name.Substring(firstSpace + 1).TrimStart();
                }
            }
            if (name.EndsWith(")", StringComparison.Ordinal))
            {
                var countStart = name.LastIndexOf(
                    " (",
                    StringComparison.Ordinal);
                if (countStart >= 0)
                {
                    var countText = name.Substring(
                        countStart + 2,
                        name.Length - countStart - 3);
                    var slash = countText.IndexOf('/');
                    if (slash > 0 &&
                        slash < countText.Length - 1 &&
                        int.TryParse(
                            countText.Substring(0, slash),
                            out _) &&
                        int.TryParse(
                            countText.Substring(slash + 1),
                            out _))
                    {
                        name = name.Substring(0, countStart);
                    }
                }
            }

            const string CloneSuffix = "(Clone)";
            if (name.EndsWith(CloneSuffix, StringComparison.Ordinal))
            {
                name = name
                    .Substring(0, name.Length - CloneSuffix.Length)
                    .TrimEnd();
            }
            return name;
        }

        [HarmonyPatch]
        private static class ShootIteratorParentPatch
        {
            private static MethodBase TargetMethod()
            {
                foreach (var nestedType in
                    typeof(EnemySpiderShooter).GetNestedTypes(
                        BindingFlags.Public |
                        BindingFlags.NonPublic))
                {
                    if (!nestedType.Name.StartsWith(
                            "<ShootIE>",
                            StringComparison.Ordinal))
                    {
                        continue;
                    }

                    return AccessTools.Method(
                        nestedType,
                        "MoveNext");
                }

                return null;
            }

            [HarmonyTranspiler]
            private static IEnumerable<CodeInstruction> Transpiler(
                IEnumerable<CodeInstruction> instructions)
            {
                var original =
                    new List<CodeInstruction>(instructions);
                var instanceField = AccessTools.Field(
                    typeof(BiomeGenerator),
                    "Instance");
                var replacementMethod = AccessTools.Method(
                    typeof(EnemySpiderShooterSafeParentMechanic),
                    nameof(ResolveProjectileParent));
                var replaced = false;

                for (var index = 0;
                     index < original.Count;
                     index++)
                {
                    var instruction = original[index];
                    if (instruction.opcode != OpCodes.Ldsfld ||
                        !Equals(
                            instruction.operand,
                            instanceField))
                    {
                        continue;
                    }

                    if (index + 3 >= original.Count ||
                        original[index + 1].opcode !=
                            OpCodes.Ldfld ||
                        original[index + 2].opcode !=
                            OpCodes.Callvirt ||
                        original[index + 3].opcode !=
                            OpCodes.Callvirt)
                    {
                        continue;
                    }

                    instruction.opcode = OpCodes.Ldloc_1;
                    instruction.operand = null;
                    original.Insert(
                        index + 1,
                        new CodeInstruction(
                            OpCodes.Call,
                            replacementMethod));
                    for (var skip = index + 2;
                         skip <= index + 4;
                         skip++)
                    {
                        original[skip].opcode = OpCodes.Nop;
                        original[skip].operand = null;
                    }
                    replaced = true;
                    break;
                }

                if (!replaced)
                {
                    Debug.LogWarning(
                        "[3B44.0] Could not locate the native " +
                        "EnemySpiderShooter projectile parent lookup.");
                }

                return original;
            }
        }
    }
}
