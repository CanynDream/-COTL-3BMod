using BloodyBattleBalance.UI;
using HarmonyLib;
using Map;
using MMBiomeGeneration;
using MMRoomGeneration;
using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using MMTools;
using UnityEngine;
using UnityEngine.AddressableAssets;
using UnityEngine.ResourceManagement.AsyncOperations;
using UnityEngine.SceneManagement;

namespace BloodyBattleBalance.TestRoom
{
    internal enum BossRouteKind
    {
        Prefab,
        RoomPrefab,
        Scene
    }

    internal sealed class BossRoute
    {
        internal BossRoute(
            int commandIndex,
            string chineseName,
            string englishName,
            string addressKey,
            BossRouteKind kind,
            string sceneName)
        {
            CommandIndex = commandIndex;
            ChineseName = chineseName;
            EnglishName = englishName;
            AddressKey = addressKey;
            Kind = kind;
            SceneName = sceneName;
        }

        internal int CommandIndex { get; private set; }

        internal string CommandText =>
            CommandIndex.ToString("D2");

        internal string ChineseName { get; private set; }

        internal string EnglishName { get; private set; }

        internal string AddressKey { get; private set; }

        internal BossRouteKind Kind { get; private set; }

        internal string SceneName { get; private set; }

        internal string DisplayName =>
            ChineseName + " / " + EnglishName;
    }

    internal static class BossRouteCatalog
    {
        private static readonly BossRoute[] LegacyRoutes =
        {
            new BossRoute(1, "Leshy", "Leshy",
                "6b783899cfde47f43b6964ab677504c6", BossRouteKind.Prefab, ""),
            new BossRoute(2, "Heket", "Heket",
                "9bffed9ff0ef1cd42842899a81157f46", BossRouteKind.Prefab, ""),
            new BossRoute(3, "Kallamar", "Kallamar",
                "68a5ccdbcd0fe4130b3b7c6576b39486", BossRouteKind.Prefab, ""),
            new BossRoute(4, "Shamura", "Shamura",
                "7ec9fe71857cd4c31891a1d064643bdd", BossRouteKind.Prefab, ""),
            new BossRoute(5, "Marchosias", "Marchosias",
                "4321a2714ffacd34c91bffaf02003104", BossRouteKind.Scene,
                "Dungeon Boss Wolf"),
            new BossRoute(6, "Yngya", "Yngya",
                "d355189caae054140ad24bef74fd885d", BossRouteKind.Scene,
                "Dungeon Boss Yngya"),
            new BossRoute(7, "Narinder", "The One Who Waits",
                "d74465d6411b742c3abf8fd0e2ee4e7c", BossRouteKind.Scene,
                "Dungeon Boss 5"),
            new BossRoute(8, "Abas", "Abas",
                "d30856c3265f604479075c6c8def2b8f", BossRouteKind.Prefab, ""),
            new BossRoute(9, "Warrior Trio", "Warrior Trio",
                "3897861a9180cfc46a162b17304a82f5", BossRouteKind.Prefab, ""),
            new BossRoute(10, "King of Lambs", "King of Lambs",
                "5c9eb4d8a18ccce4eafdf1eb52adcdb7", BossRouteKind.Prefab, ""),
            new BossRoute(11, "King of Lambs NG+", "King of Lambs NG+",
                "526b46b3e982e5e4997e369f31d31b97", BossRouteKind.Prefab, ""),
            new BossRoute(12, "King Jailer", "King Jailer",
                "44ad9e8c8bc6010418f35aa755992f77", BossRouteKind.Prefab, ""),
            new BossRoute(13, "King Jailer NG+", "King Jailer NG+",
                "f704ccadfc97b624fad20ecda8ee12cb", BossRouteKind.Prefab, ""),
            new BossRoute(14, "Dorry", "Dorry",
                "d48cb555b82b3fb4295aa44d056896eb", BossRouteKind.Prefab, ""),
            new BossRoute(15, "Dorry NG+", "Dorry NG+",
                "4ee5a4ee76fdf2047a227c57697bfe60", BossRouteKind.Prefab, ""),
            new BossRoute(16, "Brogy", "Brogy",
                "022e29b0dbca337458feb7f6997c3881", BossRouteKind.Prefab, ""),
            new BossRoute(17, "Brogy NG+", "Brogy NG+",
                "ba6c63307d3c55d4196db395afef1d4f", BossRouteKind.Prefab, ""),
            new BossRoute(18, "Thoas", "Thoas",
                "2a5666fd577cd4948b7c5b78bc9d4ffb", BossRouteKind.Prefab, ""),
            new BossRoute(19, "Thoas NG+", "Thoas NG+",
                "b652fe5412ddc42468f208bc0fec304c", BossRouteKind.Prefab, ""),
            new BossRoute(20, "Pet Guardian", "Pet Guardian",
                "c14db5507d239e14eba1adc91dc7d0e4", BossRouteKind.Prefab, ""),
            new BossRoute(21, "Witness Ipos", "Witness Ipos",
                "2003c71a9d32d1943b9b29bdd6b5f2b3", BossRouteKind.Prefab, ""),
            new BossRoute(22, "Witness Mammon", "Witness Mammon",
                "dc34f388dc4b903428151070baa8a27d", BossRouteKind.Prefab, ""),
            new BossRoute(23, "Rot Diseased Bat", "Rot Diseased Bat",
                "43504cb5d11924cc88f3bce47520d368", BossRouteKind.Prefab, ""),
            new BossRoute(24, "Winter Lightning Cross", "Winter Lightning Cross",
                "04807925c12374ae9b2db70fce03735c", BossRouteKind.Prefab, ""),
            new BossRoute(25, "The Executioner", "The Executioner",
                "9889aaf31bcb41d4a800685ce193373e", BossRouteKind.RoomPrefab, ""),
            new BossRoute(26, "Barbatos", "Barbatos",
                "8a996d6de67a84eb3ba6ccef8755e42c", BossRouteKind.Prefab, ""),
            new BossRoute(27, "Barbatos Juiced", "Barbatos Juiced",
                "af9b42b53cc52ba4d998fbf938f3d418", BossRouteKind.Prefab, ""),
            new BossRoute(28, "Valefar", "Valefar",
                "e395baa835fd54ec0998528fca6c8318", BossRouteKind.Prefab, ""),
            new BossRoute(29, "Valefar Juiced", "Valefar Juiced",
                "c7a48b4a5515ecb47b99fb7ac512052a", BossRouteKind.Prefab, ""),
            new BossRoute(30, "Amdusias", "Amdusias",
                "f17a3ec2f2b0e46deac4755b2aa8085b", BossRouteKind.Prefab, ""),
            new BossRoute(31, "Amdusias Juiced", "Amdusias Juiced",
                "1ced43bf6289a48428c6c14ac994dce6", BossRouteKind.Prefab, ""),
            new BossRoute(32, "Witness Agares", "Witness Agares",
                "40358e153bd4e4404a73e34cc0061df6", BossRouteKind.Prefab, ""),
            new BossRoute(33, "Witness Agares Juiced", "Witness Agares Juiced",
                "439e68e814292394495824944309ef91", BossRouteKind.Prefab, ""),
            new BossRoute(34, "Eligos", "Eligos",
                "48fc3abef2180344f85bfd8b083c34b2", BossRouteKind.Prefab, ""),
            new BossRoute(35, "Eligos Juiced", "Eligos Juiced",
                "317cc9105b327f445b73792d14159d0b", BossRouteKind.Prefab, ""),
            new BossRoute(36, "Gusion Easy", "Gusion Easy",
                "a524f9dd2ff2b354db51123d7e309e6b", BossRouteKind.Prefab, ""),
            new BossRoute(37, "Gusion", "Gusion",
                "4cf31771c8dfbd142981458be6c83480", BossRouteKind.Prefab, ""),
            new BossRoute(38, "Gusion Juiced", "Gusion Juiced",
                "7d9b423b78d4b2a499dc534546dc6ce5", BossRouteKind.Prefab, ""),
            new BossRoute(39, "Zepar Variant", "Zepar Variant",
                "c3b270d2c33b7704aaeeb40198ed87b0", BossRouteKind.Prefab, ""),
            new BossRoute(40, "Zepar", "Zepar",
                "868298f7878ae43699a842b0b5c540b3", BossRouteKind.Prefab, ""),
            new BossRoute(41, "Zepar Juiced", "Zepar Juiced",
                "63297816c43b79145a623fb284419623", BossRouteKind.Prefab, ""),
            new BossRoute(42, "Witness Bathin", "Witness Bathin",
                "36507951ad8ae4caf8ca85416bbbcaa0", BossRouteKind.Prefab, ""),
            new BossRoute(43, "Witness Bathin Juiced", "Witness Bathin Juiced",
                "61f566799008fe84496ca68b2546f35e", BossRouteKind.Prefab, ""),
            new BossRoute(44, "Saleos", "Saleos",
                "e9c495d2286a0a24aab238e9aed08443", BossRouteKind.Prefab, ""),
            new BossRoute(45, "Saleos Juiced", "Saleos Juiced",
                "29ce9dca05e56b2408ffe121f6ffd292", BossRouteKind.Prefab, ""),
            new BossRoute(46, "Haborym", "Haborym",
                "ea025bccf42cf49fe8fd6f6548e218c8", BossRouteKind.Prefab, ""),
            new BossRoute(47, "Haborym Juiced", "Haborym Juiced",
                "428a5c5e1c6ad984496031acd48ea9b3", BossRouteKind.Prefab, ""),
            new BossRoute(48, "Baalzebub", "Baalzebub",
                "a6294ac52850746e68ea8a888e18d3e4", BossRouteKind.Prefab, ""),
            new BossRoute(49, "Baalzebub Juiced", "Baalzebub Juiced",
                "947e637149f375847a5365bbf1192ed0", BossRouteKind.Prefab, ""),
            new BossRoute(50, "Witness Astaroth", "Witness Astaroth",
                "de2c7e3bf603c4c2ea9e15f8e323c12f", BossRouteKind.Prefab, ""),
            new BossRoute(51, "Witness Astaroth Juiced", "Witness Astaroth Juiced",
                "805c8b937ca3007429c68bf53e70cb5a", BossRouteKind.Prefab, ""),
            new BossRoute(52, "Focalor", "Focalor",
                "ac2e360932327ca469eb923e8ad2ce13", BossRouteKind.Prefab, ""),
            new BossRoute(53, "Vephar", "Vephar",
                "47c52326fde11e145847dbf6e188e24d", BossRouteKind.Prefab, ""),
            new BossRoute(54, "Vephar Splitter", "Vephar Splitter",
                "6077b25b4725884479d3388b49e2e1a8", BossRouteKind.Prefab, ""),
            new BossRoute(55, "Hauras", "Hauras",
                "1944a8b2d9171b2438986bd568d4fea8", BossRouteKind.Prefab, ""),
            new BossRoute(56, "Witness Allocer", "Witness Allocer",
                "29f31ca83f6d9e44c9d984023c3b1fb1", BossRouteKind.Prefab, "")
        };

        private static readonly int[] LegacyCommandIndexes =
        {
            1, 2, 3, 4, 5, 6, 7, 8, 9, 10,
            12, 18, 20, 21, 22, 23, 24, 25, 26, 27,
            28, 29, 30, 31, 32, 33, 34, 35, 36, 37,
            38, 39, 40, 41, 42, 43, 44, 45, 46, 47,
            48, 49, 50, 51, 52, 53, 54, 55, 56
        };

        private static readonly BossRoute[] Routes =
            CreateRoutes();

        private static BossRoute[] CreateRoutes()
        {
            if (LegacyCommandIndexes.Length != 49)
            {
                throw new InvalidOperationException(
                    "BOSS3.9 requires 49 retained Boss routes.");
            }

            var result = new BossRoute[LegacyCommandIndexes.Length];
            for (var index = 0;
                 index < LegacyCommandIndexes.Length;
                 index++)
            {
                var legacyIndex = LegacyCommandIndexes[index];
                var legacyRoute = LegacyRoutes.First(route =>
                    route.CommandIndex == legacyIndex);
                result[index] = new BossRoute(
                    index + 1,
                    legacyRoute.ChineseName,
                    legacyRoute.EnglishName,
                    legacyRoute.AddressKey,
                    legacyRoute.Kind,
                    legacyRoute.SceneName);
            }

            return result;
        }

        private static readonly Dictionary<int, BossRoute> ByIndex =
            Routes.ToDictionary(route => route.CommandIndex);

        internal static int Count => Routes.Length;

        internal static IEnumerable<BossRoute> All => Routes;

        internal static bool TryGet(
            int commandIndex,
            out BossRoute route)
        {
            return ByIndex.TryGetValue(commandIndex, out route);
        }
    }

    internal sealed class BossLabController : MonoBehaviour
    {
        private const string DiagnosticPrefix = "[BOSS2.1]";
        private const string DiagnosticFileName = "boss2.1-runtime.log";
        private const string NormalDungeonScene = "Dungeon1";
        private const float LoadTimeout = 20f;
        private const float SceneBossTimeout = 90f;
        private const float NormalBossRoomTimeout = 90f;
        private const float PlayerArenaOffset = 4f;
        private const float PlayerArenaSpacing = 1.5f;
        private const int HeketBossIndex = 2;
        private const int KallamarBossIndex = 3;
        private const int ShamuraBossIndex = 4;
        private const int MarchosiasBossIndex = 5;
        private const int YngyaBossIndex = 6;
        private const int DeathCatBossIndex = 7;
        private const int DeathCatFirstPhase = 1;
        private const int DeathCatSecondPhase = 2;
        private const int LeshyBossIndex = 1;
        private const int ZeparVariantBossIndex = 32;
        private static readonly FieldInfo DualPartnerField =
            typeof(EnemyDual).GetField(
                "partner",
                BindingFlags.Instance |
                BindingFlags.NonPublic);
        private static readonly FieldInfo WormSpawnableAssetsField =
            typeof(EnemyWormBoss).GetField(
                "loadedP1SpawnablesList",
                BindingFlags.Instance |
                BindingFlags.NonPublic);
        private static readonly FieldInfo BiomeRoomGenerateField =
            typeof(BiomeRoom).GetField(
                "_generateRoom",
                BindingFlags.Instance |
                BindingFlags.NonPublic);
        private static readonly FieldInfo CurrentMiniBossField =
            typeof(MiniBossManager).GetField(
                "CurrentMiniBoss",
                BindingFlags.Instance |
                BindingFlags.NonPublic);
        private static readonly FieldInfo MiniBossIntroPlayedField =
            typeof(MiniBossManager).GetField(
                "introPlayed",
                BindingFlags.Instance |
                BindingFlags.NonPublic);
        private static readonly FieldInfo EnemyRoundsCombatBeganField =
            typeof(EnemyRoundsBase).GetField(
                "combatBegan",
                BindingFlags.Instance |
                BindingFlags.NonPublic);
        private static readonly MethodInfo EnemyRoundsSpawnMethod =
            typeof(EnemyRoundsRandom).GetMethod(
                "SpawnEnemies",
                BindingFlags.Instance |
                BindingFlags.NonPublic);
        private static readonly FieldInfo EnemyRoundsPreloadedField =
            typeof(EnemyRoundsRandom).GetField(
                "isPreloaded",
                BindingFlags.Instance |
                BindingFlags.NonPublic);
        private static readonly FieldInfo EnemyRoundsLoadedField =
            typeof(EnemyRoundsRandom).GetField(
                "enemyRounds",
                BindingFlags.Instance |
                BindingFlags.NonPublic);
        private static readonly MethodInfo ConversationAdvanceMethod =
            typeof(MMConversation).GetMethod(
                "HandleNextClicked",
                BindingFlags.Instance |
                BindingFlags.NonPublic);
        private static readonly MethodInfo FrogSpawnMiniBossesMethod =
            typeof(EnemyFrogBoss).GetMethod(
                "SpawnMiniBosses",
                BindingFlags.Instance |
                BindingFlags.NonPublic);

