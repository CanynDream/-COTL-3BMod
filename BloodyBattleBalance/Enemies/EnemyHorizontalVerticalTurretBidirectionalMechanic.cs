using BloodyBattleBalance.GameModes;
using HarmonyLib;
using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Runtime.CompilerServices;
using UnityEngine;

namespace BloodyBattleBalance.Enemies
{
    internal static class EnemyHorizontalVerticalTurretBidirectionalMechanic
    {
        private const string ChangingDirectionName =
            "Enemy Forest Turret - Changing Direction";
        private const string ForcedDirectionName =
            "Enemy Forest Turret -Forced Direction";
        private const int ShotsPerDirection = 10;
        private const float ShotInterval = 0.2f;
        private const float ProjectileSpeed = 6f;
        private const string ReverseAimingName =
            "3B56 Reverse Aiming";

        private sealed class TurretState
        {
            internal Coroutine Routine;
            internal int CycleNumber;
            internal GameObject ReverseAimingObject;
            internal SpriteRenderer ReverseAiming;
        }

        private static readonly ConditionalWeakTable<
            EnemyTurrret_HorizontalVertical,
            TurretState> States =
                new ConditionalWeakTable<
                    EnemyTurrret_HorizontalVertical,
                    TurretState>();

        private static readonly List<EnemyTurrret_HorizontalVertical>
            ActiveTurrets =
                new List<EnemyTurrret_HorizontalVertical>(4);

        private static readonly AccessTools.FieldRef<
            EnemyTurrret_HorizontalVertical,
            GameObject> TargetObject =
                AccessTools.FieldRefAccess<
                    EnemyTurrret_HorizontalVertical,
                    GameObject>(
                        "TargetObject");

        private static readonly AccessTools.FieldRef<
            EnemyTurrret_HorizontalVertical,
            bool> Shooting =
                AccessTools.FieldRefAccess<
                    EnemyTurrret_HorizontalVertical,
                    bool>(
                        "Shooting");

        private static readonly AccessTools.FieldRef<
            EnemyTurrret_HorizontalVertical,
            float> ShootDelay =
                AccessTools.FieldRefAccess<
                    EnemyTurrret_HorizontalVertical,
                    float>(
                        "ShootDelay");

        private static readonly AccessTools.FieldRef<
            EnemyTurrret_HorizontalVertical,
            float> CurrentAngle =
                AccessTools.FieldRefAccess<
                    EnemyTurrret_HorizontalVertical,
                    float>(
                        "currentAngle");

        private static bool initialized;

        private static bool IsEnabled =>
            BloodyBattleDifficulty.IsEnabled;

        internal static void Initialize()
        {
            initialized = true;
            Plugin.DebugLog(
                "[3B56.0] Sequence 81/82 bidirectional volley armed: " +
                $"forward={ShotsPerDirection}, " +
                $"reverse={ShotsPerDirection}.");
            Trace(
                "module initialized: sequences=81,82; " +
                $"forward={ShotsPerDirection}, " +
                $"reverse={ShotsPerDirection}.");
        }

        internal static void SetDifficultyEnabled(bool enabled)
        {
            if (!enabled)
            {
                CancelAll("difficulty disabled");
            }
        }

        internal static void Shutdown()
        {
            initialized = false;
            CancelAll("plugin shutdown");
            foreach (var turret in ActiveTurrets)
            {
                if (turret != null)
                {
                    DestroyReverseAiming(
                        GetState(turret));
                }
            }
            ActiveTurrets.Clear();
        }

        private static TurretState GetState(
            EnemyTurrret_HorizontalVertical turret)
        {
            return States.GetOrCreateValue(turret);
        }

