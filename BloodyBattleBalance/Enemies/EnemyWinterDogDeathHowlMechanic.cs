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
    internal static class EnemyWinterDogDeathHowlMechanic
    {
        private const string BurrowDogName =
            "Enemy Winter Burrow Dog";
        private const string ChargerDogName =
            "Enemy Winter Charger Dog";
        private const float BurrowDogSpeedMultiplier = 1.2f;
        private const float BurrowRecoveryMultiplier = 0.85f;
        private const float ChargerDogSpeedMultiplier = 1.1f;
        private const float ChargerAttackFrequencyMultiplier = 1.2f;

        private static readonly FieldInfo DogsField =
            AccessTools.Field(
                typeof(EnemyDog),
                "Dogs");

        private static readonly AccessTools.FieldRef<
            EnemyDog,
            float> IdleWait =
                AccessTools.FieldRefAccess<
                    EnemyDog,
                    float>(
                        "IdleWait");

        private static readonly Func<EnemyDog, IEnumerator>
            NativeHowlRoutine =
                (Func<EnemyDog, IEnumerator>)Delegate
                    .CreateDelegate(
                        typeof(Func<EnemyDog, IEnumerator>),
                        AccessTools.Method(
                            typeof(EnemyDog),
                            "DoHowlRoutine"));

        private static readonly Func<EnemyDog, IEnumerator>
            NativeActiveRoutine =
                (Func<EnemyDog, IEnumerator>)Delegate
                    .CreateDelegate(
                        typeof(Func<EnemyDog, IEnumerator>),
                        AccessTools.Method(
                            typeof(EnemyDog),
                            "ActiveRoutine"));

        private static readonly List<EnemyWinterDogBuffState>
            ActiveStates =
                new List<EnemyWinterDogBuffState>(16);

        private static bool initialized;
        private static bool shuttingDown;
        private static bool roomHookSubscribed;

        internal static bool IsEnabled =>
            initialized &&
            !shuttingDown &&
            BloodyBattleDifficulty.IsEnabled;

        internal static void Initialize()
        {
            shuttingDown = false;
            initialized = true;
            if (roomHookSubscribed)
            {
                BiomeGenerator.OnBiomeLeftRoom -=
                    ClearBuffsOnRoomChange;
            }
            BiomeGenerator.OnBiomeLeftRoom +=
                ClearBuffsOnRoomChange;
            roomHookSubscribed = true;
            Trace(
                "sequence 49/50 armed: same-type death howl; " +
                "49 speed=+20%/burrowRecovery=-15%, " +
                "50 attackFrequency=+20%/speed=+10%.");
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
            initialized = false;
            Trace("sequence 49/50 disabled.");
        }

        internal static void RegisterState(
            EnemyWinterDogBuffState state)
        {
            if (state != null &&
                !ActiveStates.Contains(state))
            {
                ActiveStates.Add(state);
            }
        }

        internal static void UnregisterState(
            EnemyWinterDogBuffState state)
        {
            if (state != null)
            {
                ActiveStates.Remove(state);
            }
        }

        internal static DogKind GetKind(EnemyDog dog)
        {
            if (dog == null ||
                dog.gameObject == null)
            {
                return DogKind.None;
            }

            var name = NormalizeTargetName(
                dog.gameObject.name);
            if (string.Equals(
                    name,
                    BurrowDogName,
                    StringComparison.Ordinal))
            {
                return DogKind.Burrow;
            }

            return string.Equals(
                name,
                ChargerDogName,
                StringComparison.Ordinal)
                ? DogKind.Charger
                : DogKind.None;
        }

        internal static float GetSpeedMultiplier(DogKind kind)
        {
            return kind == DogKind.Burrow
                ? BurrowDogSpeedMultiplier
                : ChargerDogSpeedMultiplier;
        }

        internal static float GetRecoveryMultiplier(
            DogKind kind)
        {
            return kind == DogKind.Burrow
                ? BurrowRecoveryMultiplier
                : 1f;
        }

        internal static float GetAttackFrequencyMultiplier(
            DogKind kind)
        {
            return kind == DogKind.Charger
                ? ChargerAttackFrequencyMultiplier
                : 1f;
        }

        internal static IEnumerator NativeHowl(EnemyDog dog)
        {
            return dog != null
                ? NativeHowlRoutine(dog)
                : null;
        }

        internal static IEnumerator NativeActive(EnemyDog dog)
        {
            return dog != null
                ? NativeActiveRoutine(dog)
                : null;
        }

        internal static void ResetIdleWait(EnemyDog dog)
        {
            if (dog != null)
            {
                IdleWait(dog) = 0f;
            }
        }

        private static List<EnemyDog> SnapshotDogs()
        {
            return DogsField?.GetValue(null)
                as List<EnemyDog>;
        }

        private static void ConfigureActiveDogs()
        {
            var dogs = SnapshotDogs();
            if (dogs == null)
            {
                return;
            }

            for (var index = 0;
                 index < dogs.Count;
                 index++)
            {
                var dog = dogs[index];
                if (dog == null ||
                    !dog.gameObject.activeInHierarchy ||
                    dog.health == null ||
                    dog.health.HP <= 0f ||
                    GetKind(dog) == DogKind.None)
                {
                    continue;
                }

                ConfigureDog(dog);
            }
        }

        private static void ConfigureDog(EnemyDog dog)
        {
            var state =
                dog.GetComponent<EnemyWinterDogBuffState>();
            if (state == null)
            {
                state =
                    dog.gameObject
                        .AddComponent<EnemyWinterDogBuffState>();
            }
            state.Configure(dog);
        }

        private static void OnDogDied(EnemyDog deadDog)
        {
            if (!IsEnabled ||
                deadDog == null)
            {
                return;
            }

            var kind = GetKind(deadDog);
            if (kind == DogKind.None)
            {
                return;
            }

            var dogs = SnapshotDogs();
            if (dogs == null)
            {
                return;
            }

            var survivors =
                new List<EnemyDog>(
                    dogs.Count);
            for (var index = 0;
                 index < dogs.Count;
                 index++)
            {
                var dog = dogs[index];
                if (dog == null ||
                    ReferenceEquals(dog, deadDog) ||
                    !dog.gameObject.activeInHierarchy ||
                    dog.health == null ||
                    dog.health.HP <= 0f ||
                    GetKind(dog) != kind)
                {
                    continue;
                }

                survivors.Add(dog);
            }

            for (var index = 0;
                 index < survivors.Count;
                 index++)
            {
                var survivor = survivors[index];
                var state =
                    survivor.GetComponent<
                        EnemyWinterDogBuffState>();
                if (state == null)
                {
                    state =
                        survivor.gameObject
                            .AddComponent<
                                EnemyWinterDogBuffState>();
                    state.Configure(survivor);
                }
                state.QueueDeathReaction();
            }

            Trace(
                "same-type death: " +
                $"kind={kind}, " +
                $"deadId={deadDog.GetInstanceID()}, " +
                $"survivors={survivors.Count}.");
        }

        private static void ClearBuffsOnRoomChange()
        {
            var states =
                new List<EnemyWinterDogBuffState>(
                    ActiveStates);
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
                "room change clear: " +
                $"cleared={cleared}.");
        }

        private static void RestoreAll(string reason)
        {
            var states =
                new List<EnemyWinterDogBuffState>(
                    ActiveStates);
            var restored = 0;
            for (var index = 0;
                 index < states.Count;
                 index++)
            {
                var state = states[index];
                if (state != null &&
                    state.RestoreNative())
                {
                    restored++;
                }
            }

            Trace(
                "restore all: " +
                $"reason={reason}, restored={restored}.");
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

            return StripSpawnIndexSuffix(name);
        }

        private static string StripSpawnIndexSuffix(string name)
        {
            if (!name.EndsWith(")", StringComparison.Ordinal))
            {
                return name;
            }

            var openParenthesis = name.LastIndexOf(
                " (",
                StringComparison.Ordinal);
            if (openParenthesis < 0)
            {
                return name;
            }

            var slash = name.IndexOf(
                '/',
                openParenthesis + 2);
            if (slash < 0 ||
                slash >= name.Length - 1)
            {
                return name;
            }

            if (!int.TryParse(
                    name.Substring(
                        openParenthesis + 2,
                        slash - openParenthesis - 2),
                    out _) ||
                !int.TryParse(
                    name.Substring(
                        slash + 1,
                        name.Length - slash - 2),
                    out _))
            {
                return name;
            }

            return name
                .Substring(0, openParenthesis)
                .TrimEnd();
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
                        "3b93.0-runtime.log"),
                    $"{DateTime.Now:yyyy-MM-dd HH:mm:ss.fff} " +
                    "[3B93.0] " +
                    $"{message}{Environment.NewLine}");
            }
            catch
            {
            }
        }

        [HarmonyPatch(
            typeof(EnemyDog),
            nameof(EnemyDog.OnEnable))]
        private static class OnEnablePatch
        {
            [HarmonyPostfix]
            private static void Postfix(
                EnemyDog __instance)
            {
                if (GetKind(__instance) != DogKind.None)
                {
                    ConfigureDog(__instance);
                }
            }
        }

        [HarmonyPatch(
            typeof(EnemyDog),
            nameof(EnemyDog.OnDie))]
        private static class OnDiePatch
        {
            [HarmonyPostfix]
            private static void Postfix(
                EnemyDog __instance)
            {
                OnDogDied(__instance);
            }
        }

        [HarmonyPatch(
            typeof(EnemyDog),
            nameof(EnemyDog.OnDisable))]
        private static class OnDisablePatch
        {
            [HarmonyPrefix]
            private static void Prefix(
                EnemyDog __instance)
            {
                if (__instance == null)
                {
                    return;
                }

                var state =
                    __instance.GetComponent<
                        EnemyWinterDogBuffState>();
                if (state != null)
                {
                    state.RestoreNative();
                    state.Unregister();
                }
            }
        }
    }

    internal enum DogKind
    {
        None,
        Burrow,
        Charger
    }

    [DisallowMultipleComponent]
    internal sealed class EnemyWinterDogBuffState :
        MonoBehaviour
    {
        private EnemyDog dog;
        private DogKind kind;
        private float originalMaxSpeed;
        private float originalHopMoveSpeed;
        private float originalBurrowMoveSpeed;
        private float originalBurrowRecovery;
        private float originalMeleeCooldown;
        private bool captured;
        private int buffStacks;
        private int pendingHowls;
        private bool processingHowls;
        private bool movementLocked;
        private Coroutine activeHowl;
        private int roomVersion;

        internal void Configure(EnemyDog owner)
        {
            if (owner == null)
            {
                return;
            }

            dog = owner;
            kind =
                EnemyWinterDogDeathHowlMechanic
                    .GetKind(owner);
            if (!captured)
            {
                originalMaxSpeed = owner.maxSpeed;
                originalHopMoveSpeed =
                    owner.hopMoveSpeed;
                originalBurrowMoveSpeed =
                    owner.BurrowMoveSpeed;
                originalBurrowRecovery =
                    owner.BurrowStunnedDuration;
                originalMeleeCooldown =
                    owner.MeleeAttackCooldown;
                captured = true;
            }

            buffStacks = 0;
            pendingHowls = 0;
            processingHowls = false;
            movementLocked = false;
            roomVersion = 0;
            ApplyBuffs();
            EnemyWinterDogDeathHowlMechanic.RegisterState(this);
            EnemyWinterDogDeathHowlMechanic.Trace(
                "configure: " +
                $"kind={kind}, " +
                $"dogId={owner.GetInstanceID()}, " +
                $"maxSpeed={owner.maxSpeed:F3}, " +
                $"hopSpeed={owner.hopMoveSpeed:F3}, " +
                $"burrowSpeed={owner.BurrowMoveSpeed:F3}, " +
                $"burrowRecovery={owner.BurrowStunnedDuration:F3}, " +
                $"attackCooldown={owner.MeleeAttackCooldown:F3}.");
        }

        internal void QueueDeathReaction()
        {
            if (!IsValidLivingDog())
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
                var howl =
                    EnemyWinterDogDeathHowlMechanic
                        .NativeHowl(dog);
                if (howl != null)
                {
                    var originalSkip = dog.SkipHowlRoutines;
                    dog.SkipHowlRoutines = false;
                    activeHowl = dog.StartCoroutine(howl);
                    dog.SkipHowlRoutines = originalSkip;
                    yield return activeHowl;
                    activeHowl = null;
                }

                if (version != roomVersion ||
                    !IsValidLivingDog())
                {
                    break;
                }

                buffStacks++;
                ApplyBuffs();
                EnemyWinterDogDeathHowlMechanic.Trace(
                    "buff applied: " +
                    $"kind={kind}, " +
                    $"dogId={dog.GetInstanceID()}, " +
                    $"stacks={buffStacks}, " +
                    $"maxSpeed={dog.maxSpeed:F3}, " +
                    $"hopSpeed={dog.hopMoveSpeed:F3}, " +
                    $"burrowSpeed={dog.BurrowMoveSpeed:F3}, " +
                    $"burrowRecovery={dog.BurrowStunnedDuration:F3}, " +
                    $"attackCooldown={dog.MeleeAttackCooldown:F3}.");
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
                dog.gameObject.activeInHierarchy &&
                dog.health != null &&
                dog.health.HP > 0f;
        }

        private void LockMovementForHowl()
        {
            if (dog == null ||
                movementLocked)
            {
                return;
            }

            dog.StopAllCoroutines();
            dog.state.CURRENT_STATE =
                StateMachine.State.CustomAnimation;
            movementLocked = true;
        }

        private void UnlockMovementAfterHowl()
        {
            if (!movementLocked ||
                dog == null)
            {
                return;
            }

            movementLocked = false;
            if (!dog.isActiveAndEnabled)
            {
                return;
            }

            dog.state.CURRENT_STATE =
                StateMachine.State.Idle;
            EnemyWinterDogDeathHowlMechanic
                .ResetIdleWait(dog);
            var active =
                EnemyWinterDogDeathHowlMechanic
                    .NativeActive(dog);
            if (active != null)
            {
                dog.StartCoroutine(active);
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
            ApplyBuffs();
            UnlockMovementAfterHowl();
            return true;
        }

        private void ApplyBuffs()
        {
            if (dog == null)
            {
                return;
            }

            var speedMultiplier =
                Mathf.Pow(
                    EnemyWinterDogDeathHowlMechanic
                        .GetSpeedMultiplier(kind),
                    buffStacks);
            dog.maxSpeed =
                originalMaxSpeed *
                speedMultiplier;
            dog.hopMoveSpeed =
                originalHopMoveSpeed *
                speedMultiplier;

            if (kind == DogKind.Burrow)
            {
                dog.BurrowMoveSpeed =
                    originalBurrowMoveSpeed *
                    speedMultiplier;
                dog.BurrowStunnedDuration =
                    originalBurrowRecovery *
                    Mathf.Pow(
                        EnemyWinterDogDeathHowlMechanic
                            .GetRecoveryMultiplier(kind),
                        buffStacks);
            }
            else if (kind == DogKind.Charger)
            {
                dog.MeleeAttackCooldown =
                    originalMeleeCooldown /
                    Mathf.Pow(
                        EnemyWinterDogDeathHowlMechanic
                            .GetAttackFrequencyMultiplier(kind),
                        buffStacks);
            }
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
            dog.maxSpeed = originalMaxSpeed;
            dog.hopMoveSpeed = originalHopMoveSpeed;
            dog.BurrowMoveSpeed =
                originalBurrowMoveSpeed;
            dog.BurrowStunnedDuration =
                originalBurrowRecovery;
            dog.MeleeAttackCooldown =
                originalMeleeCooldown;
            buffStacks = 0;
            return true;
        }

        internal void Unregister()
        {
            EnemyWinterDogDeathHowlMechanic
                .UnregisterState(this);
        }

        private void OnDisable()
        {
            RestoreNative();
            Unregister();
        }
    }
}