        private readonly List<AsyncOperationHandle<GameObject>>
            handles =
                new List<AsyncOperationHandle<GameObject>>();
        private readonly List<Health> targetHealths =
            new List<Health>();

        internal static bool AutomatedInteractHeld { get; private set; }

        private TestRoomController owner;
        private PlayerFarming player;
        private BossRoute currentRoute;
        private GameObject sessionRoot;
        private GameObject lastLoadedInstance;
        private GameObject normalBossRoomRoot;
        private Vector3 normalBossSpawnPosition;
        private Coroutine loadRoutine;
        private int deathCatTestPhase = DeathCatFirstPhase;
        private bool shuttingDown;
        private float nextActiveRouteTrace;
        private float nextAutomatedConversationAdvance;
        private bool lastAutomatedInteractHeld;
        private float automatedYngyaCustomAnimationStartedAt = -1f;
        private bool automatedYngyaFallbackTriggered;
        private bool zeparVariantSpawnRequested;
        private int automatedSweepLastIndex;

        internal bool HasActiveRoute =>
            currentRoute != null;

        internal bool IsLoading =>
            loadRoutine != null;

        internal string CurrentRouteText =>
            currentRoute == null
                ? "none"
                : $"boss {currentRoute.CommandText} " +
                  currentRoute.DisplayName;

        internal void Initialize(
            TestRoomController controller,
            PlayerFarming ownerPlayer)
        {
            owner = controller;
            player = ownerPlayer;
            Trace(
                "controller initialized: " +
                $"owner={(owner != null)}, " +
                $"player={(player != null)}.");
        }

        internal void ConfigureAutomatedSweep(
            int lastIndex)
        {
            automatedSweepLastIndex =
                Mathf.Max(0, lastIndex);
        }

        private void Update()
        {
            AutomatedInteractHeld =
                currentRoute != null &&
                currentRoute.CommandIndex == YngyaBossIndex &&
                IsAutomatedRoute(currentRoute.CommandIndex);
            if (AutomatedInteractHeld != lastAutomatedInteractHeld)
            {
                lastAutomatedInteractHeld = AutomatedInteractHeld;
                Trace(
                    $"automated interact gate changed: " +
                    $"held={AutomatedInteractHeld}, " +
                    $"route={CurrentRouteText}.");
            }
            TryRecoverAutomatedYngyaIntro();

            if (currentRoute != null)
            {
                AdvanceAutomatedConversation(
                    currentRoute.CommandIndex);
            }

            if (!HasActiveRoute ||
                normalBossRoomRoot == null ||
                Time.unscaledTime < nextActiveRouteTrace)
            {
                return;
            }

            nextActiveRouteTrace =
                Time.unscaledTime + 2f;
            var activePlayer = PlayerFarming.Instance;
            Trace(
                "active route probe: " +
                $"route={CurrentRouteText}, " +
                $"frame={Time.frameCount}, " +
                $"transition={MMTransition.IsPlaying}, " +
                $"player={(activePlayer != null)}, " +
                $"state={(activePlayer != null && activePlayer.state != null ? activePlayer.state.CURRENT_STATE.ToString() : "none")}, " +
                $"gotoActive={(activePlayer != null && activePlayer.GoToAndStopping)}, " +
                $"position={(activePlayer != null ? activePlayer.transform.position.ToString() : "none")}, " +
                $"room={(normalBossRoomRoot != null ? normalBossRoomRoot.name : "none")}, " +
                $"healths={targetHealths.Count}, " +
                $"living={targetHealths.Count(health => health != null && health.HP > 0f)}.");
        }

        internal void LoadBoss(
            int commandIndex,
            Action<string> report,
            int bossPhase = DeathCatFirstPhase)
        {
            BossRoute route;
            if (!BossRouteCatalog.TryGet(
                    commandIndex,
                    out route))
            {
                Trace(
                    $"load rejected: unknown index={commandIndex}.");
                report?.Invoke(
                    $"BOSS index must be 01-{BossRouteCatalog.Count:D2}.");
                return;
            }

            if (loadRoutine != null)
            {
                StopCoroutine(loadRoutine);
                loadRoutine = null;
            }

            currentRoute = route;
            deathCatTestPhase = commandIndex == DeathCatBossIndex &&
                                bossPhase == DeathCatSecondPhase
                ? DeathCatSecondPhase
                : DeathCatFirstPhase;
            automatedYngyaCustomAnimationStartedAt = -1f;
            automatedYngyaFallbackTriggered = false;
            Trace(
                $"load requested: index={route.CommandText}, " +
                $"catalogKind={route.Kind}, key={route.AddressKey}, " +
                $"scene={route.SceneName}, " +
                $"deathCatPhase={(commandIndex == DeathCatBossIndex ? deathCatTestPhase : 0)}, " +
                $"player={(player != null)}, owner={(owner != null)}.");
            loadRoutine = StartCoroutine(
                LoadRouteRoutine(
                    route,
                    report));
            Trace(
                $"coroutine started: index={route.CommandText}, " +
                $"handle={(loadRoutine != null)}.");
        }

        internal void Restart(Action<string> report)
        {
            if (currentRoute == null)
            {
                report?.Invoke(
                    "No BOSS is active. Use boss 01-49 first.");
                return;
            }

            var route = currentRoute;
            report?.Invoke(
                $"Restarting boss {route.CommandText}: " +
                route.DisplayName + ".");
            LoadBoss(
                route.CommandIndex,
                report,
                deathCatTestPhase);
        }

        internal void AdvancePhase(Action<string> report)
        {
            var health = FindPhaseTarget();
            if (health == null ||
                health.HP <= 0f ||
                health.totalHP <= 0f)
            {
                report?.Invoke(
                    "No living target BOSS is available for phase next.");
                return;
            }

            var profile =
                BossHealthPhaseRules.Resolve(health);
            if (profile == null ||
                profile.Thresholds.Count == 0)
            {
                report?.Invoke(
                    "No health-driven phase threshold was found " +
                    $"for {CurrentRouteText}.");
                return;
            }

            var normalized =
                Mathf.Clamp01(
                    health.HP /
                    health.totalHP);
            var nextThreshold = float.NaN;
            foreach (var threshold in profile.Thresholds)
            {
                if (threshold <
                    normalized -
                    0.0005f)
                {
                    nextThreshold = threshold;
                    break;
                }
            }

            if (float.IsNaN(nextThreshold))
            {
                report?.Invoke(
                    "BOSS is already in the final health phase.");
                return;
            }

            player = player != null
                ? player
                : PlayerFarming.Instance;
            if (player == null)
            {
                report?.Invoke(
                    "No player is available to deliver phase damage.");
                return;
            }

            var targetHealth =
                Mathf.Max(
                    0.01f,
                    health.totalHP *
                    nextThreshold -
                    health.totalHP *
                    0.001f);
            var damage =
                Mathf.Max(
                    0f,
                    health.HP -
                    targetHealth);
            if (damage <= 0f)
            {
                report?.Invoke(
                    "No positive phase-crossing damage could be calculated.");
                return;
            }

            var before =
                health.HP /
                health.totalHP;
            health.DealDamage(
                damage,
                player.gameObject,
                player.transform.position,
                false,
                Health.AttackTypes.Melee,
                true);
            report?.Invoke(
                $"phase next: {before:P1} -> " +
                $"{health.HP / health.totalHP:P1}; " +
                $"native threshold={nextThreshold:P1}.");
        }

        internal void Shutdown()
        {
            shuttingDown = true;
            if (loadRoutine != null)
            {
                StopCoroutine(loadRoutine);
                loadRoutine = null;
            }

            ClearCurrentBoss();
        }

        private IEnumerator LoadRouteRoutine(
            BossRoute route,
            Action<string> report)
        {
            Trace(
                $"route routine begin: index={route.CommandText}, " +
                $"kind={route.Kind}.");
            try
            {
                ClearCurrentBoss();
                Trace(
                    $"route cleanup complete: index={route.CommandText}.");
            }
            catch (Exception exception)
            {
                TraceException(
                    $"route cleanup failed: index={route.CommandText}",
                    exception);
                report?.Invoke(
                    "Boss Lab cleanup failed. Check boss2.0-runtime.log.");
                loadRoutine = null;
                yield break;
            }

            player = PlayerFarming.Instance;
            BossNativeRoute nativeRoute;
            if (!BossNativeRouteCatalog.TryGet(
                    route.CommandIndex,
                    out nativeRoute))
            {
                report?.Invoke(
                    $"Boss {route.CommandText} has no native route entry.");
                loadRoutine = null;
                ScheduleNextAutomatedRoute(
                    route.CommandIndex);
                yield break;
            }

            Trace(
                $"native route resolved: index={route.CommandText}, " +
                $"kind={nativeRoute.Kind}, fidelity={nativeRoute.Fidelity}, " +
                $"scene={nativeRoute.SceneName}, " +
                $"room=({nativeRoute.BossRoomX}," +
                $"{nativeRoute.BossRoomY}), path={nativeRoute.BossRoomPath}.");

            if (nativeRoute.Kind ==
                BossNativeRouteKind.Scene)
            {
                PrepareNormalBossHost(route);
                report?.Invoke(
                    $"Loading native scene for boss " +
                    $"{route.CommandText}: " +
                    $"{nativeRoute.SceneName}.");
                yield return RunRouteWithDiagnostics(
                    LoadNativeSceneRoute(
                        route,
                        nativeRoute,
                        report),
                    route,
                    report);
                loadRoutine = null;
                ScheduleNextAutomatedRoute(
                    route.CommandIndex);
                yield break;
            }

            if (nativeRoute.Kind ==
                BossNativeRouteKind.MiniBossRoom)
            {
                report?.Invoke(
                    $"Loading native MiniBoss room for boss " +
                    $"{route.CommandText}: " +
                    $"{nativeRoute.BossRoomPath} root " +
                    $"{nativeRoute.MiniBossIndex}.");
                yield return RunRouteWithDiagnostics(
                    LoadNativeMiniBossRoomRoute(
                        route,
                        nativeRoute,
                        report),
                    route,
                    report);
                loadRoutine = null;
                ScheduleNextAutomatedRoute(
                    route.CommandIndex);
                yield break;
            }

            if (nativeRoute.Kind ==
                BossNativeRouteKind.SpecialRoom)
            {
                report?.Invoke(
                    $"Loading native special room for boss " +
                    $"{route.CommandText}: {nativeRoute.BossRoomPath}.");
                yield return RunRouteWithDiagnostics(
                    LoadNativeSpecialRoomRoute(
                        route,
                        nativeRoute,
                        report),
                    route,
                    report);
                loadRoutine = null;
                ScheduleNextAutomatedRoute(
                    route.CommandIndex);
                yield break;
            }

            if (nativeRoute.Kind ==
                BossNativeRouteKind.LeaderRoom)
            {
                report?.Invoke(
                    $"Loading native leader room for boss " +
                    $"{route.CommandText}: {nativeRoute.BossRoomPath}.");
                yield return RunRouteWithDiagnostics(
                    LoadNativeLeaderRoomRoute(
                        route,
                        nativeRoute,
                        report),
                    route,
                    report);
                loadRoutine = null;
                ScheduleNextAutomatedRoute(
                    route.CommandIndex);
                yield break;
            }

            Trace(
                $"native route pending: index={route.CommandText}, " +
                $"kind={nativeRoute.Kind}, " +
                $"fidelity={nativeRoute.Fidelity}, " +
                $"reason={nativeRoute.PendingReason}.");
            report?.Invoke(
                $"boss {route.CommandText} native route pending: " +
                nativeRoute.PendingReason);
            loadRoutine = null;
            ScheduleNextAutomatedRoute(
                route.CommandIndex);
        }

        private void ScheduleNextAutomatedRoute(
            int completedIndex)
        {
            if (automatedSweepLastIndex <= 0)
            {
                return;
            }

            if (completedIndex >= automatedSweepLastIndex)
            {
                automatedSweepLastIndex = 0;
                Trace(
                    "[BOSS3.9] automated refresh sweep complete: " +
                    $"lastIndex={completedIndex:D2}.");
                return;
            }

            StartCoroutine(
                LoadNextAutomatedRoute(
                    completedIndex + 1));
        }

        private IEnumerator LoadNextAutomatedRoute(
            int commandIndex)
        {
            yield return new WaitForSecondsRealtime(2f);
            if (automatedSweepLastIndex <= 0)
            {
                yield break;
            }

            Trace(
                $"[BOSS3.9] automated native route dispatch: " +
                $"index={commandIndex:D2}.");
            LoadBoss(
                commandIndex,
                message =>
                    Plugin.Log?.LogInfo(
                        "[BOSS3.9] automated feedback: " +
                        message));
        }

        private IEnumerator RunRouteWithDiagnostics(
            IEnumerator routeRoutine,
            BossRoute route,
            Action<string> report)
        {
            while (true)
            {
                var hasNext = false;
                try
                {
                    hasNext = routeRoutine.MoveNext();
                }
                catch (Exception exception)
                {
                    TraceException(
                        $"route routine failed: index={route.CommandText}, " +
                        $"kind={route.Kind}",
                        exception);
                    report?.Invoke(
                        "Boss Lab loading failed. Check boss2.0-runtime.log.");
                    ClearCurrentBoss();
                    yield break;
                }

                if (!hasNext)
                {
                    Trace(
                        $"route routine complete: index={route.CommandText}.");
                    yield break;
                }

                yield return routeRoutine.Current;
            }
        }

        // DEPRECATED BOSS2.1: The generic Dungeon 1 Boss room plus
        // addressable-prefab replacement path is no longer dispatched.
        // Keep this method and its helpers only as a migration reference
        // until BOSS3.0 native adapters cover all 49 retained routes.
        private IEnumerator LoadPrefabRoute(
            BossRoute route,
            Action<string> report)
        {
            report?.Invoke(
                $"Loading normal Dungeon 1 boss room for " +
                $"boss {route.CommandText}.");
            yield return LoadNormalDungeonBossRoom(
                route,
                report);
            if (normalBossRoomRoot == null)
            {
                yield break;
            }

            var startsInactive =
                IsDualBoss(route.CommandIndex);
            sessionRoot = new GameObject(
                $"3BMod Boss Lab {route.CommandText}");
            sessionRoot.hideFlags = HideFlags.DontSave;
            sessionRoot.SetActive(!startsInactive);

            sessionRoot.transform.SetParent(
                normalBossRoomRoot.transform,
                true);
            sessionRoot.transform.position =
                normalBossSpawnPosition;
            Trace(
                $"prefab session created: index={route.CommandText}, " +
                $"normalRoom={normalBossRoomRoot.name}, " +
                $"center={normalBossSpawnPosition}, " +
                $"startsInactive={startsInactive}, " +
                $"active={sessionRoot.activeSelf}.");

            yield return LoadAndInstantiate(
                route,
                sessionRoot.transform,
                Vector3.zero);
            var primary = lastLoadedInstance;
            if (primary == null)
            {
                Trace(
                    $"prefab load failed: index={route.CommandText}, " +
                    "primary=null.");
                report?.Invoke(
                    $"Could not load boss {route.CommandText}.");
                ClearCurrentBoss();
                yield break;
            }
            Trace(
                $"prefab primary instantiated: index={route.CommandText}, " +
                $"name={primary.name}, " +
                $"activeSelf={primary.activeSelf}, " +
                $"activeInHierarchy={primary.activeInHierarchy}.");

            GameObject companion = null;
            BossRoute companionRoute;
            if (TryGetDualCompanion(
                    route.CommandIndex,
                    out companionRoute))
            {
                yield return LoadAndInstantiate(
                    companionRoute,
                    sessionRoot.transform,
                    new Vector3(3f, 0f, 0f));
                companion = lastLoadedInstance;
                if (companion == null)
                {
                    Trace(
                        $"prefab companion failed: " +
                        $"index={route.CommandText}, " +
                        $"companion={companionRoute.CommandText}.");
                    report?.Invoke(
                        $"Could not load companion boss " +
                        $"{companionRoute.CommandText}.");
                    ClearCurrentBoss();
                    yield break;
                }

                primary.transform.localPosition =
                    new Vector3(-3f, 0f, 0f);
                BindDualPartners(primary, companion);
            }

            sessionRoot.SetActive(true);
            Trace(
                $"prefab session activated: index={route.CommandText}, " +
                $"children={sessionRoot.transform.childCount}.");
            yield return null;
            yield return null;

            BindLoadedBosses(
                route,
                primary,
                companion,
                report);
            if (targetHealths.Count > 0)
            {
                sessionRoot.AddComponent<BossNormalRoomCompletion>()
                    .Initialize(
                        normalBossRoomRoot,
                        targetHealths);
            }
            report?.Invoke(
                $"boss {route.CommandText} ready in normal dungeon room: " +
                route.DisplayName +
                (companion == null
                    ? "."
                    : $" with {companionRoute.EnglishName}."));
        }