        private static void Trace(string message)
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
                        "3b56.0-runtime.log"),
                    $"{DateTime.Now:yyyy-MM-dd HH:mm:ss.fff} " +
                    $"{message}{Environment.NewLine}");
            }
            catch
            {
            }
        }

        private static string NormalizeTargetName(string rawName)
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
            else if (name.StartsWith("#", StringComparison.Ordinal))
            {
                var firstSpace = name.IndexOf(' ');
                if (firstSpace > 1 &&
                    int.TryParse(
                        name.Substring(1, firstSpace - 1),
                        out _))
                {
                    name = name.Substring(firstSpace + 1);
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

        private static bool IsTarget(
            EnemyTurrret_HorizontalVertical turret)
        {
            if (turret == null || turret.gameObject == null)
            {
                return false;
            }

            var name = NormalizeTargetName(
                turret.gameObject.name);
            return string.Equals(
                    name,
                    ChangingDirectionName,
                    StringComparison.Ordinal) ||
                string.Equals(
                    name,
                    ForcedDirectionName,
                    StringComparison.Ordinal);
        }

        private static float ClampAngle(
            EnemyTurrret_HorizontalVertical turret,
            float angle)
        {
            if (angle > turret.RightAngle + turret.Offset &&
                angle < turret.UpAngle + turret.Offset)
            {
                return 0f;
            }

            if (angle > turret.UpAngle + turret.Offset &&
                angle < turret.LeftAngle + turret.Offset)
            {
                return 90f;
            }

            if (angle > turret.LeftAngle + turret.Offset &&
                angle < turret.DownAngle + turret.Offset)
            {
                return 180f;
            }

            if (angle > turret.DownAngle + turret.Offset &&
                angle < 360f + turret.Offset)
            {
                return 270f;
            }

            return 0f;
        }

        private static void ApplyNativeLookAngle(
            EnemyTurrret_HorizontalVertical turret,
            GameObject target)
        {
            if (!turret.ForceShootingDirection)
            {
                if (target != null)
                {
                    turret.LookAngle = ClampAngle(
                        turret,
                        Utils.GetAngle(
                            turret.transform.position,
                            target.transform.position));
                }
                return;
            }

            switch (turret.shootingDirection)
            {
                case EnemyTurrret_HorizontalVertical.ShootDirection.Up:
                    turret.LookAngle = 90f;
                    break;
                case EnemyTurrret_HorizontalVertical.ShootDirection.Down:
                    turret.LookAngle = 270f;
                    break;
                case EnemyTurrret_HorizontalVertical.ShootDirection.Left:
                    turret.LookAngle = 180f;
                    break;
                case EnemyTurrret_HorizontalVertical.ShootDirection.Right:
                    turret.LookAngle = 0f;
                    break;
            }
        }

        private static bool ShowReverseAiming(
            EnemyTurrret_HorizontalVertical turret,
            TurretState state,
            float angle)
        {
            if (state.ReverseAimingObject == null)
            {
                if (turret.Aiming == null ||
                    turret.Aiming.gameObject == null)
                {
                    Debug.LogError(
                        "[3B56.0] Sequence 81/82 has no native " +
                        "Aiming renderer to mirror.");
                    return false;
                }

                state.ReverseAimingObject =
                    UnityEngine.Object.Instantiate(
                        turret.Aiming.gameObject,
                        turret.Aiming.transform.parent);
                state.ReverseAimingObject.name =
                    ReverseAimingName;
                var transform =
                    state.ReverseAimingObject.transform;
                transform.localPosition =
                    turret.Aiming.transform.localPosition;
                transform.localScale =
                    turret.Aiming.transform.localScale;
                state.ReverseAiming =
                    state.ReverseAimingObject
                        .GetComponent<SpriteRenderer>();

                if (state.ReverseAiming == null)
                {
                    Debug.LogError(
                        "[3B56.0] Sequence 81/82 reverse " +
                        "Aiming has no SpriteRenderer.");
                    DestroyReverseAiming(state);
                    return false;
                }

                Trace(
                    "reverse aiming created: " +
                    $"enemy={turret.name}.");
            }

            state.ReverseAimingObject.SetActive(true);
            state.ReverseAimingObject.transform.eulerAngles =
                new Vector3(0f, 0f, angle);
            state.ReverseAiming.sprite =
                turret.Aiming.sprite;
            state.ReverseAiming.color =
                turret.Aiming.color;
            return true;
        }

        private static void HideReverseAiming(TurretState state)
        {
            if (state.ReverseAimingObject != null)
            {
                state.ReverseAimingObject.SetActive(false);
            }
        }

        private static void DestroyReverseAiming(
            TurretState state)
        {
            if (state.ReverseAimingObject != null)
            {
                state.ReverseAimingObject.SetActive(false);
                UnityEngine.Object.Destroy(
                    state.ReverseAimingObject);
            }

            state.ReverseAimingObject = null;
            state.ReverseAiming = null;
        }

        private static IEnumerator ShootBidirectionalIE(
            EnemyTurrret_HorizontalVertical turret,
            TurretState state)
        {
            var cycle = ++state.CycleNumber;
            var forwardSpawned = 0;
            var reverseSpawned = 0;
            var reverseAngle = Utils.Repeat(
                turret.LookAngle + 180f,
                360f);

            Trace(
                "cycle started: " +
                $"enemy={turret.name}, cycle={cycle}, " +
                $"forwardAngle={turret.LookAngle:F1}, " +
                $"reverseAngle={reverseAngle:F1}.");

            turret.Image.sprite = turret.OpenEye;
            Shooting(turret) = true;

            var flashTimer = 0f;
            for (var index = 0;
                 index < ShotsPerDirection;
                 index++)
            {
                turret.Aiming.gameObject.SetActive(true);
                turret.Aiming.transform.eulerAngles =
                    new Vector3(0f, 0f, turret.LookAngle);
                if (flashTimer >= 0.12f &&
                    BiomeConstants.Instance.IsFlashLightsActive)
                {
                    turret.Aiming.color =
                        turret.Aiming.color == Color.red
                            ? Color.white
                            : Color.red;
                    flashTimer = 0f;
                }

                if (!ShowReverseAiming(
                        turret,
                        state,
                        reverseAngle))
                {
                    turret.Aiming.gameObject.SetActive(false);
                    Shooting(turret) = false;
                    if (turret.Image != null)
                    {
                        turret.Image.sprite = turret.ClosedEye;
                    }
                    state.Routine = null;
                    yield break;
                }

                var waited = 0f;
                while ((waited +=
                        Time.deltaTime * turret.Spine.timeScale) <
                    turret.anticipationWaitTime /
                    ShotsPerDirection)
                {
                    flashTimer += Time.deltaTime;
                    yield return null;
                }
            }

            for (var index = 0;
                 index < ShotsPerDirection;
                 index++)
            {
                turret.Spine.AnimationState.SetAnimation(
                    0,
                    "shoot",
                    false);
                turret.Spine.AnimationState.AddAnimation(
                    0,
                    "idle",
                    true,
                    0f);
                CameraManager.shakeCamera(
                    0.2f,
                    turret.LookAngle,
                    true);

                if (SpawnProjectile(
                        turret,
                        turret.LookAngle))
                {
                    forwardSpawned++;
                }

                if (SpawnProjectile(
                        turret,
                        reverseAngle))
                {
                    reverseSpawned++;
                }

                var waited = 0f;
                while ((waited +=
                        Time.deltaTime * turret.Spine.timeScale) <
                    ShotInterval)
                {
                    yield return null;
                }

                if (!turret.ForceShootingDirection)
                {
                    var target = TargetObject(turret);
                    if (target != null)
                    {
                        CurrentAngle(turret) = ClampAngle(
                            turret,
                            Utils.GetAngle(
                                turret.transform.position,
                                target.transform.position));
                    }

                    turret.changedDirection =
                        CurrentAngle(turret) != turret.LookAngle;
                    ShootDelay(turret) =
                        turret.coolDownChangingDirection;
                }
                else
                {
                    ShootDelay(turret) =
                        turret.coolDownForcedDirection;
                }
            }

            Shooting(turret) = false;
            turret.Image.sprite = turret.ClosedEye;
            state.Routine = null;

            var complete =
                forwardSpawned == ShotsPerDirection &&
                reverseSpawned == ShotsPerDirection;
            Plugin.DebugLog(
                "[3B56.0] Sequence 81/82 volley complete: " +
                $"enemy={turret.name}, cycle={cycle}, " +
                $"forward={forwardSpawned}/" +
                $"{ShotsPerDirection}, " +
                $"reverse={reverseSpawned}/" +
                $"{ShotsPerDirection}, " +
                $"complete={complete}.");
            Trace(
                "cycle complete: " +
                $"enemy={turret.name}, cycle={cycle}, " +
                $"forward={forwardSpawned}, " +
                $"reverse={reverseSpawned}, " +
                $"complete={complete}.");
        }

        private static bool SpawnProjectile(
            EnemyTurrret_HorizontalVertical turret,
            float angle)
        {
            GameObject projectileObject = null;
            try
            {
                projectileObject = ObjectPool.Spawn(
                    turret.Arrow,
                    turret.transform.parent);
                if (projectileObject == null)
                {
                    return false;
                }

                var projectile =
                    projectileObject.GetComponent<Projectile>();
                if (projectile == null)
                {
                    Debug.LogError(
                        "[3B56.0] Sequence 81/82 Arrow has no " +
                        "Projectile component.");
                    projectileObject.Recycle();
                    return false;
                }

                projectile.transform.position =
                    turret.transform.position;
                projectile.Angle = angle;
                projectile.team = turret.health.team;
                projectile.Speed = ProjectileSpeed;
                projectile.Owner = turret.health;
                return true;
            }
            catch (Exception exception)
            {
                if (projectileObject != null)
                {
                    projectileObject.Recycle();
                }

                Debug.LogError(
                    "[3B56.0] Sequence 81/82 projectile spawn " +
                    $"failed: {exception}");
                return false;
            }
        }

        private static void Cancel(
            EnemyTurrret_HorizontalVertical turret,
            string reason)
        {
            if (turret == null)
            {
                return;
            }

            var state = GetState(turret);
            HideReverseAiming(state);
            if (state.Routine != null)
            {
                turret.StopCoroutine(state.Routine);
                state.Routine = null;
                Shooting(turret) = false;
                if (turret.Image != null)
                {
                    turret.Image.sprite = turret.ClosedEye;
                }

                Plugin.DebugLog(
                    "[3B56.0] Sequence 81/82 volley canceled: " +
                    $"enemy={turret.name}, reason={reason}.");
                Trace(
                    "cycle canceled: " +
                    $"enemy={turret.name}, reason={reason}.");
            }
        }

        private static void CancelAll(string reason)
        {
            for (var index = ActiveTurrets.Count - 1;
                 index >= 0;
                 index--)
            {
                var turret = ActiveTurrets[index];
                if (turret == null)
                {
                    ActiveTurrets.RemoveAt(index);
                    continue;
                }

                Cancel(turret, reason);
            }
        }

        [HarmonyPatch(
            typeof(EnemyTurrret_HorizontalVertical),
            nameof(EnemyTurrret_HorizontalVertical.OnEnable))]
        private static class OnEnablePatch
        {
            [HarmonyPostfix]
            private static void Postfix(
                EnemyTurrret_HorizontalVertical __instance)
            {
                if (!IsTarget(__instance))
                {
                    return;
                }

                var state = GetState(__instance);
                if (state.Routine != null)
                {
                    __instance.StopCoroutine(state.Routine);
                }
                state.Routine = null;
                state.CycleNumber = 0;
                Shooting(__instance) = false;
                HideReverseAiming(state);

                if (!ActiveTurrets.Contains(__instance))
                {
                    ActiveTurrets.Add(__instance);
                }

                Plugin.DebugLog(
                    "[3B56.0] Sequence 81/82 armed: " +
                    $"enemy={__instance.name}, " +
                    $"bloody={IsEnabled}.");
                Trace(
                    "target enabled: " +
                    $"enemy={__instance.name}, " +
                    $"bloody={IsEnabled}.");
            }
        }

        [HarmonyPatch(
            typeof(EnemyTurrret_HorizontalVertical),
            nameof(EnemyTurrret_HorizontalVertical.Update))]
        private static class UpdatePatch
        {
            [HarmonyPrefix]
            private static bool Prefix(
                EnemyTurrret_HorizontalVertical __instance)
            {
                if (!initialized ||
                    !IsEnabled ||
                    !IsTarget(__instance) ||
                    Shooting(__instance))
                {
                    return true;
                }

                var target = TargetObject(__instance);
                if (target == null)
                {
                    return true;
                }

                var nextDelay =
                    ShootDelay(__instance) -
                    Time.deltaTime;
                if (nextDelay >= 0f)
                {
                    return true;
                }

                ShootDelay(__instance) = nextDelay;
                ApplyNativeLookAngle(
                    __instance,
                    target);
                var state = GetState(__instance);
                state.Routine =
                    __instance.StartCoroutine(
                        ShootBidirectionalIE(
                            __instance,
                            state));
                return false;
            }
        }

        [HarmonyPatch(
            typeof(EnemyTurrret_HorizontalVertical),
            nameof(EnemyTurrret_HorizontalVertical.OnDisable))]
        private static class OnDisablePatch
        {
            [HarmonyPostfix]
            private static void Postfix(
                EnemyTurrret_HorizontalVertical __instance)
            {
                if (!IsTarget(__instance))
                {
                    return;
                }

                Cancel(__instance, "turret disabled");
                DestroyReverseAiming(GetState(__instance));
                ActiveTurrets.Remove(__instance);
            }
        }
    }
}
