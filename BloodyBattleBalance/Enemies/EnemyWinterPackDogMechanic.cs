using BloodyBattleBalance.GameModes;
using HarmonyLib;
using MMBiomeGeneration;
using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using UnityEngine;

namespace BloodyBattleBalance.Enemies
{
    internal static class EnemyWinterPackDogMechanic
    {
        internal const float CircleRadiusMultiplier = 1.5f;
        internal const float SpeedMultiplierPerDeath = 1.15f;
        private const float AttackIntervalMultiplierPerDeath = 0.8f;
        private const float NativeAttackInterval = 5f;

        private static readonly FieldInfo DogsField =
            AccessTools.Field(
                typeof(EnemyDogPack),
                "Dogs");

        private static readonly AccessTools.FieldRef<
            EnemyDogPack,
            float> LastDogAttack =
                AccessTools.FieldRefAccess<
                    EnemyDogPack,
                    float>(
                        "lastDogAttack");

        internal static readonly AccessTools.FieldRef<
            EnemyDogPack,
            bool> IsCircling =
                AccessTools.FieldRefAccess<
                    EnemyDogPack,
                    bool>(
                        "isCircling");

        private static readonly AccessTools.FieldRef<
            EnemyDogPack,
            Health> CirclingTarget =
                AccessTools.FieldRefAccess<
                    EnemyDogPack,
                    Health>(
                        "circlingTarget");

        internal static readonly Action<
            EnemyDogPack,
            IEnumerator> StartState =
                (Action<EnemyDogPack, IEnumerator>)Delegate
                    .CreateDelegate(
                        typeof(Action<
                            EnemyDogPack,
                            IEnumerator>),
                        AccessTools.Method(
                            typeof(EnemyDogPack),
                            "StartState"));

        internal static readonly AccessTools.FieldRef<
            EnemyDogPack,
            Coroutine> CurrentStateRoutine =
                AccessTools.FieldRefAccess<
                    EnemyDogPack,
                    Coroutine>(
                        "currentStateRoutine");

        internal static readonly Func<
            EnemyDogPack,
            IEnumerator> CirclingState =
                (Func<EnemyDogPack, IEnumerator>)Delegate
                    .CreateDelegate(
                        typeof(Func<
                            EnemyDogPack,
                            IEnumerator>),
                        AccessTools.Method(
                            typeof(EnemyDogPack),
                            "CirclingState"));

        private static readonly Func<
            EnemyDogPack,
            IEnumerator> DoHowlRoutine =
                (Func<EnemyDogPack, IEnumerator>)Delegate
                    .CreateDelegate(
                        typeof(Func<
                            EnemyDogPack,
                            IEnumerator>),
                        AccessTools.Method(
                            typeof(EnemyDogPack),
                            "DoHowlRoutine"));

        private static readonly List<
            EnemyWinterPackDogState> ActiveStates =
                new List<EnemyWinterPackDogState>(16);

        private static bool shuttingDown;
        private static bool roomHookSubscribed;

        private static bool IsEnabled =>
            BloodyBattleDifficulty.IsEnabled;

        internal static void Initialize()
        {
            shuttingDown = false;
            if (roomHookSubscribed)
            {
                BiomeGenerator.OnBiomeLeftRoom -=
                    ClearBuffsOnRoomChange;
            }
            BiomeGenerator.OnBiomeLeftRoom +=
                ClearBuffsOnRoomChange;
            roomHookSubscribed = true;
            Plugin.DebugLog(
                "[3B74.2] Winter Pack Dog armed: " +
                "circleRadius=+50%, perDeath=" +
                "speed+15%/attackInterval-20%.");
            Trace(
                "initialize: " +
                $"activeMode={IsEnabled}.");
        }

        internal static void SetDifficultyEnabled(bool enabled)
        {
            if (!enabled)
            {
                RestoreAll("blood battle disabled");
                return;
            }

            ConfigureActiveDogs();
        }

        internal static void Shutdown()
        {
            shuttingDown = true;
            RestoreAll("plugin shutdown");
            if (roomHookSubscribed)
            {
                BiomeGenerator.OnBiomeLeftRoom -=
                    ClearBuffsOnRoomChange;
                roomHookSubscribed = false;
            }
            ActiveStates.Clear();
        }