        private IEnumerator LoadNativeSceneRoute(
            BossRoute route,
            BossNativeRoute nativeRoute,
            Action<string> report)
        {
            sessionRoot = null;
            normalBossRoomRoot = null;
            if (nativeRoute.CommandIndex == ZeparVariantBossIndex)
            {
                zeparVariantSpawnRequested = false;
            }
            UIBossHUD.Hide();
            DoubleUIBossHUD.Hide();

            if (DataManager.Instance != null)
            {
                DataManager.Instance.AllowSaving = false;
                DataManager.Instance.DisableSaving = true;
                if (nativeRoute.CommandIndex ==
                    ZeparVariantBossIndex)
                {
                    DataManager.Instance.RemovedStoryMomentsActive =
                        true;
                }
            }

            var previousLocation = PlayerFarming.Location;
            PlayerFarming.Location = nativeRoute.Location;
            PlayerFarming.LastLocation = previousLocation;
            Trace(
                $"native scene location prepared: index={route.CommandText}, " +
                $"location={PlayerFarming.Location}, " +
                $"lastLocation={PlayerFarming.LastLocation}, " +
                $"removedStoryMoments=" +
                $"{DataManager.Instance?.RemovedStoryMomentsActive}, " +
                $"allowSaving={DataManager.Instance?.AllowSaving}, " +
                $"disableSaving={DataManager.Instance?.DisableSaving}.");

            UnityEngine.Events.UnityAction<Scene, LoadSceneMode>
                sceneLoaded = null;
            sceneLoaded = (scene, mode) =>
            {
                if (!string.Equals(
                        scene.name,
                        nativeRoute.SceneName,
                        StringComparison.Ordinal))
                {
                    return;
                }

                SceneManager.sceneLoaded -= sceneLoaded;
                ApplyNativeSceneOverrides(
                    route,
                    nativeRoute,
                    report);
            };
            SceneManager.sceneLoaded += sceneLoaded;

            var completed = false;
            MMTransition.Play(
                MMTransition.TransitionType.ChangeRoomWaitToResume,
                MMTransition.Effect.BlackFade,
                nativeRoute.SceneName,
                1f,
                "",
                () => completed = true,
                null);
            var timeout =
                Time.realtimeSinceStartup +
                LoadTimeout;
            while (!completed &&
                   Time.realtimeSinceStartup < timeout)
            {
                yield return null;
            }

            if (!completed)
            {
                SceneManager.sceneLoaded -= sceneLoaded;
                report?.Invoke(
                    $"Timed out loading scene " +
                    $"{nativeRoute.SceneName}.");
                yield break;
            }

            var deadline =
                Time.realtimeSinceStartup +
                SceneBossTimeout;
            while (Time.realtimeSinceStartup < deadline)
            {
                var generator = BiomeGenerator.Instance;
                if (generator != null &&
                    generator.CurrentRoom != null &&
                    generator.CurrentRoom.generateRoom != null &&
                    generator.CurrentRoom.generateRoom.GeneratedDecorations &&
                    !MMTransition.IsPlaying)
                {
                    break;
                }

                yield return null;
            }

            if (BiomeGenerator.Instance == null ||
                BiomeGenerator.Instance.CurrentRoom == null)
            {
                report?.Invoke(
                    $"Scene {nativeRoute.SceneName} did not finish generating.");
                yield break;
            }

            if (!string.IsNullOrEmpty(nativeRoute.BossRoomPath))
            {
                yield return EnterNativeBossRoom(
                    route,
                    nativeRoute,
                    report);
                var bossResolved = false;
                yield return WaitForExpectedNativeBoss(
                    route,
                    nativeRoute,
                    report,
                    resolved => bossResolved = resolved);
                if (!bossResolved)
                {
                    yield break;
                }
            }
            else
            {
                BindSceneHealths();
                if (targetHealths.Count == 0)
                {
                    report?.Invoke(
                        $"Scene {nativeRoute.SceneName} loaded, but no boss " +
                        "Health was found.");
                    yield break;
                }
            }

            report?.Invoke(
                $"boss {route.CommandText} native scene ready: " +
                route.DisplayName + ".");
        }

        private IEnumerator LoadNativeMiniBossRoomRoute(
            BossRoute route,
            BossNativeRoute nativeRoute,
            Action<string> report)
        {
            sessionRoot = null;
            normalBossRoomRoot = null;
            targetHealths.Clear();
            UIBossHUD.Hide();
            DoubleUIBossHUD.Hide();

            if (DataManager.Instance != null)
            {
                DataManager.Instance.AllowSaving = false;
                DataManager.Instance.DisableSaving = true;
                DataManager.Instance.DeathCatBeaten =
                    nativeRoute.Layer2;
                DataManager.Instance.DungeonBossFight = false;
                if (nativeRoute.DlcNodeType !=
                    DungeonWorldMapIcon.NodeType.Base)
                {
                    DataManager.Instance.CurrentDLCNodeType =
                        nativeRoute.DlcNodeType;
                }
            }

            var previousLocation = PlayerFarming.Location;
            PlayerFarming.Location = nativeRoute.Location;
            PlayerFarming.LastLocation = previousLocation;
            Inteaction_DoorRoomDoor.GetFloor(
                nativeRoute.Location,
                nativeRoute.Layer2);
            GameManager.CurrentDungeonLayer = 1;
            GameManager.DungeonUseAllLayers = false;
            CheatConsole.ForcedMiniBossIndex =
                nativeRoute.MiniBossIndex;

            Trace(
                $"native mini-boss preparation: index={route.CommandText}, " +
                $"scene={nativeRoute.SceneName}, " +
                $"location={nativeRoute.Location}, " +
                $"room={nativeRoute.BossRoomPath}, " +
                $"rootIndex={nativeRoute.MiniBossIndex}, " +
                $"expectedRoot={nativeRoute.ExpectedRootName}, " +
                $"expectedClass={nativeRoute.ExpectedClassName}, " +
                $"layer2={nativeRoute.Layer2}, " +
                $"dlcNode={nativeRoute.DlcNodeType}, " +
                $"allowSaving={DataManager.Instance?.AllowSaving}, " +
                $"disableSaving={DataManager.Instance?.DisableSaving}.");

            var sceneLoaded = false;
            MMTransition.Play(
                MMTransition.TransitionType.ChangeRoomWaitToResume,
                MMTransition.Effect.BlackFade,
                nativeRoute.SceneName,
                1f,
                $"Boss {route.CommandText}",
                null,
                () => sceneLoaded = true);

            var sceneDeadline =
                Time.realtimeSinceStartup +
                NormalBossRoomTimeout;
            while (!sceneLoaded &&
                   Time.realtimeSinceStartup < sceneDeadline)
            {
                yield return null;
            }

            if (!sceneLoaded)
            {
                CheatConsole.ForcedMiniBossIndex = -1;
                report?.Invoke(
                    $"Timed out loading {nativeRoute.SceneName} " +
                    $"for boss {route.CommandText}.");
                yield break;
            }

            var mapDeadline =
                Time.realtimeSinceStartup +
                NormalBossRoomTimeout;
            MapManager mapManager = null;
            Node bossNode = null;
            while (Time.realtimeSinceStartup < mapDeadline)
            {
                if (MMTransition.IsPlaying)
                {
                    yield return null;
                    continue;
                }

                mapManager =
                    MapManager.Instance ??
                    FindObjectOfType<MapManager>();
                if (mapManager != null &&
                    mapManager.CurrentMap == null)
                {
                    mapManager.GenerateNewMap();
                }

                bossNode = mapManager?.CurrentMap?.GetBossNode();
                if (mapManager != null &&
                    bossNode != null)
                {
                    break;
                }

                yield return null;
            }

            var generator = BiomeGenerator.Instance;
            if (mapManager == null ||
                bossNode == null ||
                generator == null)
            {
                CheatConsole.ForcedMiniBossIndex = -1;
                report?.Invoke(
                    $"Native dungeon {nativeRoute.SceneName} did not " +
                    "provide a MiniBoss node.");
                Trace(
                    $"native mini-boss map failed: " +
                    $"index={route.CommandText}, " +
                    $"map={(mapManager != null)}, " +
                    $"node={(bossNode != null)}, " +
                    $"generator={(generator != null)}.");
                yield break;
            }

            mapManager.AddNodeToPath(bossNode);
            yield return new WaitForSecondsRealtime(0.5f);
            generator.BossRoomPath =
                nativeRoute.BossRoomPath;
            generator.OverrideRooms =
                new List<BiomeGenerator.OverrideRoom>
                {
                    new BiomeGenerator.OverrideRoom
                    {
                        North =
                            GenerateRoom.ConnectionTypes.DoorRoom,
                        South =
                            GenerateRoom.ConnectionTypes.Entrance,
                        Generated =
                            BiomeGenerator.FixedRoom.Generate
                                .GenerateOnLoad,
                        PrefabPath =
                            nativeRoute.BossRoomPath
                    }
                };
            generator.OverrideRandomWalk = true;
            generator.DoFirstArrivalRoutine = true;
            generator.Regenerate(null);

            MiniBossManager manager = null;
            MiniBossController current = null;
            var roomDeadline =
                Time.realtimeSinceStartup +
                NormalBossRoomTimeout;
            while (Time.realtimeSinceStartup < roomDeadline)
            {
                if (!MMTransition.IsPlaying)
                {
                    manager = Resources
                        .FindObjectsOfTypeAll<MiniBossManager>()
                        .FirstOrDefault(candidate =>
                            candidate != null &&
                            candidate.gameObject.scene.IsValid() &&
                            candidate.isActiveAndEnabled);
                    if (manager != null)
                    {
                        current = CurrentMiniBossField?.GetValue(manager)
                            as MiniBossController;
                        if (current != null &&
                            current.gameObject != null)
                        {
                            break;
                        }
                    }
                }

                yield return null;
            }

            CheatConsole.ForcedMiniBossIndex = -1;
            if (manager == null ||
                current == null ||
                current.gameObject == null)
            {
                report?.Invoke(
                    $"Native MiniBoss manager did not select boss " +
                    $"{route.CommandText}.");
                Trace(
                    $"native mini-boss selection failed: " +
                    $"index={route.CommandText}, " +
                    $"manager={(manager != null)}, " +
                    $"current={(current != null)}.");
                yield break;
            }

            if (!string.Equals(
                    current.gameObject.name,
                    nativeRoute.ExpectedRootName,
                    StringComparison.Ordinal))
            {
                report?.Invoke(
                    $"Native MiniBoss room selected " +
                    $"{current.gameObject.name}, expected " +
                    $"{nativeRoute.ExpectedRootName}.");
                Trace(
                    $"native mini-boss identity mismatch: " +
                    $"index={route.CommandText}, " +
                    $"actual={current.gameObject.name}, " +
                    $"expected={nativeRoute.ExpectedRootName}.");
                yield break;
            }

            var exactBehavior = current
                .GetComponentsInChildren<MonoBehaviour>(true)
                .Any(component =>
                    component != null &&
                    string.Equals(
                        component.GetType().Name,
                        nativeRoute.ExpectedClassName,
                        StringComparison.Ordinal));
            if (!exactBehavior)
            {
                report?.Invoke(
                    $"Native MiniBoss root {current.gameObject.name} " +
                    $"does not contain {nativeRoute.ExpectedClassName}.");
                Trace(
                    $"native mini-boss class mismatch: " +
                    $"index={route.CommandText}, " +
                    $"actualRoot={current.gameObject.name}, " +
                    $"expectedClass={nativeRoute.ExpectedClassName}.");
                yield break;
            }

            normalBossRoomRoot =
                generator.CurrentRoom != null
                    ? generator.CurrentRoom.GameObject
                    : current.transform.root.gameObject;
            var generateRoom =
                normalBossRoomRoot.GetComponentInChildren<GenerateRoom>(
                    true);
            normalBossSpawnPosition =
                generateRoom != null &&
                generateRoom.RoomTransform != null
                    ? generateRoom.RoomTransform.bounds.center
                    : normalBossRoomRoot.transform.position;
            normalBossSpawnPosition.z = 0f;
            EnsureNativeRoomHeavyAssets(
                route,
                normalBossRoomRoot);
            PlacePlayersInsideBossArena();
            yield return new WaitForSecondsRealtime(0.5f);

            var introPlayed =
                MiniBossIntroPlayedField != null &&
                (bool)MiniBossIntroPlayedField.GetValue(manager);
            if (!introPlayed)
            {
                manager.Play();
                Trace(
                    $"native mini-boss Play invoked: " +
                    $"index={route.CommandText}.");
            }

            yield return null;
            targetHealths.Clear();
            CollectTargetHealths(
                current.gameObject,
                targetHealths);
            if (targetHealths.Count == 0)
            {
                report?.Invoke(
                    $"Native MiniBoss root {current.gameObject.name} " +
                    "has no Health targets.");
                yield break;
            }

            Trace(
                $"native mini-boss resolved: index={route.CommandText}, " +
                $"root={current.gameObject.name}, " +
                $"class={nativeRoute.ExpectedClassName}, " +
                $"healths={targetHealths.Count}, " +
                $"active={current.gameObject.activeInHierarchy}, " +
                $"room={normalBossRoomRoot.name}.");
            report?.Invoke(
                $"boss {route.CommandText} native MiniBoss ready: " +
                $"{route.DisplayName} / {nativeRoute.ExpectedClassName}.");
        }

        private IEnumerator LoadNativeSpecialRoomRoute(
            BossRoute route,
            BossNativeRoute nativeRoute,
            Action<string> report)
        {
            sessionRoot = null;
            normalBossRoomRoot = null;
            targetHealths.Clear();
            UIBossHUD.Hide();
            DoubleUIBossHUD.Hide();

            if (DataManager.Instance != null)
            {
                DataManager.Instance.AllowSaving = false;
                DataManager.Instance.DisableSaving = true;
                DataManager.Instance.DeathCatBeaten =
                    nativeRoute.Layer2;
                DataManager.Instance.DungeonBossFight = false;
                if (nativeRoute.DlcNodeType !=
                    DungeonWorldMapIcon.NodeType.Base)
                {
                    DataManager.Instance.CurrentDLCNodeType =
                        nativeRoute.DlcNodeType;
                }
            }

            var previousLocation = PlayerFarming.Location;
            PlayerFarming.Location = nativeRoute.Location;
            PlayerFarming.LastLocation = previousLocation;
            Inteaction_DoorRoomDoor.GetFloor(
                nativeRoute.Location,
                nativeRoute.Layer2);
            GameManager.CurrentDungeonLayer = 1;
            GameManager.DungeonUseAllLayers = false;
            CheatConsole.ForcedMiniBossIndex = -1;

            Trace(
                $"native special-room preparation: " +
                $"index={route.CommandText}, " +
                $"scene={nativeRoute.SceneName}, " +
                $"location={nativeRoute.Location}, " +
                $"room={nativeRoute.BossRoomPath}, " +
                $"expectedRoot={nativeRoute.ExpectedRootName}, " +
                $"expectedClass={nativeRoute.ExpectedClassName}, " +
                $"allowSaving={DataManager.Instance?.AllowSaving}, " +
                $"disableSaving={DataManager.Instance?.DisableSaving}.");

            var sceneLoaded = false;
            MMTransition.Play(
                MMTransition.TransitionType.ChangeRoomWaitToResume,
                MMTransition.Effect.BlackFade,
                nativeRoute.SceneName,
                1f,
                $"Boss {route.CommandText}",
                null,
                () => sceneLoaded = true);

            var sceneDeadline =
                Time.realtimeSinceStartup +
                NormalBossRoomTimeout;
            while (!sceneLoaded &&
                   Time.realtimeSinceStartup < sceneDeadline)
            {
                yield return null;
            }

            var generator = BiomeGenerator.Instance;
            if (!sceneLoaded ||
                generator == null)
            {
                report?.Invoke(
                    $"Timed out loading {nativeRoute.SceneName} " +
                    $"for boss {route.CommandText}.");
                yield break;
            }

            while (MMTransition.IsPlaying &&
                   Time.realtimeSinceStartup < sceneDeadline)
            {
                yield return null;
            }

            generator.BossRoomPath =
                nativeRoute.BossRoomPath;
            generator.OverrideRooms =
                new List<BiomeGenerator.OverrideRoom>
                {
                    new BiomeGenerator.OverrideRoom
                    {
                        North =
                            GenerateRoom.ConnectionTypes.DoorRoom,
                        South =
                            GenerateRoom.ConnectionTypes.Entrance,
                        Generated =
                            BiomeGenerator.FixedRoom.Generate
                                .GenerateOnLoad,
                        PrefabPath =
                            nativeRoute.BossRoomPath
                    }
                };
            generator.OverrideRandomWalk = true;
            generator.DoFirstArrivalRoutine = true;
            generator.Regenerate(null);

            var roomDeadline =
                Time.realtimeSinceStartup +
                NormalBossRoomTimeout;
            while (Time.realtimeSinceStartup < roomDeadline)
            {
                var currentRoom = generator.CurrentRoom;
                if (!MMTransition.IsPlaying &&
                    currentRoom != null &&
                    currentRoom.generateRoom != null &&
                    currentRoom.generateRoom.GeneratedDecorations &&
                    string.Equals(
                        currentRoom.GameObjectPath,
                        nativeRoute.BossRoomPath,
                        StringComparison.Ordinal))
                {
                    normalBossRoomRoot =
                        currentRoom.GameObject;
                    break;
                }

                yield return null;
            }

            if (normalBossRoomRoot == null)
            {
                report?.Invoke(
                    $"Native special room {nativeRoute.BossRoomPath} " +
                    "did not finish loading.");
                yield break;
            }

            var nativeRoom =
                normalBossRoomRoot.GetComponentInChildren<GenerateRoom>(
                    true);
            normalBossSpawnPosition =
                nativeRoom != null &&
                nativeRoom.RoomTransform != null
                    ? nativeRoom.RoomTransform.bounds.center
                    : normalBossRoomRoot.transform.position;
            normalBossSpawnPosition.z = 0f;
            EnsureNativeRoomHeavyAssets(
                route,
                normalBossRoomRoot);
            PlacePlayersInsideBossArena();
            yield return new WaitForSecondsRealtime(0.5f);

            var rounds =
                normalBossRoomRoot
                    .GetComponentsInChildren<EnemyRoundsBase>(true)
                    .FirstOrDefault();
            if (rounds != null &&
                EnemyRoundsCombatBeganField != null &&
                !(bool)EnemyRoundsCombatBeganField.GetValue(rounds))
            {
                rounds.BeginCombat(false, null);
                var randomRounds =
                    rounds as EnemyRoundsRandom;
                if (randomRounds != null)
                {
                    EnemyRoundsPreloadedField?.SetValue(
                        randomRounds,
                        false);
                    randomRounds.PreloadEnemies();
                    var loaded =
                        EnemyRoundsLoadedField?.GetValue(randomRounds)
                        as System.Collections.IDictionary;
                    Trace(
                        $"native special room preload: " +
                        $"index={route.CommandText}, " +
                        $"loadedRounds={loaded?.Count ?? -1}, " +
                        $"spawnMethod=" +
                        $"{(EnemyRoundsSpawnMethod != null)}.");
                    try
                    {
                        EnemyRoundsSpawnMethod?.Invoke(
                            randomRounds,
                            new object[]
                            {
                                0
                            });
                    }
                    catch (Exception exception)
                    {
                        TraceException(
                            $"native special room spawn failed: " +
                            $"index={route.CommandText}",
                            exception);
                    }
                }
                Trace(
                    $"native special room combat started: " +
                    $"index={route.CommandText}, " +
                    $"rounds={rounds.GetType().Name}.");
            }

            MonoBehaviour target = null;
            var targetDeadline =
                Time.realtimeSinceStartup +
                SceneBossTimeout;
            while (Time.realtimeSinceStartup < targetDeadline)
            {
                target = normalBossRoomRoot
                    .GetComponentsInChildren<MonoBehaviour>(true)
                    .FirstOrDefault(component =>
                        component != null &&
                        component.gameObject != null &&
                        string.Equals(
                            component.GetType().Name,
                            nativeRoute.ExpectedClassName,
                            StringComparison.Ordinal));
                if (target != null)
                {
                    if (!target.gameObject.activeInHierarchy)
                    {
                        target.gameObject.SetActive(true);
                        Trace(
                            $"native special room target activated: " +
                            $"index={route.CommandText}, " +
                            $"object={target.gameObject.name}, " +
                            $"class={target.GetType().Name}.");
                    }
                    break;
                }

                yield return null;
            }

            if (target == null)
            {
                report?.Invoke(
                    $"Native special room did not create " +
                    $"{nativeRoute.ExpectedClassName} for boss " +
                    $"{route.CommandText}.");
                yield break;
            }

            var controller =
                target.GetComponentInParent<MiniBossController>();
            var targetRoot =
                controller != null
                    ? controller.gameObject
                    : target.gameObject;
            if (!string.IsNullOrEmpty(
                    nativeRoute.ExpectedRootName) &&
                controller != null &&
                !string.Equals(
                    controller.gameObject.name,
                    nativeRoute.ExpectedRootName,
                    StringComparison.Ordinal))
            {
                report?.Invoke(
                    $"Native special room selected " +
                    $"{controller.gameObject.name}, expected " +
                    $"{nativeRoute.ExpectedRootName}.");
                yield break;
            }

            var manager =
                normalBossRoomRoot
                    .GetComponentsInChildren<MiniBossManager>(true)
                    .FirstOrDefault();
            if (manager != null &&
                MiniBossIntroPlayedField != null &&
                !(bool)MiniBossIntroPlayedField.GetValue(manager))
            {
                manager.Play();
            }

            targetHealths.Clear();
            CollectTargetHealths(
                targetRoot,
                targetHealths);
            if (targetHealths.Count == 0)
            {
                report?.Invoke(
                    $"Native special room target " +
                    $"{target.GetType().Name} has no Health.");
                yield break;
            }

            Trace(
                $"native special-room resolved: " +
                $"index={route.CommandText}, " +
                $"root={targetRoot.name}, " +
                $"class={nativeRoute.ExpectedClassName}, " +
                $"healths={targetHealths.Count}, " +
                $"room={normalBossRoomRoot.name}.");
            report?.Invoke(
                $"boss {route.CommandText} native special room ready: " +
                $"{route.DisplayName} / {nativeRoute.ExpectedClassName}.");
        }

        private IEnumerator LoadNativeLeaderRoomRoute(
            BossRoute route,
            BossNativeRoute nativeRoute,
            Action<string> report)
        {
            sessionRoot = null;
            normalBossRoomRoot = null;
            targetHealths.Clear();
            UIBossHUD.Hide();
            DoubleUIBossHUD.Hide();

            if (DataManager.Instance != null)
            {
                DataManager.Instance.AllowSaving = false;
                DataManager.Instance.DisableSaving = true;
                DataManager.Instance.DeathCatBeaten = false;
                DataManager.Instance.DungeonBossFight = true;
                DataManager.Instance.CurrentDLCNodeType =
                    nativeRoute.DlcNodeType;
            }

            var previousLocation = PlayerFarming.Location;
            PlayerFarming.Location = nativeRoute.Location;
            PlayerFarming.LastLocation = previousLocation;
            Inteaction_DoorRoomDoor.GetFloor(
                nativeRoute.Location,
                false);
            GameManager.CurrentDungeonLayer = 4;
            GameManager.DungeonUseAllLayers = true;
            CheatConsole.ForcedMiniBossIndex = -1;

            Trace(
                $"native leader-room preparation: " +
                $"index={route.CommandText}, " +
                $"scene={nativeRoute.SceneName}, " +
                $"location={nativeRoute.Location}, " +
                $"room={nativeRoute.BossRoomPath}, " +
                $"expectedRoot={nativeRoute.ExpectedRootName}, " +
                $"expectedClass={nativeRoute.ExpectedClassName}.");

            UnityEngine.Events.UnityAction<Scene, LoadSceneMode>
                sceneLoaded = null;
            sceneLoaded = (scene, mode) =>
            {
                if (!string.Equals(
                        scene.name,
                        nativeRoute.SceneName,
                        StringComparison.Ordinal))
                {
                    return;
                }

                SceneManager.sceneLoaded -= sceneLoaded;
                var generator = BiomeGenerator.Instance;
                if (generator != null)
                {
                    generator.LeaderRoomPath =
                        nativeRoute.BossRoomPath;
                }
            };
            SceneManager.sceneLoaded += sceneLoaded;

            var completed = false;
            MMTransition.Play(
                MMTransition.TransitionType.ChangeRoomWaitToResume,
                MMTransition.Effect.BlackFade,
                nativeRoute.SceneName,
                1f,
                $"Boss {route.CommandText}",
                null,
                () => completed = true);

            var deadline =
                Time.realtimeSinceStartup +
                NormalBossRoomTimeout;
            while (!completed &&
                   Time.realtimeSinceStartup < deadline)
            {
                yield return null;
            }
            SceneManager.sceneLoaded -= sceneLoaded;
            Trace(
                $"native leader-room scene wait complete: " +
                $"index={route.CommandText}, " +
                $"completed={completed}, " +
                $"activeScene={SceneManager.GetActiveScene().name}, " +
                $"transition={MMTransition.IsPlaying}, " +
                $"generator={(BiomeGenerator.Instance != null)}.");

            var generator = BiomeGenerator.Instance;
            if (!completed || generator == null)
            {
                report?.Invoke(
                    $"Timed out loading leader-room scene " +
                    $"{nativeRoute.SceneName}.");
                yield break;
            }

            while (MMTransition.IsPlaying &&
                   Time.realtimeSinceStartup < deadline)
            {
                yield return null;
            }
            Trace(
                $"native leader-room transition settled: " +
                $"index={route.CommandText}, " +
                $"activeScene={SceneManager.GetActiveScene().name}, " +
                $"transition={MMTransition.IsPlaying}, " +
                $"rooms={generator.Rooms?.Count ?? -1}.");

            generator.LeaderRoomPath =
                nativeRoute.BossRoomPath;
            var mapManager =
                MapManager.Instance ??
                FindObjectOfType<MapManager>();
            if (mapManager != null &&
                mapManager.CurrentMap == null)
            {
                Trace(
                    $"native leader-room map generation requested: " +
                    $"index={route.CommandText}.");
                mapManager.GenerateNewMap();
                Trace(
                    $"native leader-room map generation complete: " +
                    $"index={route.CommandText}, " +
                    $"map={(mapManager.CurrentMap != null)}.");
            }
            var finalBossNode =
                mapManager?.CurrentMap?.GetFinalBossNode();
            Trace(
                $"native leader-room map state: " +
                $"index={route.CommandText}, " +
                $"mapManager={(mapManager != null)}, " +
                $"map={(mapManager?.CurrentMap != null)}, " +
                $"finalBossNode={(finalBossNode != null)}, " +
                $"finalPoint={(finalBossNode == null ? "none" : $"{finalBossNode.point.x},{finalBossNode.point.y}")}.");
            if (mapManager != null &&
                finalBossNode != null)
            {
                mapManager.AddNodeToPath(finalBossNode);
                yield return new WaitForSecondsRealtime(0.5f);
                Trace(
                    $"native leader-room final path added: " +
                    $"index={route.CommandText}, " +
                    $"current={(mapManager.CurrentNode == null ? "none" : $"{mapManager.CurrentNode.point.x},{mapManager.CurrentNode.point.y}")}.");
            }
            Trace(
                $"native leader-room regenerate requested: " +
                $"index={route.CommandText}, " +
                $"path={generator.LeaderRoomPath}.");
            generator.Regenerate(null);
            yield return new WaitForSecondsRealtime(0.5f);
            Trace(
                $"native leader-room post-regenerate: " +
                $"index={route.CommandText}, " +
                $"transition={MMTransition.IsPlaying}, " +
                $"current={(generator.CurrentRoom == null ? "none" : $"{generator.CurrentRoom.x},{generator.CurrentRoom.y}")}, " +
                $"rooms={generator.Rooms?.Count ?? -1}.");

            var roomDeadline =
                Time.realtimeSinceStartup +
                NormalBossRoomTimeout;
            BiomeRoom leaderRoom = null;
            while (Time.realtimeSinceStartup < roomDeadline)
            {
                leaderRoom = generator.Rooms
                    .FirstOrDefault(room =>
                        room != null &&
                        string.Equals(
                            room.GameObjectPath,
                            nativeRoute.BossRoomPath,
                            StringComparison.Ordinal));
                if (!MMTransition.IsPlaying &&
                    leaderRoom != null)
                {
                    break;
                }

                yield return null;
            }

            if (leaderRoom == null)
            {
                report?.Invoke(
                    "Native leader room was not generated.");
                yield break;
            }

            var roomX = leaderRoom.x;
            var roomY = leaderRoom.y;
            if (generator.CurrentRoom == null ||
                generator.CurrentRoom.x != roomX ||
                generator.CurrentRoom.y != roomY)
            {
                BiomeGenerator.ChangeRoom(
                    roomX,
                    roomY);
            }

            normalBossRoomRoot = null;
            roomDeadline =
                Time.realtimeSinceStartup +
                NormalBossRoomTimeout;
            while (Time.realtimeSinceStartup < roomDeadline)
            {
                var current = generator.CurrentRoom;
                if (!MMTransition.IsPlaying &&
                    current != null &&
                    current.x == roomX &&
                    current.y == roomY &&
                    current.generateRoom != null &&
                    current.generateRoom.GeneratedDecorations)
                {
                    normalBossRoomRoot =
                        current.generateRoom.gameObject;
                    break;
                }

                yield return null;
            }

            if (normalBossRoomRoot == null)
            {
                report?.Invoke(
                    "Native leader room did not finish entering.");
                yield break;
            }

            var generatedRoom =
                normalBossRoomRoot.GetComponentInChildren<GenerateRoom>(
                    true);
            normalBossSpawnPosition =
                generatedRoom != null &&
                generatedRoom.RoomTransform != null
                    ? generatedRoom.RoomTransform.bounds.center
                    : normalBossRoomRoot.transform.position;
            normalBossSpawnPosition.z = 0f;
            EnsureNativeRoomHeavyAssets(
                route,
                normalBossRoomRoot);
            PlacePlayersInsideBossArena();
            yield return new WaitForSecondsRealtime(0.5f);

            var targetDeadline =
                Time.realtimeSinceStartup +
                SceneBossTimeout;
            MonoBehaviour target = null;
            while (Time.realtimeSinceStartup < targetDeadline)
            {
                target = normalBossRoomRoot
                    .GetComponentsInChildren<MonoBehaviour>(true)
                    .FirstOrDefault(component =>
                        component != null &&
                        component.gameObject != null &&
                        string.Equals(
                            component.GetType().Name,
                            nativeRoute.ExpectedClassName,
                            StringComparison.Ordinal));
                if (target != null)
                {
                    if (!target.gameObject.activeInHierarchy)
                    {
                        target.gameObject.SetActive(true);
                    }
                    break;
                }

                yield return null;
            }

            if (target == null)
            {
                report?.Invoke(
                    $"Native leader room did not create " +
                    $"{nativeRoute.ExpectedClassName}.");
                yield break;
            }

            var controller =
                target.GetComponentInParent<MiniBossController>();
            var targetRoot =
                controller != null
                    ? controller.gameObject
                    : target.gameObject;
            var manager =
                normalBossRoomRoot
                    .GetComponentsInChildren<MiniBossManager>(true)
                    .FirstOrDefault();
            if (manager != null &&
                MiniBossIntroPlayedField != null &&
                !(bool)MiniBossIntroPlayedField.GetValue(manager))
            {
                manager.Play();
            }

            targetHealths.Clear();
            CollectTargetHealths(
                targetRoot,
                targetHealths);
            if (targetHealths.Count == 0)
            {
                report?.Invoke(
                    $"Native leader target {targetRoot.name} " +
                    "has no Health.");
                yield break;
            }

            Trace(
                $"native leader-room resolved: " +
                $"index={route.CommandText}, " +
                $"root={targetRoot.name}, " +
                $"class={nativeRoute.ExpectedClassName}, " +
                $"healths={targetHealths.Count}, " +
                $"room={normalBossRoomRoot.name}.");
            report?.Invoke(
                $"boss {route.CommandText} native leader room ready: " +
                $"{route.DisplayName} / {nativeRoute.ExpectedClassName}.");
        }