        private static void ClearBuffsOnRoomChange()
        {
            var states = new List<
                EnemyWinterPackDogState>(ActiveStates);
            var cleared = 0;
            for (var index = 0;
                 index < states.Count;
                 index++)
            {
                var state = states[index];
                if (state != null &&
                    state.ClearBuffsForRoomChange())
                {
                    cleared++;
                }
            }

            Trace(
                "roomChangeClear: " +
                $"cleared={cleared}.");
        }

        internal static void RegisterState(
            EnemyWinterPackDogState state)
        {
            if (state != null && !ActiveStates.Contains(state))
            {
                ActiveStates.Add(state);
            }
        }

        internal static void UnregisterState(
            EnemyWinterPackDogState state)
        {
            if (state != null)
            {
                ActiveStates.Remove(state);
            }
        }

        private static void RestoreAll(string reason)
        {
            var states = new List<
                EnemyWinterPackDogState>(ActiveStates);
            var restored = 0;
            for (var index = 0;
                 index < states.Count;
                 index++)
            {
                var state = states[index];
                if (state != null && state.RestoreNative())
                {
                    restored++;
                }
            }

            Trace(
                "restoreAll: " +
                $"reason={reason} restored={restored}.");
        }

        internal static List<EnemyDogPack> SnapshotDogs()
        {
            return DogsField?.GetValue(null)
                as List<EnemyDogPack>;
        }

        private static void ConfigureActiveDogs()
        {
            var dogs = SnapshotDogs();
            if (dogs == null)
            {
                return;
            }

            for (var index = 0; index < dogs.Count; index++)
            {
                var dog = dogs[index];
                if (dog == null ||
                    !dog.gameObject.activeInHierarchy ||
                    dog.health == null ||
                    dog.health.HP <= 0f)
                {
                    continue;
                }

                var state = dog.GetComponent<
                    EnemyWinterPackDogState>();
                if (state == null)
                {
                    state = dog.gameObject.AddComponent<
                        EnemyWinterPackDogState>();
                }
                state.Configure(dog);
            }
        }

        internal static void OnPackMemberDied(
            EnemyDogPack deadDog)
        {
            if (!IsEnabled || deadDog == null)
            {
                return;
            }

            var dogs = SnapshotDogs();
            if (dogs == null)
            {
                return;
            }

            var survivors = new List<EnemyDogPack>(dogs.Count);
            for (var index = 0; index < dogs.Count; index++)
            {
                var dog = dogs[index];
                if (dog == null ||
                    dog == deadDog ||
                    !dog.gameObject.activeInHierarchy ||
                    dog.health == null ||
                    dog.health.HP <= 0f)
                {
                    continue;
                }

                survivors.Add(dog);
            }

            if (survivors.Count == 0)
            {
                Trace(
                    "packDeath: " +
                    $"deadId={deadDog.GetInstanceID()} " +
                    "survivors=0.");
                return;
            }

            for (var index = 0;
                 index < survivors.Count;
                 index++)
            {
                var dog = survivors[index];
                var state = dog.GetComponent<
                    EnemyWinterPackDogState>();
                if (state == null)
                {
                    state = dog.gameObject.AddComponent<
                        EnemyWinterPackDogState>();
                    state.Configure(dog);
                }
                state.QueueDeathReaction();
            }

            Trace(
                "packDeath: " +
                $"deadId={deadDog.GetInstanceID()} " +
                $"survivors={survivors.Count}.");
        }

        internal static int GetBuffStacks(
            EnemyDogPack dog)
        {
            var state = dog != null
                ? dog.GetComponent<EnemyWinterPackDogState>()
                : null;
            return state != null ? state.BuffStacks : 0;
        }

        internal static IEnumerator NativeHowlRoutine(
            EnemyDogPack dog)
        {
            return dog != null
                ? DoHowlRoutine(dog)
                : null;
        }