        private void ApplyNativeSceneOverrides(
            BossRoute route,
            BossNativeRoute nativeRoute,
            Action<string> report)
        {
            var generator = BiomeGenerator.Instance;
            if (generator == null)
            {
                report?.Invoke(
                    $"Scene {nativeRoute.SceneName} has no BiomeGenerator.");
                Trace(
                    $"native scene override failed: index={route.CommandText}, " +
                    "BiomeGenerator=null.");
                return;
            }

            RepairNativeSceneGenerator(
                route,
                generator);

            if (string.IsNullOrEmpty(nativeRoute.BossRoomPath))
            {
                return;
            }

            BiomeGenerator.OverrideRoom target = null;
            foreach (var room in generator.OverrideRooms)
            {
                if (room != null &&
                    room.x == nativeRoute.BossRoomX &&
                    room.y == nativeRoute.BossRoomY)
                {
                    target = room;
                    break;
                }
            }

            if (target == null)
            {
                report?.Invoke(
                    $"Scene {nativeRoute.SceneName} has no native room at " +
                    $"({nativeRoute.BossRoomX},{nativeRoute.BossRoomY}).");
                Trace(
                    $"native scene override failed: index={route.CommandText}, " +
                    $"room=({nativeRoute.BossRoomX},{nativeRoute.BossRoomY}), " +
                    "override=null.");
                return;
            }

            target.PrefabPath = nativeRoute.BossRoomPath;
            Trace(
                $"native room override applied: index={route.CommandText}, " +
                $"room=({nativeRoute.BossRoomX},{nativeRoute.BossRoomY}), " +
                $"path={target.PrefabPath}, " +
                $"location={generator.DungeonLocation}.");
        }

        private void RepairNativeSceneGenerator(
            BossRoute route,
            BiomeGenerator generator)
        {
            if (generator.GeneratorRoomPrefab != null)
            {
                return;
            }

            var generateRooms =
                generator.GetComponentsInChildren<GenerateRoom>(true);
            var generatedRoom = generateRooms.FirstOrDefault(room =>
                room != null &&
                room.gameObject.name == "Generated Room");
            if (generatedRoom == null)
            {
                generatedRoom =
                    generateRooms.FirstOrDefault(room => room != null);
            }

            if (generatedRoom == null)
            {
                Trace(
                    $"native scene generator repair failed: " +
                    $"index={route.CommandText}, GenerateRoom=null.");
                return;
            }

            generator.GeneratorRoomPrefab = generatedRoom;
            Trace(
                $"native scene generator repaired: " +
                $"index={route.CommandText}, " +
                $"object={generatedRoom.gameObject.name}.");
        }

        private IEnumerator EnterNativeBossRoom(
            BossRoute route,
            BossNativeRoute nativeRoute,
            Action<string> report)
        {
            var roomX = nativeRoute.BossRoomX;
            var roomY = nativeRoute.BossRoomY;
            var room = BiomeRoom.GetRoom(roomX, roomY);
            if (room == null)
            {
                report?.Invoke(
                    $"Scene {nativeRoute.SceneName} did not create room " +
                    $"({roomX},{roomY}).");
                Trace(
                    $"native room missing: index={route.CommandText}, " +
                    $"room=({roomX},{roomY}).");
                yield break;
            }

            if (!string.Equals(
                    room.GameObjectPath,
                    nativeRoute.BossRoomPath,
                    StringComparison.Ordinal))
            {
                yield return ReplaceNativeBossRoom(
                    route,
                    nativeRoute,
                    room,
                    report);
                if (!string.Equals(
                        room.GameObjectPath,
                        nativeRoute.BossRoomPath,
                        StringComparison.Ordinal))
                {
                    yield break;
                }
            }

            Trace(
                $"native boss room entering: index={route.CommandText}, " +
                $"room=({roomX},{roomY}), path={room.GameObjectPath}, " +
                $"gameObject={(room.GameObject != null)}.");
            var generator = BiomeGenerator.Instance;
            var alreadyInRoom =
                generator != null &&
                generator.CurrentRoom != null &&
                generator.CurrentRoom.x == roomX &&
                generator.CurrentRoom.y == roomY &&
                generator.CurrentRoom.generateRoom != null &&
                generator.CurrentRoom.generateRoom.GeneratedDecorations;
            if (!alreadyInRoom)
            {
                BiomeGenerator.ChangeRoom(roomX, roomY);
            }

            var deadline =
                Time.realtimeSinceStartup +
                SceneBossTimeout;
            while (Time.realtimeSinceStartup < deadline)
            {
                var current = BiomeGenerator.Instance?.CurrentRoom;
                if (current != null &&
                    current.x == roomX &&
                    current.y == roomY &&
                    current.generateRoom != null &&
                    current.generateRoom.GeneratedDecorations &&
                    (alreadyInRoom ||
                     !PlayerFarming.AnyPlayerGotoAndStopping()))
                {
                    normalBossRoomRoot =
                        current.generateRoom.gameObject;
                    break;
                }

                yield return null;
            }

            if (normalBossRoomRoot == null)
            {
                report?.Invoke(
                    $"Scene {nativeRoute.SceneName} did not enter the boss room.");
                Trace(
                    $"native boss room entry failed: index={route.CommandText}, " +
                    $"room=({roomX},{roomY}), " +
                    $"alreadyInRoom={alreadyInRoom}.");
                yield break;
            }

            Trace(
                $"native boss room entered: index={route.CommandText}, " +
                $"root={normalBossRoomRoot.name}, " +
                $"path={BiomeGenerator.Instance.CurrentRoom.GameObjectPath}.");
            EnsureNativeRoomHeavyAssets(
                route,
                normalBossRoomRoot);
            yield return null;

            if (nativeRoute.CommandIndex == LeshyBossIndex)
            {
                yield return EnterNativePresentationTrigger<
                    WormBossIntroRitual>(
                    route,
                    report,
                    "leshy");
            }
            else if (nativeRoute.CommandIndex == HeketBossIndex)
            {
                yield return EnterNativePresentationTrigger<
                    FrogBossIntroRitual>(
                    route,
                    report,
                    "frog");
            }
            else if (nativeRoute.CommandIndex == ZeparVariantBossIndex)
            {
                yield return EnterNativePresentationTrigger<
                    FrogBossIntroRitual>(
                    route,
                    report,
                    "zepar-variant");
            }
            else if (nativeRoute.CommandIndex == KallamarBossIndex)
            {
                yield return EnterNativePresentationTrigger<
                    JellyBossIntroRitual>(
                    route,
                    report,
                    "jelly");
            }
            else if (nativeRoute.CommandIndex == ShamuraBossIndex)
            {
                yield return EnterNativePresentationTrigger<
                    SpiderBossIntroRitual>(
                    route,
                    report,
                    "spider");
            }
            else if (nativeRoute.CommandIndex == MarchosiasBossIndex)
            {
                yield return EnterNativeAutoInteraction(
                    route,
                    report,
                    "wolf",
                    "Wolf Intro Convo");
            }
            else if (nativeRoute.CommandIndex == YngyaBossIndex)
            {
                yield return EnterNativeAutoInteraction(
                    route,
                    report,
                    "yngya",
                    "Intro");
            }
            else if (nativeRoute.CommandIndex == DeathCatBossIndex)
            {
                yield return EnterNativeAutoInteraction(
                    route,
                    report,
                    "deathcat",
                    "Interaction Altar");
                yield return PrepareDeathCatFirstPhase(
                    route,
                    report);
            }
        }

        private IEnumerator PrepareDeathCatFirstPhase(
            BossRoute route,
            Action<string> report)
        {
            yield return new WaitForSeconds(1.25f);
            var altar = normalBossRoomRoot == null
                ? null
                : normalBossRoomRoot
                    .GetComponentsInChildren<Interaction_FinalBossAltar>(
                        true)
                    .FirstOrDefault();
            if (altar == null)
            {
                report?.Invoke(
                    $"Boss {route.CommandText} room has no native " +
                    "final-boss altar.");
                Trace(
                    $"deathcat altar missing: " +
                    $"index={route.CommandText}, " +
                    $"room={normalBossRoomRoot?.name ?? "none"}.");
                yield break;
            }

            if (deathCatTestPhase == DeathCatSecondPhase)
            {
                var controller = normalBossRoomRoot
                    .GetComponentsInChildren<DeathCatController>(true)
                    .FirstOrDefault();
                if (controller == null)
                {
                    report?.Invoke(
                        $"Boss {route.CommandText} room has no native " +
                        "DeathCatController.");
                    Trace(
                        $"deathcat controller missing: " +
                        $"index={route.CommandText}, " +
                        $"room={normalBossRoomRoot.name}.");
                    yield break;
                }

                var phase2Choices = Resources
                    .FindObjectsOfTypeAll<ChoiceIndicator>()
                    .Where(choice =>
                        choice != null &&
                        choice.gameObject.scene.IsValid())
                    .ToArray();
                foreach (var choice in phase2Choices)
                {
                    choice.gameObject.SetActive(false);
                }

                controller.Play();
                yield return null;
                yield return new WaitForSeconds(1f);
                controller.StartPhase2();
                Trace(
                    $"deathcat phase two shortcut requested: " +
                    $"index={route.CommandText}, " +
                    $"controller={controller.gameObject.name}, " +
                    $"choicesDismissed={phase2Choices.Length}.");
                yield break;
            }

            altar.RefuseCallback?.Invoke();
            var choices = Resources
                .FindObjectsOfTypeAll<ChoiceIndicator>()
                .Where(choice =>
                    choice != null &&
                    choice.gameObject.scene.IsValid())
                .ToArray();
            foreach (var choice in choices)
            {
                choice.gameObject.SetActive(false);
            }

            Trace(
                $"deathcat phase one refuse callback invoked: " +
                $"index={route.CommandText}, " +
                $"altar={altar.gameObject.name}, " +
                $"choicesDismissed={choices.Length}.");
        }

        private static void EnsureNativeRoomHeavyAssets(
            BossRoute route,
            GameObject roomRoot)
        {
            var generateRoom =
                roomRoot?.GetComponent<GenerateRoom>();
            var heavyAssets =
                generateRoom?.RoomHeavyAssets;
            if (generateRoom == null ||
                heavyAssets == null ||
                !heavyAssets.RuntimeKeyIsValid())
            {
                Trace(
                    $"native room heavy assets skipped: " +
                    $"index={route.CommandText}, " +
                    $"generateRoom={(generateRoom != null)}, " +
                    $"assetKeyValid=" +
                    $"{(heavyAssets != null && heavyAssets.RuntimeKeyIsValid())}.");
                return;
            }

            Trace(
                $"native room heavy assets requested: " +
                $"index={route.CommandText}, " +
                $"before={generateRoom.HeavyAssetsTransform?.childCount ?? -1}, " +
                $"key={heavyAssets.RuntimeKey}.");
            generateRoom.SpawnHeavyAssets();
            Trace(
                $"native room heavy assets settled: " +
                $"index={route.CommandText}, " +
                $"after={generateRoom.HeavyAssetsTransform?.childCount ?? -1}.");
        }

        private IEnumerator EnterNativeAutoInteraction(
            BossRoute route,
            Action<string> report,
            string encounterLabel,
            string interactionObjectName)
        {
            Transform interaction = null;
            var deadline =
                Time.realtimeSinceStartup +
                SceneBossTimeout;
            while (Time.realtimeSinceStartup < deadline)
            {
                var candidates = Resources
                    .FindObjectsOfTypeAll<Transform>()
                    .Where(candidate =>
                        candidate != null &&
                        candidate.gameObject != null &&
                        candidate.gameObject.scene.IsValid() &&
                        string.Equals(
                            candidate.gameObject.name,
                            interactionObjectName,
                            StringComparison.Ordinal))
                    .ToArray();
                interaction = candidates.FirstOrDefault(candidate =>
                        normalBossRoomRoot != null &&
                        candidate.transform.IsChildOf(
                            normalBossRoomRoot.transform)) ??
                    candidates.FirstOrDefault();
                if (interaction != null)
                {
                    break;
                }

                yield return null;
            }

            if (interaction == null)
            {
                report?.Invoke(
                    $"Boss {route.CommandText} room has no native " +
                    $"{interactionObjectName} auto-interaction.");
                Trace(
                    $"{encounterLabel} auto-interaction missing: " +
                    $"index={route.CommandText}, " +
                    $"room={normalBossRoomRoot?.name ?? "none"}, " +
                    $"target={interactionObjectName}.");
                yield break;
            }

            var destination =
                interaction.transform.position;
            destination.z = 0f;
            PlayerFarming.PositionAllPlayers(
                destination,
                false);
            foreach (var player in PlayerFarming.players)
            {
                if (player == null)
                {
                    continue;
                }

                player.transform.position = destination;
                if (player.state != null)
                {
                    player.state.CURRENT_STATE =
                        StateMachine.State.Idle;
                }
            }

            Physics2D.SyncTransforms();
            Trace(
                $"{encounterLabel} auto-interaction repositioned: " +
                $"index={route.CommandText}, " +
                $"object={interaction.gameObject.name}, " +
                $"destination={destination}, " +
                $"room={normalBossRoomRoot.name}.");

            yield return null;
            yield return new WaitForFixedUpdate();
            yield return new WaitForFixedUpdate();

            var interactionComponent =
                interaction.GetComponent<Interaction>();
            var activePlayer =
                PlayerFarming.Instance;
            if (interactionComponent != null &&
                activePlayer != null &&
                activePlayer.state != null)
            {
                interactionComponent.OnInteract(
                    activePlayer.state);
                Trace(
                    $"{encounterLabel} native auto-interaction invoked: " +
                    $"index={route.CommandText}, " +
                    $"type={interactionComponent.GetType().FullName}, " +
                    $"object={interaction.gameObject.name}.");
            }
            else
            {
                Trace(
                    $"{encounterLabel} native auto-interaction not invokable: " +
                    $"index={route.CommandText}, " +
                    $"component={(interactionComponent != null)}, " +
                    $"player={(activePlayer != null)}, " +
                    $"state={(activePlayer != null && activePlayer.state != null)}.");
            }
        }

        private IEnumerator ReplaceNativeBossRoom(
            BossRoute route,
            BossNativeRoute nativeRoute,
            BiomeRoom room,
            Action<string> report)
        {
            var generator = BiomeGenerator.Instance;
            if (generator == null)
            {
                report?.Invoke(
                    $"Scene {nativeRoute.SceneName} lost its BiomeGenerator.");
                yield break;
            }

            Trace(
                $"native room replacement begin: index={route.CommandText}, " +
                $"oldPath={room.GameObjectPath}, " +
                $"newPath={nativeRoute.BossRoomPath}.");

            var previousRoom = room.GameObject;
            if (previousRoom != null)
            {
                previousRoom.SetActive(false);
                Destroy(previousRoom);
                room.GameObject = null;
            }

            BiomeRoomGenerateField?.SetValue(
                room,
                null);

            var instantiated = false;
            GameObject replacement = null;
            Addressables_wrapper.InstantiateAsync(
                nativeRoute.BossRoomPath,
                generator.transform,
                false,
                handle =>
                {
                    if (handle.Status ==
                        AsyncOperationStatus.Succeeded)
                    {
                        replacement = handle.Result;
                    }

                    instantiated = true;
                });

            var deadline =
                Time.realtimeSinceStartup +
                LoadTimeout;
            while (!instantiated &&
                   Time.realtimeSinceStartup < deadline)
            {
                yield return null;
            }

            if (replacement == null)
            {
                report?.Invoke(
                    $"Failed to instantiate native boss room " +
                    $"{nativeRoute.BossRoomPath}.");
                Trace(
                    $"native room replacement failed: " +
                    $"index={route.CommandText}, " +
                    $"path={nativeRoute.BossRoomPath}, " +
                    $"settled={instantiated}.");
                yield break;
            }

            room.GameObject = replacement;
            room.GameObjectPath = nativeRoute.BossRoomPath;
            room.IsCustom = true;
            replacement.SetActive(false);

            var generatedRoom = room.generateRoom;
            if (generatedRoom == null)
            {
                report?.Invoke(
                    $"Native boss room {nativeRoute.BossRoomPath} has no " +
                    "GenerateRoom component.");
                Trace(
                    $"native room replacement failed: " +
                    $"index={route.CommandText}, GenerateRoom=null.");
                yield break;
            }

            generatedRoom.generated = room.Generated;
            var template = generator.GeneratorRoomPrefab;
            if (template != null)
            {
                generatedRoom.EastBossDoor =
                    template.EastBossDoor;
                generatedRoom.EastBossDoor_P2 =
                    template.EastBossDoor_P2;
                generatedRoom.NorthBossDoor =
                    template.NorthBossDoor;
                generatedRoom.NorthBossDoor_P2 =
                    template.NorthBossDoor_P2;
                generatedRoom.SouthBossDoor =
                    template.SouthBossDoor;
                generatedRoom.SouthBossDoor_P2 =
                    template.SouthBossDoor_P2;
                generatedRoom.WestBossDoor =
                    template.WestBossDoor;
                generatedRoom.WestBossDoor_P2 =
                    template.WestBossDoor_P2;
            }

            Trace(
                $"native room replacement complete: " +
                $"index={route.CommandText}, " +
                $"object={replacement.name}, " +
                $"path={room.GameObjectPath}, " +
                $"generated={generatedRoom.generated}.");
        }

        private IEnumerator EnterNativePresentationTrigger<T>(
            BossRoute route,
            Action<string> report,
            string encounterLabel)
            where T : MonoBehaviour
        {
            if (normalBossRoomRoot == null)
            {
                yield break;
            }

            var ritual = normalBossRoomRoot
                .GetComponentsInChildren<T>(true)
                .FirstOrDefault();
            if (ritual == null)
            {
                report?.Invoke(
                    $"Boss {route.CommandText} room has no " +
                    $"{typeof(T).Name} trigger.");
                Trace(
                    $"{encounterLabel} presentation trigger missing: " +
                    $"index={route.CommandText}, " +
                    $"room={normalBossRoomRoot.name}.");
                yield break;
            }

            var trigger = ritual
                .GetComponents<Collider2D>()
                .FirstOrDefault(collider =>
                    collider != null &&
                    collider.enabled);
            if (trigger == null)
            {
                trigger = ritual
                    .GetComponentsInChildren<Collider2D>(true)
                    .FirstOrDefault(collider =>
                        collider != null &&
                        collider.enabled);
            }

            var destination = trigger != null
                ? (Vector3)trigger.bounds.center
                : ritual.transform.position;
            destination.z = 0f;

            PlayerFarming.PositionAllPlayers(
                destination,
                false);
            foreach (var player in PlayerFarming.players)
            {
                if (player == null)
                {
                    continue;
                }

                player.transform.position = destination;
                if (player.state != null)
                {
                    player.state.CURRENT_STATE =
                        StateMachine.State.Idle;
                }
            }

            Physics2D.SyncTransforms();
            Trace(
                $"{encounterLabel} presentation repositioned: " +
                $"index={route.CommandText}, " +
                $"ritual={ritual.gameObject.name}, " +
                $"trigger={(trigger != null ? trigger.GetType().Name : "none")}, " +
                $"destination={destination}, " +
                $"room={normalBossRoomRoot.name}.");

            yield return null;
            yield return new WaitForFixedUpdate();
            yield return new WaitForFixedUpdate();
        }

        private IEnumerator WaitForExpectedNativeBoss(
            BossRoute route,
            BossNativeRoute nativeRoute,
            Action<string> report,
            Action<bool> resolved)
        {
            var deadline =
                Time.realtimeSinceStartup +
                SceneBossTimeout;
            while (Time.realtimeSinceStartup < deadline)
            {
                AdvanceAutomatedConversation(
                    route.CommandIndex);
                if (nativeRoute.CommandIndex == LeshyBossIndex)
                {
                    var boss = FindActiveNativeBoss<EnemyWormBoss>();
                    if (boss != null)
                    {
                        ResolveNativeBoss(
                            route,
                            boss,
                            resolved);
                        yield break;
                    }
                }
                else if (nativeRoute.CommandIndex == HeketBossIndex)
                {
                    var boss = FindActiveNativeBoss<EnemyFrogBoss>();
                    if (boss != null)
                    {
                        ResolveNativeBoss(
                            route,
                            boss,
                            resolved);
                        yield break;
                    }
                }
                else if (nativeRoute.CommandIndex ==
                         ZeparVariantBossIndex)
                {
                    var frogBoss =
                        FindActiveNativeBoss<EnemyFrogBoss>();
                    if (frogBoss != null &&
                        !zeparVariantSpawnRequested)
                    {
                        zeparVariantSpawnRequested = true;
                        try
                        {
                            FrogSpawnMiniBossesMethod?.Invoke(
                                frogBoss,
                                null);
                            Trace(
                                $"zepar variant native summon requested: " +
                                $"index={route.CommandText}, " +
                                $"frog={frogBoss.gameObject.name}, " +
                                $"method={(FrogSpawnMiniBossesMethod != null)}.");
                        }
                        catch (Exception exception)
                        {
                            TraceException(
                                $"zepar variant native summon failed: " +
                                $"index={route.CommandText}",
                                exception);
                        }
                    }

                    var variant =
                        FindActiveNativeBoss<
                            EnemyHopperMortarMiniboss>();
                    if (variant != null)
                    {
                        ResolveNativeBoss(
                            route,
                            variant,
                            resolved);
                        yield break;
                    }
                }
                else if (nativeRoute.CommandIndex == KallamarBossIndex)
                {
                    var boss =
                        FindActiveNativeBoss<EnemyTentacleMonster>();
                    if (boss != null)
                    {
                        ResolveNativeBoss(
                            route,
                            boss,
                            resolved);
                        yield break;
                    }
                }
                else if (nativeRoute.CommandIndex == ShamuraBossIndex)
                {
                    var boss =
                        FindActiveNativeBoss<EnemySpiderMonster>();
                    if (boss != null)
                    {
                        ResolveNativeBoss(
                            route,
                            boss,
                            resolved);
                        yield break;
                    }
                }
                else if (nativeRoute.CommandIndex == MarchosiasBossIndex)
                {
                    var boss =
                        FindActiveNativeBoss<EnemyWolfBoss>();
                    if (boss != null)
                    {
                        ResolveNativeBoss(
                            route,
                            boss,
                            resolved);
                        yield break;
                    }
                }
                else if (nativeRoute.CommandIndex == YngyaBossIndex)
                {
                    var boss =
                        FindActiveNativeBoss<EnemyYngyaBoss>();
                    if (boss != null)
                    {
                        ResolveNativeBoss(
                            route,
                            boss,
                            resolved);
                        yield break;
                    }
                }
                else if (nativeRoute.CommandIndex == DeathCatBossIndex)
                {
                    UnitObject boss =
                        deathCatTestPhase == DeathCatSecondPhase
                            ? (UnitObject)FindActiveNativeBoss<
                                EnemyDeathCatBoss>()
                            : FindActiveNativeBoss<EnemyGuardian1>();
                    if (boss != null)
                    {
                        ResolveNativeBoss(
                            route,
                            boss,
                            resolved);
                        yield break;
                    }
                }

                if (nativeRoute.CommandIndex != LeshyBossIndex &&
                    nativeRoute.CommandIndex != HeketBossIndex &&
                    nativeRoute.CommandIndex != KallamarBossIndex &&
                    nativeRoute.CommandIndex != ShamuraBossIndex &&
                    nativeRoute.CommandIndex != MarchosiasBossIndex &&
                    nativeRoute.CommandIndex != YngyaBossIndex &&
                    nativeRoute.CommandIndex != DeathCatBossIndex &&
                    nativeRoute.CommandIndex !=
                        ZeparVariantBossIndex)
                {
                    BindSceneHealths();
                    if (targetHealths.Count > 0)
                    {
                        resolved?.Invoke(true);
                        yield break;
                    }
                }

                yield return null;
            }

            report?.Invoke(
                $"Scene {nativeRoute.SceneName} entered the boss room, but " +
                $"the expected native boss was not created for boss " +
                $"{route.CommandText}.");
            Trace(
                $"native boss missing: index={route.CommandText}, " +
                $"room={normalBossRoomRoot?.name ?? "none"}.");
            resolved?.Invoke(false);
        }

        private T FindActiveNativeBoss<T>()
            where T : UnitObject
        {
            return Resources
                .FindObjectsOfTypeAll<T>()
                .FirstOrDefault(candidate =>
                    candidate != null &&
                    candidate.gameObject != null &&
                    candidate.gameObject.scene.IsValid() &&
                    candidate.gameObject.activeInHierarchy &&
                    candidate.health != null &&
                    candidate.health.HP > 0f &&
                    normalBossRoomRoot != null &&
                    candidate.transform.IsChildOf(
                        normalBossRoomRoot.transform));
        }

        private void TryRecoverAutomatedYngyaIntro()
        {
            var activePlayer = PlayerFarming.Instance;
            var inYngyaIntro =
                currentRoute != null &&
                currentRoute.CommandIndex == YngyaBossIndex &&
                IsAutomatedRoute(currentRoute.CommandIndex) &&
                activePlayer != null &&
                activePlayer.state != null &&
                activePlayer.state.CURRENT_STATE ==
                    StateMachine.State.CustomAnimation;
            if (!inYngyaIntro)
            {
                return;
            }

            if (automatedYngyaCustomAnimationStartedAt < 0f)
            {
                automatedYngyaCustomAnimationStartedAt =
                    Time.unscaledTime;
                return;
            }

            if (automatedYngyaFallbackTriggered ||
                Time.unscaledTime -
                automatedYngyaCustomAnimationStartedAt < 20f)
            {
                return;
            }

            var boss = FindActiveNativeBoss<EnemyYngyaBoss>();
            if (boss == null)
            {
                return;
            }

            boss.StopAllCoroutines();
            foreach (var current in PlayerFarming.players)
            {
                if (current == null || current.state == null)
                {
                    continue;
                }

                current.state.LockStateChanges = false;
            }

            PlayerFarming.SetStateForAllPlayers(
                StateMachine.State.Idle,
                false,
                null);
            GameManager.GetInstance()?.OnConversationEnd(
                true,
                true);
            boss.Play();
            automatedYngyaFallbackTriggered = true;
            Trace(
                "automated yngya intro fallback invoked: " +
                $"animationSeconds=" +
                $"{Time.unscaledTime - automatedYngyaCustomAnimationStartedAt:F1}.");
        }

        private void ResolveNativeBoss(
            BossRoute route,
            UnitObject boss,
            Action<bool> resolved)
        {
            targetHealths.Clear();
            CollectTargetHealths(
                boss.gameObject,
                targetHealths);
            Trace(
                $"native boss resolved: index={route.CommandText}, " +
                $"type={boss.GetType().FullName}, " +
                $"object={boss.gameObject.name}, " +
                $"active={boss.gameObject.activeInHierarchy}, " +
                $"healths={targetHealths.Count}.");
            resolved?.Invoke(
                targetHealths.Count > 0);
        }

        private void AdvanceAutomatedConversation(
            int commandIndex)
        {
            if (!IsAutomatedRoute(commandIndex) ||
                ConversationAdvanceMethod == null ||
                MMConversation.mmConversation == null ||
                MMConversation.CURRENT_CONVERSATION == null ||
                Time.unscaledTime <
                nextAutomatedConversationAdvance)
            {
                return;
            }

            nextAutomatedConversationAdvance =
                Time.unscaledTime + 0.8f;
            try
            {
                ConversationAdvanceMethod.Invoke(
                    MMConversation.mmConversation,
                    null);
                Trace(
                    $"automated conversation advanced: " +
                    $"index={commandIndex:D2}, " +
                    $"position={MMConversation.Position}.");
            }
            catch (Exception exception)
            {
                TraceException(
                    $"automated conversation advance failed: " +
                    $"index={commandIndex:D2}",
                    exception);
            }
        }

        private static bool IsAutomatedRoute(
            int commandIndex)
        {
            var configured =
                Environment.GetEnvironmentVariable(
                    "BBB_AUTO_TEST_BOSS");
            return int.TryParse(configured, out var index) &&
                   index == commandIndex;
        }

        private IEnumerator LoadAndInstantiate(
            BossRoute route,
            Transform parent,
            Vector3 localPosition)
        {
            lastLoadedInstance = null;
            Trace(
                $"addressables begin: index={route.CommandText}, " +
                $"key={route.AddressKey}, parent={(parent != null)}.");
            var handle =
                Addressables.LoadAssetAsync<GameObject>(
                    route.AddressKey);
            handles.Add(handle);
            var timeout =
                Time.realtimeSinceStartup +
                LoadTimeout;
            while (!handle.IsDone &&
                   Time.realtimeSinceStartup < timeout)
            {
                yield return null;
            }

            Trace(
                $"addressables settled: index={route.CommandText}, " +
                $"done={handle.IsDone}, status={handle.Status}, " +
                $"result={(handle.Result != null)}, " +
                $"error={handle.OperationException}");
            if (!handle.IsDone ||
                handle.Status !=
                AsyncOperationStatus.Succeeded ||
                handle.Result == null)
            {
                Plugin.Log?.LogError(
                    "3BMod Boss Lab failed to load " +
                    $"boss {route.CommandText}: " +
                    $"done={handle.IsDone}, " +
                    $"status={handle.Status}, " +
                    $"error={handle.OperationException}");
                yield return null;
            }
            else
            {
                var prefab = handle.Result;
                if (route.Kind == BossRouteKind.RoomPrefab)
                {
                    var brute = prefab
                        .GetComponentsInChildren<EnemyBruteBoss>(true)
                        .FirstOrDefault();
                    if (brute == null)
                    {
                        Plugin.Log?.LogError(
                            "3BMod Boss Lab room asset did not contain " +
                            $"EnemyBruteBoss: boss {route.CommandText}");
                        yield return null;
                        yield break;
                    }

                    prefab = brute.gameObject;
                    Trace(
                        $"room asset boss extracted: " +
                        $"index={route.CommandText}, " +
                        $"name={prefab.name}.");
                }

                var instance = Instantiate(
                    prefab,
                    parent,
                    false);
                instance.name =
                    $"Boss Lab {route.CommandText} " +
                    route.EnglishName;
                instance.transform.localPosition =
                    localPosition;
                lastLoadedInstance = instance;
                Trace(
                    $"prefab instantiated: index={route.CommandText}, " +
                    $"name={instance.name}, " +
                    $"activeSelf={instance.activeSelf}, " +
                    $"activeInHierarchy={instance.activeInHierarchy}, " +
                    $"position={instance.transform.position}.");
            }
        }