        internal static void Trace(string message)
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
                        "3b74.2-runtime.log"),
                    $"{DateTime.Now:yyyy-MM-dd HH:mm:ss.fff} " +
                    $"{message}{Environment.NewLine}");
            }
            catch
            {
            }
        }

        [HarmonyPatch(
            typeof(EnemyDogPack),
            nameof(EnemyDogPack.OnEnable))]
        private static class OnEnablePatch
        {
            private static void Postfix(
                EnemyDogPack __instance)
            {
                if (!IsEnabled ||
                    shuttingDown ||
                    __instance == null)
                {
                    return;
                }

                var state = __instance.GetComponent<
                    EnemyWinterPackDogState>();
                if (state == null)
                {
                    state = __instance.gameObject.AddComponent<
                        EnemyWinterPackDogState>();
                }
                state.Configure(__instance);
            }
        }

        [HarmonyPatch(
            typeof(EnemyDogPack),
            nameof(EnemyDogPack.OnDisable))]
        private static class OnDisablePatch
        {
            private static void Postfix(
                EnemyDogPack __instance)
            {
                if (__instance == null)
                {
                    return;
                }

                var state = __instance.GetComponent<
                    EnemyWinterPackDogState>();
                if (state != null)
                {
                    state.Unregister();
                }
            }
        }

        [HarmonyPatch(
            typeof(EnemyDogPack),
            nameof(EnemyDogPack.OnDie))]
        private static class OnDiePatch
        {
            private static void Postfix(
                EnemyDogPack __instance)
            {
                OnPackMemberDied(__instance);
            }
        }

        [HarmonyPatch(
            typeof(EnemyDogPack),
            "PickNewAttackingDog")]
        private static class PickNewAttackingDogPatch
        {
            private static bool Prefix(
                EnemyDogPack __instance)
            {
                if (!IsEnabled || __instance == null)
                {
                    return true;
                }

                var stacks = GetBuffStacks(__instance);
                if (stacks <= 0)
                {
                    return true;
                }

                var dogs = SnapshotDogs();
                if (dogs == null || dogs.Count == 0)
                {
                    return false;
                }

                var interval = NativeAttackInterval *
                    Mathf.Pow(
                        AttackIntervalMultiplierPerDeath,
                        stacks);
                if (LastDogAttack(__instance) >=
                    Time.time - interval)
                {
                    return false;
                }

                var selected = dogs[
                    UnityEngine.Random.Range(
                        0,
                        dogs.Count)];
                if (selected != null &&
                    IsCircling(selected) &&
                    (!selected.health.IsCharmed ||
                     (CirclingTarget(__instance) != null &&
                      !CirclingTarget(__instance).isPlayer)))
                {
                    StartState(
                        selected,
                        selected.MeleeAttackState());
                    LastDogAttack(__instance) = Time.time;
                    Trace(
                        "attackInterval: " +
                        $"leaderId={__instance.GetInstanceID()} " +
                        $"stacks={stacks} " +
                        $"interval={interval:F3}s.");
                }
                return false;
            }
        }
    }

    [DisallowMultipleComponent]
    internal sealed class EnemyWinterPackDogState :
        MonoBehaviour
    {
        private EnemyDogPack dog;
        private float originalCircleRadius;
        private float originalSpeedMagnitude;
        private bool captured;
        private int buffStacks;
        private int pendingHowls;
        private bool processingHowls;
        private bool movementLocked;
        private Coroutine activeHowl;
        private int roomVersion;

        internal int BuffStacks
        {
            get { return buffStacks; }
        }

        internal void Configure(EnemyDogPack owner)
        {
            if (owner == null)
            {
                return;
            }

            dog = owner;
            if (!captured)
            {
                originalCircleRadius =
                    owner.CircleRadius;
                originalSpeedMagnitude =
                    Mathf.Abs(owner.PackCircleSpeed);
                captured = true;
            }

            buffStacks = 0;
            pendingHowls = 0;
            processingHowls = false;
            movementLocked = false;
            roomVersion = 0;
            owner.CircleRadius =
                originalCircleRadius *
                EnemyWinterPackDogMechanic
                    .CircleRadiusMultiplier;
            ApplySpeed();
            EnemyWinterPackDogMechanic.RegisterState(this);
            EnemyWinterPackDogMechanic.Trace(
                "configure: " +
                $"dogId={owner.GetInstanceID()} " +
                $"radius={owner.CircleRadius:F2} " +
                $"speed={owner.PackCircleSpeed:F3}.");
        }

        internal void QueueDeathReaction()
        {
            if (dog == null ||
                dog.health == null ||
                dog.health.HP <= 0f)
            {
                return;
            }

            pendingHowls++;
            if (!processingHowls)
            {
                StartCoroutine(ProcessQueuedHowls());
            }
        }

        private IEnumerator ProcessQueuedHowls()
        {
            processingHowls = true;
            var version = roomVersion;
            LockMovementForHowl();
            while (pendingHowls > 0 &&
                   version == roomVersion &&
                   IsValidLivingDog())
            {
                pendingHowls--;
                var howl = EnemyWinterPackDogMechanic
                    .NativeHowlRoutine(dog);
                if (howl != null)
                {
                    activeHowl =
                        dog.StartCoroutine(howl);
                    yield return activeHowl;
                    activeHowl = null;
                }

                if (version != roomVersion ||
                    !IsValidLivingDog())
                {
                    break;
                }

                buffStacks++;
                ApplySpeed();
                EnemyWinterPackDogMechanic.Trace(
                    "buff: " +
                    $"dogId={dog.GetInstanceID()} " +
                    $"stacks={buffStacks} " +
                    $"speed={dog.PackCircleSpeed:F3} " +
                    $"attackInterval=" +
                    $"{5f * Mathf.Pow(0.8f, buffStacks):F3}s.");
            }

            processingHowls = false;
            pendingHowls = 0;
            if (version == roomVersion &&
                IsValidLivingDog())
            {
                UnlockMovementAfterHowl();
            }
            else
            {
                movementLocked = false;
            }
        }

        private bool IsValidLivingDog()
        {
            return dog != null &&
                isActiveAndEnabled &&
                dog.health != null &&
                dog.health.HP > 0f;
        }

        private void LockMovementForHowl()
        {
            if (dog == null || movementLocked)
            {
                return;
            }

            var routine = EnemyWinterPackDogMechanic
                .CurrentStateRoutine(dog);
            if (routine != null)
            {
                dog.StopCoroutine(routine);
            }
            EnemyWinterPackDogMechanic
                .CurrentStateRoutine(dog) = null;
            EnemyWinterPackDogMechanic.IsCircling(dog) = false;
            dog.state.CURRENT_STATE =
                StateMachine.State.CustomAnimation;
            movementLocked = true;
        }

        private void UnlockMovementAfterHowl()
        {
            if (!movementLocked || dog == null)
            {
                return;
            }

            movementLocked = false;
            if (dog.state.CURRENT_STATE ==
                StateMachine.State.CustomAnimation)
            {
                EnemyWinterPackDogMechanic.StartState(
                    dog,
                    EnemyWinterPackDogMechanic.CirclingState(dog));
            }
        }

        internal bool ClearBuffsForRoomChange()
        {
            if (dog == null)
            {
                return false;
            }

            roomVersion++;
            StopAllCoroutines();
            if (activeHowl != null)
            {
                dog.StopCoroutine(activeHowl);
                activeHowl = null;
            }
            pendingHowls = 0;
            processingHowls = false;
            buffStacks = 0;
            ApplySpeed();
            UnlockMovementAfterHowl();
            return true;
        }

        private void ApplySpeed()
        {
            if (dog == null)
            {
                return;
            }

            var direction = dog.PackCircleSpeed >= 0f
                ? 1f
                : -1f;
            dog.PackCircleSpeed =
                direction *
                originalSpeedMagnitude *
                Mathf.Pow(
                    EnemyWinterPackDogMechanic
                        .SpeedMultiplierPerDeath,
                    buffStacks);
        }

        internal bool RestoreNative()
        {
            if (dog == null)
            {
                return false;
            }

            StopAllCoroutines();
            if (activeHowl != null)
            {
                dog.StopCoroutine(activeHowl);
                activeHowl = null;
            }
            pendingHowls = 0;
            processingHowls = false;
            if (movementLocked)
            {
                UnlockMovementAfterHowl();
            }
            movementLocked = false;
            dog.CircleRadius = originalCircleRadius;
            var direction = dog.PackCircleSpeed >= 0f
                ? 1f
                : -1f;
            dog.PackCircleSpeed =
                direction * originalSpeedMagnitude;
            buffStacks = 0;
            roomVersion = 0;
            return true;
        }

        internal void Unregister()
        {
            EnemyWinterPackDogMechanic.UnregisterState(this);
        }

        private void OnDisable()
        {
            StopAllCoroutines();
            activeHowl = null;
            pendingHowls = 0;
            processingHowls = false;
            movementLocked = false;
            if (dog != null)
            {
                dog.CircleRadius = originalCircleRadius;
            }
            EnemyWinterPackDogMechanic.UnregisterState(this);
        }
    }
}