        private void BindLoadedBosses(
            BossRoute route,
            GameObject primary,
            GameObject companion,
            Action<string> report)
        {
            targetHealths.Clear();
            CollectTargetHealths(
                primary,
                targetHealths);
            if (companion != null)
            {
                CollectTargetHealths(
                    companion,
                    targetHealths);
            }
            Trace(
                $"health scan: index={route.CommandText}, " +
                $"count={targetHealths.Count}, " +
                $"primary={(primary != null)}, " +
                $"companion={(companion != null)}.");

            foreach (var health in targetHealths)
            {
                var showBar =
                    health.GetComponent<ShowHPBar>();
                if (showBar != null)
                {
                    showBar.enabled = false;
                }

                health.invincible = false;
                health.untouchable = false;
                health.enabled = true;
            }
            Trace(
                $"health binding complete: index={route.CommandText}, " +
                $"count={targetHealths.Count}.");

            if (normalBossRoomRoot != null &&
                sessionRoot != null &&
                targetHealths.Count > 0)
            {
                sessionRoot
                    .AddComponent<BossLabEnemyIsolation>()
                    .Initialize(
                        normalBossRoomRoot,
                        targetHealths,
                        Trace);
            }

            Trace(
                $"normal room boss bound: kind={route.Kind}, " +
                $"roomRoot={(normalBossRoomRoot != null)}.");
            Time.timeScale = 1f;
            SimulationManager.UnPause();

            if (companion == null)
            {
                var mainHealth =
                    FindPrimaryHealth(
                        targetHealths);
                if (mainHealth != null)
                {
                    UIBossHUD.Play(
                        mainHealth,
                        route.DisplayName);
                }
            }
            else
            {
                var first =
                    FindPrimaryHealth(
                        targetHealths,
                        primary);
                var second =
                    FindPrimaryHealth(
                        targetHealths,
                        companion);
                if (first != null &&
                    second != null)
                {
                    var companionRoute =
                        BossRouteCatalog.TryGet(
                            CompanionIndex(
                                route.CommandIndex),
                            out var found)
                            ? found
                            : null;
                    DoubleUIBossHUD.Play(
                        first,
                        route.DisplayName,
                        second,
                        companionRoute != null
                            ? companionRoute.DisplayName
                            : "Companion");
                }
            }

            if (route.Kind == BossRouteKind.Prefab)
            {
                if (route.CommandIndex == LeshyBossIndex)
                {
                    StartCoroutine(
                        StartLeshyWithoutIntro(
                            route,
                            primary,
                            report));
                }
                else
                {
                    foreach (var intro in
                        primary.GetComponentsInChildren<BossIntro>(
                            true))
                    {
                        if (intro != null &&
                            intro.gameObject.activeInHierarchy)
                        {
                            Trace(
                                $"boss intro starting: " +
                                $"index={route.CommandText}, " +
                                $"type={intro.GetType().FullName}, " +
                                $"object={intro.gameObject.name}.");
                            StartCoroutine(
                                intro.PlayRoutine(false));
                        }
                    }
                }
            }

            if (targetHealths.Count == 0)
            {
                Trace(
                    $"no team2 health found: index={route.CommandText}.");
                report?.Invoke(
                    "Prefab loaded but no team2 Health was found.");
            }
            else
            {
                Trace(
                    $"boss lab ready: index={route.CommandText}, " +
                    $"healths={targetHealths.Count}, " +
                    $"primaryPosition={primary.transform.position}.");
            }
        }

        private IEnumerator StartLeshyWithoutIntro(
            BossRoute route,
            GameObject primary,
            Action<string> report)
        {
            var wormBoss =
                primary
                    .GetComponentsInChildren<EnemyWormBoss>(true)
                    .FirstOrDefault();
            if (wormBoss == null)
            {
                Trace(
                    $"leshy intro bypass failed: index={route.CommandText}, " +
                    "EnemyWormBoss=null.");
                report?.Invoke(
                    "Boss 01 loaded without the expected EnemyWormBoss.");
                yield break;
            }

            foreach (var intro in
                primary.GetComponentsInChildren<BossIntro>(true))
            {
                if (intro == null)
                {
                    continue;
                }

                intro.StopAllCoroutines();
                intro.enabled = false;
                Destroy(intro);
                Trace(
                    $"leshy prefab intro removed: " +
                    $"index={route.CommandText}, " +
                    $"type={intro.GetType().FullName}, " +
                    $"object={intro.gameObject.name}.");
            }

            try
            {
                wormBoss.Preload();
            }
            catch (Exception exception)
            {
                TraceException(
                    $"leshy preload failed: index={route.CommandText}",
                    exception);
                report?.Invoke(
                    "Boss 01 preload failed. Check boss2.1-runtime.log.");
                yield break;
            }

            var deadline =
                Time.realtimeSinceStartup +
                LoadTimeout;
            while (Time.realtimeSinceStartup < deadline)
            {
                var spawnables =
                    WormSpawnableAssetsField?.GetValue(wormBoss)
                        as IList;
                if (spawnables != null &&
                    spawnables.Count > 0)
                {
                    break;
                }

                yield return null;
            }

            var loadedSpawnables =
                WormSpawnableAssetsField?.GetValue(wormBoss)
                    as IList;
            if (loadedSpawnables == null ||
                loadedSpawnables.Count == 0)
            {
                Trace(
                    $"leshy phase start rejected: " +
                    $"index={route.CommandText}, " +
                    $"spawnables={(loadedSpawnables == null ? "null" : loadedSpawnables.Count.ToString())}.");
                report?.Invoke(
                    "Boss 01 summon resources did not finish loading.");
                yield break;
            }

            wormBoss.BeginPhase1();
            Trace(
                $"leshy phase 1 started without intro: " +
                $"index={route.CommandText}, " +
                $"spawnables={loadedSpawnables.Count}, " +
                $"position={wormBoss.transform.position}.");
        }

        private void BindSceneHealths()
        {
            targetHealths.Clear();
            foreach (var health in
                Resources.FindObjectsOfTypeAll<Health>())
            {
                if (health == null ||
                    health.gameObject == null ||
                    !health.gameObject.scene.IsValid() ||
                    health.team != Health.Team.Team2 ||
                    health.HP <= 0f)
                {
                    continue;
                }

                targetHealths.Add(health);
            }
        }

        private static void CollectTargetHealths(
            GameObject root,
            List<Health> destination)
        {
            if (root == null)
            {
                return;
            }

            foreach (var health in
                root.GetComponentsInChildren<Health>(true))
            {
                if (health == null ||
                    health.team != Health.Team.Team2 ||
                    destination.Contains(health))
                {
                    continue;
                }

                destination.Add(health);
            }
        }

        private Health FindPhaseTarget()
        {
            if (targetHealths.Count == 0 &&
                currentRoute != null &&
                currentRoute.Kind == BossRouteKind.Scene)
            {
                BindSceneHealths();
            }

            return targetHealths
                .Where(health =>
                    health != null &&
                    health.HP > 0f)
                .OrderByDescending(health =>
                    BossHealthPhaseRules.Resolve(health)
                        ?.Thresholds.Count ?? 0)
                .FirstOrDefault();
        }

        private static Health FindPrimaryHealth(
            IList<Health> healths,
            GameObject root = null)
        {
            return healths
                .Where(health =>
                    health != null &&
                    health.HP > 0f &&
                    (root == null ||
                     health.transform.IsChildOf(
                         root.transform)))
                .OrderByDescending(health =>
                    health.GetComponent<UnitObject>() != null &&
                    health
                        .GetComponent<UnitObject>()
                        .IsBoss)
                .ThenByDescending(health =>
                    health.totalHP)
                .FirstOrDefault();
        }

        private static bool IsDualBoss(int index)
        {
            return index >= 14 && index <= 17;
        }

        private static int CompanionIndex(int index)
        {
            switch (index)
            {
                case 14:
                    return 16;
                case 15:
                    return 17;
                case 16:
                    return 14;
                case 17:
                    return 15;
                default:
                    return index;
            }
        }

        private static bool TryGetDualCompanion(
            int index,
            out BossRoute route)
        {
            return BossRouteCatalog.TryGet(
                CompanionIndex(index),
                out route) &&
                route.CommandIndex != index;
        }

        private static void BindDualPartners(
            GameObject dorryObject,
            GameObject brogyObject)
        {
            if (DualPartnerField == null)
            {
                return;
            }

            var dorry =
                dorryObject
                    .GetComponentInChildren<
                        EnemyDorryMiniboss>(true);
            var brogy =
                brogyObject
                    .GetComponentInChildren<
                        EnemyBrogyMiniboss>(true);
            if (dorry == null || brogy == null)
            {
                return;
            }

            DualPartnerField.SetValue(dorry, brogy);
            DualPartnerField.SetValue(brogy, dorry);
        }

        private void PrepareNormalBossHost(BossRoute route)
        {
            owner?.PrepareBossNormalRoomSession();
            Trace(
                $"normal boss host requested: index={route.CommandText}, " +
                $"kind={route.Kind}.");
        }

        // DEPRECATED BOSS2.1: Hosts every Boss in Dungeon 1. BOSS3.0
        // must never call this generic-room path.
        private IEnumerator LoadNormalDungeonBossRoom(
            BossRoute route,
            Action<string> report)
        {
            normalBossRoomRoot = null;
            PrepareNormalBossHost(route);

            var sceneLoaded = false;
            try
            {
                PlayerFarming.Location =
                    FollowerLocation.Dungeon1_1;
                PlayerFarming.LastLocation =
                    FollowerLocation.Dungeon1_1;
                Inteaction_DoorRoomDoor.GetFloor(
                    FollowerLocation.Dungeon1_1,
                    false);
                if (DataManager.Instance != null)
                {
                    DataManager.Instance.AllowSaving = false;
                    DataManager.Instance.DisableSaving = true;
                }

                MMTransition.Play(
                    MMTransition.TransitionType.ChangeRoomWaitToResume,
                    MMTransition.Effect.BlackFade,
                    NormalDungeonScene,
                    2f,
                    $"Boss {route.CommandText}",
                    null,
                    () => sceneLoaded = true);
                Trace(
                    "native dungeon run started: " +
                    $"location={PlayerFarming.Location}, " +
                    $"scene={NormalDungeonScene}.");
            }
            catch (Exception exception)
            {
                TraceException(
                    "native dungeon run startup failed",
                    exception);
                report?.Invoke(
                    "Could not start the native dungeon test run.");
                yield break;
            }

            var sceneDeadline =
                Time.realtimeSinceStartup +
                NormalBossRoomTimeout;
            while (!sceneLoaded &&
                   Time.realtimeSinceStartup < sceneDeadline)
            {
                yield return null;
            }

            if (!sceneLoaded)
            {
                Trace(
                    "native dungeon scene load timed out: " +
                    $"scene={NormalDungeonScene}.");
                report?.Invoke(
                    "Timed out loading the native dungeon scene.");
                yield break;
            }

            var mapDeadline =
                Time.realtimeSinceStartup +
                NormalBossRoomTimeout;
            MapManager mapManager = null;
            Node bossNode = null;
            var attemptedMapGeneration = false;
            var nextMapTrace = 0f;
            while (Time.realtimeSinceStartup < mapDeadline)
            {
                if (MMTransition.IsPlaying)
                {
                    if (Time.unscaledTime >= nextMapTrace)
                    {
                        nextMapTrace =
                            Time.unscaledTime + 5f;
                        Trace(
                            "waiting for scene transition before boss node.");
                    }

                    yield return null;
                    continue;
                }

                mapManager =
                    MapManager.Instance ??
                    FindObjectOfType<MapManager>();
                if (mapManager != null &&
                    mapManager.CurrentMap == null &&
                    !attemptedMapGeneration)
                {
                    attemptedMapGeneration = true;
                    Trace(
                        "native map was empty; generating a new map.");
                    mapManager.GenerateNewMap();
                    Trace(
                        "native map generation requested: " +
                        $"map={(mapManager.CurrentMap != null)}.");
                }

                if (mapManager != null &&
                    mapManager.CurrentMap != null)
                {
                    bossNode =
                        mapManager.CurrentMap.GetBossNode() ??
                        mapManager.CurrentMap.GetLeaderNode() ??
                        mapManager.CurrentMap.GetFinalBossNode();
                    if (bossNode != null)
                    {
                        break;
                    }
                }

                if (mapManager != null &&
                    !attemptedMapGeneration &&
                    mapManager.CurrentMap != null &&
                    bossNode == null)
                {
                    attemptedMapGeneration = true;
                    Trace(
                        "native map contained no boss node; regenerating.");
                    mapManager.GenerateNewMap();
                    Trace(
                        "native map regeneration requested: " +
                        $"map={(mapManager.CurrentMap != null)}.");
                }

                if (Time.unscaledTime >= nextMapTrace)
                {
                    nextMapTrace =
                        Time.unscaledTime + 5f;
                    Trace(
                        "native map wait: " +
                        $"manager={(mapManager != null)}, " +
                        $"map={(mapManager != null && mapManager.CurrentMap != null)}, " +
                        $"bossNode={(bossNode != null)}.");
                }

                yield return null;
            }

            if (mapManager == null ||
                bossNode == null)
            {
                Trace(
                    "native map did not expose a Mini Boss node: " +
                    $"manager={(mapManager != null)}, " +
                    $"node={(bossNode != null)}.");
                report?.Invoke(
                    "The native dungeon map did not expose a boss node.");
                yield break;
            }

            Trace(
                "native boss node selected: " +
                $"type={bossNode.nodeType}, " +
                $"point={bossNode.point.x},{bossNode.point.y}.");
            mapManager.AddNodeToPath(bossNode);
            yield return new WaitForSecondsRealtime(1f);
            var currentNode = mapManager.CurrentNode;
            Trace(
                "native map path updated: " +
                $"current={(currentNode == null ? "none" : currentNode.nodeType.ToString())}, " +
                $"point={(currentNode == null ? "none" : $"{currentNode.point.x},{currentNode.point.y}")}.");
            var generator = BiomeGenerator.Instance;
            var bossRoomPath =
                bossNode.blueprint != null &&
                bossNode.blueprint.RoomPrefabs != null &&
                bossNode.blueprint.RoomPrefabs.Length > 0
                    ? bossNode.blueprint.RoomPrefabs[0]
                    : generator != null
                        ? generator.LeaderRoomPath
                        : string.Empty;
            if (generator == null ||
                string.IsNullOrEmpty(bossRoomPath))
            {
                Trace(
                    "native boss node had no room prefab: " +
                    $"generator={(generator != null)}, " +
                    $"path={bossRoomPath}.");
                report?.Invoke(
                    "The native boss node did not provide a room prefab.");
                yield break;
            }

            generator.OverrideRooms =
                new List<BiomeGenerator.OverrideRoom>
                {
                    new BiomeGenerator.OverrideRoom
                    {
                        North =
                            GenerateRoom.ConnectionTypes.DoorRoom,
                        South =
                            GenerateRoom.ConnectionTypes.Entrance,
                        Generated =
                            BiomeGenerator.FixedRoom.Generate
                                .GenerateOnLoad,
                        PrefabPath = bossRoomPath
                    }
                };
            generator.OverrideRandomWalk = true;
            generator.DoFirstArrivalRoutine = true;
            Trace(
                "native Boss override room requested: " +
                $"path={bossRoomPath}.");
            generator.Regenerate(null);

            var deadline =
                Time.realtimeSinceStartup +
                NormalBossRoomTimeout;
            MiniBossManager nativeManager = null;
            var nextNormalRoomTrace = 0f;
            while (Time.realtimeSinceStartup < deadline)
            {
                if (Time.unscaledTime >= nextNormalRoomTrace)
                {
                    nextNormalRoomTrace =
                        Time.unscaledTime + 2f;
                    TraceNormalBossRoomWait(
                        nativeManager);
                }

                if (TryResolveNormalBossRoom(
                        out normalBossRoomRoot,
                        out normalBossSpawnPosition,
                        out nativeManager))
                {
                    break;
                }

                yield return null;
            }

            if (normalBossRoomRoot == null)
            {
                Trace(
                    "normal boss-room wait timed out: " +
                    $"room={(normalBossRoomRoot != null)}, " +
                    $"manager={(nativeManager != null)}.");
                report?.Invoke(
                    "Timed out entering the normal dungeon boss room.");
                yield break;
            }

            TraceNormalBossRoomWait(
                nativeManager);
            RemoveNativeBosses(
                normalBossRoomRoot,
                nativeManager);
            yield return null;
            PlacePlayersInsideBossArena();
            yield return new WaitForSecondsRealtime(0.5f);
            PlacePlayersInsideBossArena();
            GiveBossLabDefaultSword();
            Trace(
                $"normal boss-room ready: room={normalBossRoomRoot.name}, " +
                $"center={normalBossSpawnPosition}.");
        }

        private static void TraceNormalBossRoomWait(
            MiniBossManager manager)
        {
            var generator = BiomeGenerator.Instance;
            var room = generator != null
                ? generator.CurrentRoom
                : null;
            var roomObject = room != null
                ? room.GameObject
                : null;
            var generateRoom =
                roomObject != null
                    ? roomObject.GetComponentInChildren<GenerateRoom>(
                        true)
                    : null;
            var player = PlayerFarming.Instance;
            var roomPath = room != null
                ? room.GameObjectPath ?? string.Empty
                : string.Empty;
            var playerState = player != null &&
                              player.state != null
                ? player.state.CURRENT_STATE.ToString()
                : "none";
            var playerPosition = player != null
                ? player.transform.position.ToString()
                : "none";
            Trace(
                "normal room probe: " +
                $"transition={MMTransition.IsPlaying}, " +
                $"canResume={MMTransition.CanResume}, " +
                $"room={(room != null)}, " +
                $"path={roomPath}, " +
                $"active={(room != null && room.Active)}, " +
                $"completed={(room != null && room.Completed)}, " +
                $"pathing={(generateRoom != null && generateRoom.GeneratedPathing)}, " +
                $"decorations={(generateRoom != null && generateRoom.GeneratedDecorations)}, " +
                $"player={(player != null)}, " +
                $"state={playerState}, " +
                $"gotoActive={(player != null && player.GoToAndStopping)}, " +
                $"position={playerPosition}, " +
                $"doors={Door.Doors.Count}, " +
                $"locks={RoomLockController.RoomLockControllers.Count}, " +
                $"manager={(manager != null)}.");
        }

        private static bool TryResolveNormalBossRoom(
            out GameObject roomRoot,
            out Vector3 roomCenter,
            out MiniBossManager manager)
        {
            roomRoot = null;
            roomCenter = Vector3.zero;
            manager = null;

            var generator = BiomeGenerator.Instance;
            if (generator == null ||
                generator.CurrentRoom == null ||
                generator.CurrentRoom.GameObject == null ||
                PlayerFarming.Instance == null ||
                !GameManager.IsDungeon(PlayerFarming.Location) ||
                MMTransition.IsPlaying)
            {
                return false;
            }

            roomRoot = generator.CurrentRoom.GameObject;
            manager = Resources
                .FindObjectsOfTypeAll<MiniBossManager>()
                .FirstOrDefault(candidate =>
                    candidate != null &&
                    candidate.gameObject.scene.IsValid() &&
                    candidate.isActiveAndEnabled);
            var roomPath =
                generator.CurrentRoom.GameObjectPath ??
                string.Empty;
            var isBossRoom =
                roomPath.IndexOf(
                    "Boss Room",
                    StringComparison.OrdinalIgnoreCase) >= 0;
            if (manager == null && !isBossRoom)
            {
                return false;
            }

            var generateRoom =
                roomRoot.GetComponentInChildren<GenerateRoom>(true);
            roomCenter = generateRoom != null &&
                         generateRoom.RoomTransform != null
                ? generateRoom.RoomTransform.bounds.center
                : generator.CurrentRoom.GameObject.transform.position;
            roomCenter.z = 0f;
            return true;
        }

        private static void RemoveNativeBosses(
            GameObject roomRoot,
            MiniBossManager manager)
        {
            if (manager != null)
            {
                manager.StopAllCoroutines();
                manager.enabled = false;
            }

            foreach (var controller in
                roomRoot.GetComponentsInChildren<MiniBossController>(
                    true))
            {
                if (controller != null)
                {
                    Destroy(controller.gameObject);
                }
            }

            var nativeLeshyRoots =
                roomRoot
                    .GetComponentsInChildren<EnemyWormBoss>(true)
                    .Where(leshy => leshy != null)
                    .Select(leshy =>
                    {
                        var controller =
                            leshy.GetComponentInParent<MiniBossController>();
                        return controller != null
                            ? controller.gameObject
                            : leshy.gameObject;
                    })
                    .Distinct()
                    .ToArray();
            foreach (var leshyRoot in nativeLeshyRoots)
            {
                leshyRoot.SetActive(false);
                Destroy(leshyRoot);
            }

            var ritualRoots =
                roomRoot
                    .GetComponentsInChildren<WormBossIntroRitual>(true)
                    .Where(ritual => ritual != null)
                    .Select(ritual => ritual.gameObject)
                    .Distinct()
                    .ToArray();
            foreach (var ritualRoot in ritualRoots)
            {
                ritualRoot.SetActive(false);
                Destroy(ritualRoot);
            }

            foreach (var health in Health.team2.ToArray())
            {
                if (health == null ||
                    health.gameObject == null ||
                    !health.gameObject.scene.IsValid())
                {
                    continue;
                }

                if (roomRoot == null ||
                    health.transform.IsChildOf(
                        roomRoot.transform))
                {
                    Destroy(health.gameObject);
                }
            }

            UIBossHUD.Hide();
            DoubleUIBossHUD.Hide();
            var gameManager = GameManager.GetInstance();
            if (gameManager != null)
            {
                gameManager.OnConversationEnd(true, true);
            }
            PlayerFarming.SetStateForAllPlayers(
                StateMachine.State.Idle,
                false,
                null);
            Time.timeScale = 1f;
            SimulationManager.UnPause();
            Trace(
                "native mini-boss removed before selected boss spawn: " +
                $"manager={(manager != null)}, " +
                $"nativeLeshyRoots={nativeLeshyRoots.Length}, " +
                $"leshyRitualRoots={ritualRoots.Length}.");
        }

        private void PlacePlayersInsideBossArena()
        {
            var players =
                PlayerFarming.players
                    .Where(player =>
                        player != null &&
                        player.gameObject != null &&
                        player.gameObject.activeInHierarchy)
                    .ToArray();
            if (players.Length == 0)
            {
                Trace(
                    "boss lab player placement skipped: no active players.");
                return;
            }

            var candidateOffsets =
                new[]
                {
                    Vector3.down * PlayerArenaOffset,
                    Vector3.up * PlayerArenaOffset,
                    Vector3.left * PlayerArenaOffset,
                    Vector3.right * PlayerArenaOffset,
                    Vector3.down * (PlayerArenaOffset * 0.75f)
                };
            var basePosition =
                normalBossSpawnPosition +
                candidateOffsets[0];
            foreach (var offset in candidateOffsets)
            {
                var candidate =
                    normalBossSpawnPosition +
                    offset;
                candidate.z = 0f;
                if (!RoomLockController.IsPositionOutOfRoom(
                        candidate,
                        true))
                {
                    basePosition = candidate;
                    break;
                }
            }

            PlayerFarming.SetStateForAllPlayers(
                StateMachine.State.Idle,
                true,
                null);
            for (var index = 0;
                 index < players.Length;
                 index++)
            {
                var current = players[index];
                var horizontalOffset =
                    (index - (players.Length - 1) * 0.5f) *
                    PlayerArenaSpacing;
                var target =
                    basePosition +
                    Vector3.right * horizontalOffset;
                target.z = 0f;
                var previous = current.transform.position;
                current.transform.position = target;
                Trace(
                    "boss lab player placed inside arena: " +
                    $"index={index}, previous={previous}, " +
                    $"target={target}, " +
                    $"outOfRoom={RoomLockController.IsPositionOutOfRoom(target, true)}.");
            }

            Physics2D.SyncTransforms();
            PlayerFarming.SetStateForAllPlayers(
                StateMachine.State.Idle,
                false,
                null);
            Trace(
                "boss lab arena placement complete: " +
                $"players={players.Length}, " +
                $"base={basePosition}.");
        }

        private static void GiveBossLabDefaultSword()
        {
            var equipped = 0;
            foreach (var player in PlayerFarming.players)
            {
                if (player == null ||
                    player.gameObject == null ||
                    !player.gameObject.activeInHierarchy)
                {
                    continue;
                }

                var weapon = player.playerWeapon;
                if (weapon == null)
                {
                    continue;
                }

                weapon.StopAttackRoutine();
                weapon.StopHeavyAttackRoutine();
                weapon.ForceWeapons = true;
                weapon.SetWeapon(EquipmentType.Sword, 1);
                player.currentWeaponLevel = 1;
                player.HoldingAttack = false;
                player.HeavyAttackCharge = 0f;
                player.state.CURRENT_STATE =
                    StateMachine.State.Idle;
                equipped++;
            }

            Trace(
                "boss lab default sword equipped: " +
                $"players={equipped}, weapon={EquipmentType.Sword}, level=1.");
        }

        private void ClearCurrentBoss()
        {
            CheatConsole.ForcedMiniBossIndex = -1;
            Trace(
                $"clear begin: route=" +
                $"{(currentRoute == null ? "none" : currentRoute.CommandText)}, " +
                $"session={(sessionRoot != null)}, " +
                $"handles={handles.Count}, " +
                $"healths={targetHealths.Count}.");
            UIBossHUD.Hide();
            DoubleUIBossHUD.Hide();
            targetHealths.Clear();

            if (sessionRoot != null)
            {
                Destroy(sessionRoot);
                sessionRoot = null;
            }
            normalBossRoomRoot = null;

            foreach (var handle in handles)
            {
                if (handle.IsValid())
                {
                    Addressables.Release(handle);
                }
            }

            handles.Clear();
            Projectile.ClearProjectiles();
            TrapPoison.RemoveAllPoison();
            Time.timeScale = 1f;
            SimulationManager.UnPause();
            Trace(
                $"clear complete: route=" +
                $"{(currentRoute == null ? "none" : currentRoute.CommandText)}.");
        }

        private static void TraceException(
            string context,
            Exception exception)
        {
            Trace(
                $"{context}: " +
                $"{exception.GetType().FullName}: " +
                $"{exception.Message}{Environment.NewLine}" +
                exception.StackTrace);
        }

        private static void Trace(string message)
        {
            var line =
                $"{DiagnosticPrefix} {message} " +
                $"utc={DateTime.UtcNow:O}";
            Plugin.Log?.LogInfo(line);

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
                        DiagnosticFileName),
                    $"{DateTime.Now:yyyy-MM-dd HH:mm:ss.fff} " +
                    $"{line}{Environment.NewLine}");
            }
            catch
            {
            }
        }

        private void OnDestroy()
        {
            AutomatedInteractHeld = false;
            if (!shuttingDown)
            {
                ClearCurrentBoss();
            }
        }
    }

    [HarmonyPatch(
        typeof(RewiredGameplayInputSource),
        nameof(RewiredGameplayInputSource.GetInteractButtonHeld))]
    internal static class BossLabAutomatedInteractPatch
    {
        private static bool loggedActive;

        [HarmonyPrefix]
        private static bool Prefix(
            PlayerFarming playerFarming,
            ref bool __result)
        {
            if (!BossLabController.AutomatedInteractHeld ||
                (playerFarming != null &&
                 playerFarming != PlayerFarming.Instance))
            {
                loggedActive = false;
                return true;
            }

            if (!loggedActive)
            {
                loggedActive = true;
                Plugin.Log?.LogInfo(
                    "[BOSS3.5] automated Yngya interact held.");
            }

            __result = true;
            return false;
        }
    }

    internal sealed class BossLabEnemyIsolation : MonoBehaviour
    {
        private readonly List<Health> allowed =
            new List<Health>();
        private GameObject roomRoot;
        private Action<string> trace;

        internal void Initialize(
            GameObject root,
            IList<Health> targets,
            Action<string> traceAction)
        {
            roomRoot = root;
            trace = traceAction;
            allowed.Clear();
            if (targets != null)
            {
                foreach (var health in targets)
                {
                    if (health != null &&
                        !allowed.Contains(health))
                    {
                        allowed.Add(health);
                    }
                }
            }

            trace?.Invoke(
                "boss lab enemy isolation armed: " +
                $"allowed={allowed.Count}, " +
                $"room={(roomRoot != null ? roomRoot.name : "none")}.");
            Sweep();
        }

        private void Update()
        {
            Sweep();
        }

        private void Sweep()
        {
            if (roomRoot == null)
            {
                return;
            }

            var removed = 0;
            foreach (var health in Health.team2.ToArray())
            {
                if (health == null ||
                    health.gameObject == null ||
                    !health.gameObject.scene.IsValid() ||
                    !health.transform.IsChildOf(
                        roomRoot.transform) ||
                    allowed.Contains(health))
                {
                    continue;
                }

                var enemy = health.gameObject;
                enemy.SetActive(false);
                Destroy(enemy);
                removed++;
            }

            if (removed > 0)
            {
                trace?.Invoke(
                    "boss lab enemy isolation removed " +
                    $"{removed} non-target Team2 entities; " +
                    $"allowed={allowed.Count}.");
            }
        }

        private void OnDestroy()
        {
            allowed.Clear();
            roomRoot = null;
            trace = null;
        }
    }

    internal sealed class BossNormalRoomCompletion : MonoBehaviour
    {
        private readonly List<Health> targets =
            new List<Health>();
        private GameObject roomRoot;
        private bool completed;

        internal void Initialize(
            GameObject root,
            IList<Health> healths)
        {
            roomRoot = root;
            targets.Clear();
            completed = false;

            if (healths != null)
            {
                foreach (var health in healths)
                {
                    if (health == null ||
                        targets.Contains(health))
                    {
                        continue;
                    }

                    targets.Add(health);
                    health.OnDie += OnHealthDie;
                }
            }
        }

        private void Update()
        {
            if (completed)
            {
                return;
            }

            targets.RemoveAll(
                health =>
                    health == null ||
                    health.HP <= 0f);
            if (targets.Count == 0)
            {
                CompleteRoom();
            }
        }

        private void OnHealthDie(
            GameObject attacker,
            Vector3 attackLocation,
            Health victim,
            Health.AttackTypes attackType,
            Health.AttackFlags attackFlags)
        {
            targets.Remove(victim);
            if (targets.Count == 0)
            {
                CompleteRoom();
            }
        }

        private void CompleteRoom()
        {
            if (completed)
            {
                return;
            }

            completed = true;
            RoomLockController.OpenAll();
            var generator = BiomeGenerator.Instance;
            if (generator != null &&
                generator.CurrentRoom != null &&
                (roomRoot == null ||
                 generator.CurrentRoom.GameObject == roomRoot))
            {
                generator.CurrentRoom.Completed = true;
            }

            Plugin.Log?.LogInfo(
                "[BOSS2.1] selected boss defeated; normal room opened.");
        }

        private void OnDestroy()
        {
            foreach (var health in targets)
            {
                if (health != null)
                {
                    health.OnDie -= OnHealthDie;
                }
            }

            targets.Clear();
        }
    }
}
