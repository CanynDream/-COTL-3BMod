namespace BloodyBattleBalance.TestRoom
{
    internal enum BossNativeRouteKind
    {
        Scene,
        MiniBossRoom,
        SpecialRoom,
        LeaderRoom,
        Pending
    }

    internal enum BossNativeFidelity
    {
        NativeScene,
        NativeRoom,
        NativeConditioned,
        Unresolved
    }

    internal sealed class BossNativeRoute
    {
        internal BossNativeRoute(
            int commandIndex,
            BossNativeRouteKind kind,
            BossNativeFidelity fidelity,
            string sceneName,
            FollowerLocation location,
            int bossRoomX,
            int bossRoomY,
            string bossRoomPath,
            string pendingReason,
            int miniBossIndex = -1,
            string expectedRootName = "",
            string expectedClassName = "",
            bool layer2 = false,
            DungeonWorldMapIcon.NodeType dlcNodeType =
                DungeonWorldMapIcon.NodeType.Base)
        {
            CommandIndex = commandIndex;
            Kind = kind;
            Fidelity = fidelity;
            SceneName = sceneName;
            Location = location;
            BossRoomX = bossRoomX;
            BossRoomY = bossRoomY;
            BossRoomPath = bossRoomPath;
            PendingReason = pendingReason;
            MiniBossIndex = miniBossIndex;
            ExpectedRootName = expectedRootName;
            ExpectedClassName = expectedClassName;
            Layer2 = layer2;
            DlcNodeType = dlcNodeType;
        }

        internal int CommandIndex { get; private set; }

        internal string CommandText =>
            CommandIndex.ToString("D2");

        internal BossNativeRouteKind Kind { get; private set; }

        internal BossNativeFidelity Fidelity { get; private set; }

        internal string SceneName { get; private set; }

        internal FollowerLocation Location { get; private set; }

        internal int BossRoomX { get; private set; }

        internal int BossRoomY { get; private set; }

        internal string BossRoomPath { get; private set; }

        internal string PendingReason { get; private set; }

        internal int MiniBossIndex { get; private set; }

        internal string ExpectedRootName { get; private set; }

        internal string ExpectedClassName { get; private set; }

        internal bool Layer2 { get; private set; }

        internal DungeonWorldMapIcon.NodeType DlcNodeType
        {
            get;
            private set;
        }
    }

    internal static class BossNativeRouteCatalog
    {
        private const string PendingReason =
            "BOSS3.0 native encounter adapter is not implemented yet.";

        private static readonly int[] LegacyCommandIndexes =
        {
            1, 2, 3, 4, 5, 6, 7, 8, 9, 10,
            12, 18, 20, 21, 22, 23, 24, 25, 26, 27,
            28, 29, 30, 31, 32, 33, 34, 35, 36, 37,
            38, 39, 40, 41, 42, 43, 44, 45, 46, 47,
            48, 49, 50, 51, 52, 53, 54, 55, 56
        };

        private static readonly BossNativeRoute[] Routes =
            CreateRoutes();

        internal static int Count =>
            Routes.Length;

        internal static BossNativeRoute[] All =>
            Routes;

        internal static bool TryGet(
            int commandIndex,
            out BossNativeRoute route)
        {
            foreach (var candidate in Routes)
            {
                if (candidate.CommandIndex == commandIndex)
                {
                    route = candidate;
                    return true;
                }
            }

            route = null;
            return false;
        }

        private static BossNativeRoute[] CreateRoutes()
        {
            var routes = new BossNativeRoute[
                LegacyCommandIndexes.Length];
            for (var index = 0;
                 index < LegacyCommandIndexes.Length;
                 index++)
            {
                var legacyIndex =
                    LegacyCommandIndexes[index];
                var route = CreateLegacyRoute(
                    legacyIndex);
                routes[index] = ReindexRoute(
                    route,
                    index + 1);
            }

            return routes;
        }

        private static BossNativeRoute CreateLegacyRoute(
            int commandIndex)
        {
            var sceneName = GetNativeScene(commandIndex);
            if (sceneName != null)
            {
                return new BossNativeRoute(
                        commandIndex,
                        BossNativeRouteKind.Scene,
                        BossNativeFidelity.NativeScene,
                        sceneName,
                        GetNativeLocation(commandIndex),
                        GetNativeBossRoomX(commandIndex),
                        GetNativeBossRoomY(commandIndex),
                        GetNativeBossRoomPath(commandIndex),
                        string.Empty,
                        -1,
                        string.Empty,
                        GetNativeSceneBossClassName(commandIndex));
            }

            var miniBossRoute =
                GetMiniBossRoute(commandIndex);
            return
                miniBossRoute ??
                GetSpecialRoomRoute(commandIndex) ??
                new BossNativeRoute(
                        commandIndex,
                        BossNativeRouteKind.Pending,
                        BossNativeFidelity.Unresolved,
                        string.Empty,
                        FollowerLocation.None,
                        0,
                        0,
                        string.Empty,
                        PendingReason);
        }

        private static BossNativeRoute ReindexRoute(
            BossNativeRoute route,
            int commandIndex)
        {
            return new BossNativeRoute(
                commandIndex,
                route.Kind,
                route.Fidelity,
                route.SceneName,
                route.Location,
                route.BossRoomX,
                route.BossRoomY,
                route.BossRoomPath,
                route.PendingReason,
                route.MiniBossIndex,
                route.ExpectedRootName,
                route.ExpectedClassName,
                route.Layer2,
                route.DlcNodeType);
        }

        private static BossNativeRoute GetSpecialRoomRoute(
            int commandIndex)
        {
            switch (commandIndex)
            {
                case 25:
                    return new BossNativeRoute(
                        25,
                        BossNativeRouteKind.LeaderRoom,
                        BossNativeFidelity.NativeRoom,
                        "Dungeon6",
                        FollowerLocation.Dungeon1_6,
                        0,
                        0,
                        "Assets/_Rooms/Executioner Mini Boss Room.prefab",
                        string.Empty,
                        -1,
                        "Enemy Forest Brute Miniboss",
                        "EnemyBruteBoss",
                        false,
                        DungeonWorldMapIcon.NodeType.Dungeon6_Boss);
                case 36:
                    return new BossNativeRoute(
                        36,
                        BossNativeRouteKind.SpecialRoom,
                        BossNativeFidelity.NativeConditioned,
                        "Dungeon2",
                        FollowerLocation.Dungeon1_2,
                        0,
                        0,
                        "Assets/_Rooms/Dungeon 2 Story Room Leader 4.prefab",
                        string.Empty,
                        -1,
                        string.Empty,
                        "EnemyHopperAOE",
                        false,
                        DungeonWorldMapIcon.NodeType.Base);
                default:
                    return null;
            }
        }

        private static BossNativeRoute GetMiniBossRoute(
            int commandIndex)
        {
            var roomNumber = 0;
            var roomIndex = -1;
            var expectedRootName = string.Empty;
            var expectedClassName = string.Empty;
            var layer2 = false;
            var dlcNodeType =
                DungeonWorldMapIcon.NodeType.Base;

            switch (commandIndex)
            {
                case 8:
                    return CreateMiniBossRoute(
                        commandIndex,
                        5,
                        FollowerLocation.Dungeon1_5,
                        "Dungeon5",
                        0,
                        "Boss Dog 1",
                        "EnemyDogMiniboss",
                        false,
                        DungeonWorldMapIcon.NodeType.Dungeon5_MiniBoss);
                case 9:
                    return CreateMiniBossRoute(
                        commandIndex,
                        5,
                        FollowerLocation.Dungeon1_5,
                        "Dungeon5",
                        3,
                        "Boss Dog 4",
                        "WarriorTrioManager",
                        false,
                        DungeonWorldMapIcon.NodeType.Dungeon5_MiniBoss);
                case 10:
                    return CreateMiniBossRoute(
                        commandIndex,
                        6,
                        FollowerLocation.Dungeon1_6,
                        "Dungeon6",
                        0,
                        "Boss Rot 1",
                        "EnemyLambKing",
                        false,
                        DungeonWorldMapIcon.NodeType.Dungeon6_MiniBoss);
                case 12:
                    return CreateMiniBossRoute(
                        commandIndex,
                        6,
                        FollowerLocation.Dungeon1_6,
                        "Dungeon6",
                        2,
                        "Boss Rot 3",
                        "EnemyKingJailerMiniboss",
                        false,
                        DungeonWorldMapIcon.NodeType.Dungeon6_MiniBoss);
                case 18:
                    return CreateMiniBossRoute(
                        commandIndex,
                        5,
                        FollowerLocation.Dungeon1_5,
                        "Dungeon5",
                        1,
                        "Boss Dog 2",
                        "DooglerMageMiniBoss",
                        false,
                        DungeonWorldMapIcon.NodeType.Dungeon5_MiniBoss);
                case 20:
                    return CreateMiniBossRoute(
                        commandIndex,
                        6,
                        FollowerLocation.Dungeon1_6,
                        "Dungeon6",
                        3,
                        "Boss Rot 4",
                        "EnemySimpleGuardian",
                        false,
                        DungeonWorldMapIcon.NodeType.Dungeon6_MiniBoss);
                case 21:
                    return CreateMiniBossRoute(
                        commandIndex,
                        5,
                        FollowerLocation.Dungeon1_5,
                        "Dungeon5",
                        4,
                        "Boss Beholder 5",
                        "EnemyJellyBeholder",
                        false,
                        DungeonWorldMapIcon.NodeType.Dungeon5_MiniBoss);
                case 22:
                    return CreateMiniBossRoute(
                        commandIndex,
                        6,
                        FollowerLocation.Dungeon1_6,
                        "Dungeon6",
                        4,
                        "Boss Beholder 6",
                        "EnemyJellyBeholder",
                        false,
                        DungeonWorldMapIcon.NodeType.Dungeon6_MiniBoss);
                case 23:
                    return CreateMiniBossRoute(
                        commandIndex,
                        6,
                        FollowerLocation.Dungeon1_6,
                        "Dungeon6",
                        1,
                        "Boss Rot 2",
                        "EnemyHole",
                        false,
                        DungeonWorldMapIcon.NodeType.Dungeon6_MiniBoss);
                case 24:
                    return CreateMiniBossRoute(
                        commandIndex,
                        5,
                        FollowerLocation.Dungeon1_5,
                        "Dungeon5",
                        2,
                        "Boss Dog 3",
                        "EnemyLightningMiniboss",
                        false,
                        DungeonWorldMapIcon.NodeType.Dungeon5_MiniBoss);
            }

            var mapping = GetDungeonMiniBossMapping(
                commandIndex);
            if (mapping == null)
            {
                return null;
            }

            roomNumber = mapping[0];
            roomIndex = mapping[1];
            layer2 = IsLayer2Command(commandIndex);
            expectedRootName = GetDungeonMiniBossRootName(
                roomNumber,
                roomIndex);
            expectedClassName = GetDungeonMiniBossClassName(
                commandIndex);
            if (string.IsNullOrEmpty(expectedClassName))
            {
                return null;
            }

            return CreateMiniBossRoute(
                commandIndex,
                roomNumber,
                GetDungeonLocation(roomNumber),
                "Dungeon" + roomNumber,
                roomIndex,
                expectedRootName,
                expectedClassName,
                layer2,
                dlcNodeType);
        }

        private static BossNativeRoute CreateMiniBossRoute(
            int commandIndex,
            int dungeonNumber,
            FollowerLocation location,
            string sceneName,
            int miniBossIndex,
            string expectedRootName,
            string expectedClassName,
            bool layer2,
            DungeonWorldMapIcon.NodeType dlcNodeType)
        {
            var suffix =
                layer2
                    ? "_P2"
                    : string.Empty;
            return new BossNativeRoute(
                commandIndex,
                BossNativeRouteKind.MiniBossRoom,
                BossNativeFidelity.NativeRoom,
                sceneName,
                location,
                0,
                0,
                $"Assets/_Rooms/MiniBoss Room Dungeon " +
                $"{dungeonNumber}{suffix}.prefab",
                string.Empty,
                miniBossIndex,
                expectedRootName,
                expectedClassName,
                layer2,
                dlcNodeType);
        }

        private static int[] GetDungeonMiniBossMapping(
            int commandIndex)
        {
            switch (commandIndex)
            {
                case 26:
                case 27:
                    return new[] { 1, 2 };
                case 28:
                case 29:
                    return new[] { 1, 1 };
                case 30:
                case 31:
                    return new[] { 1, 0 };
                case 32:
                case 33:
                    return new[] { 1, 3 };
                case 34:
                case 35:
                    return new[] { 2, 1 };
                case 37:
                case 38:
                    return new[] { 2, 0 };
                case 40:
                case 41:
                    return new[] { 2, 2 };
                case 42:
                case 43:
                    return new[] { 2, 3 };
                case 44:
                case 45:
                    return new[] { 3, 1 };
                case 46:
                case 47:
                    return new[] { 3, 2 };
                case 48:
                case 49:
                    return new[] { 3, 0 };
                case 50:
                case 51:
                    return new[] { 3, 3 };
                case 52:
                    return new[] { 4, 0 };
                case 53:
                    return new[] { 4, 1 };
                case 54:
                    return new[] { 4, 1 };
                case 55:
                    return new[] { 4, 2 };
                case 56:
                    return new[] { 4, 3 };
                default:
                    return null;
            }
        }

        private static string GetDungeonMiniBossRootName(
            int dungeonNumber,
            int roomIndex)
        {
            var names = new[]
            {
                new[]
                {
                    "Boss Mama Worm",
                    "Boss Mama Maggot",
                    "Boss Burrow Worm",
                    "Boss Beholder 1"
                },
                new[]
                {
                    "Boss Egg Hopper",
                    "Boss Flying Burp Frog",
                    "Boss Mortar Hopper",
                    "Boss Beholder 2"
                },
                new[]
                {
                    "Boss Spiker",
                    "Boss Charger",
                    "Boss Scuttle Turret",
                    "Boss Beholder 3"
                },
                new[]
                {
                    "Boss Spider Jump",
                    "Boss Millipede Poisoner",
                    "Boss Scorpion",
                    "Boss Beholder 4"
                }
            };
            return dungeonNumber >= 1 &&
                   dungeonNumber <= names.Length &&
                   roomIndex >= 0 &&
                   roomIndex < names[dungeonNumber - 1].Length
                ? names[dungeonNumber - 1][roomIndex]
                : string.Empty;
        }

        private static string GetDungeonMiniBossClassName(
            int commandIndex)
        {
            switch (commandIndex)
            {
                case 26:
                    return "EnemyWormTurret";
                case 27:
                    return "EnemyJuicedBurrowingMiniBoss";
                case 28:
                    return "EnemyMaggotMiniBoss";
                case 29:
                    return "EnemyJuicedMaggotMiniBoss";
                case 30:
                    return "EnemySpawningEnemies";
                case 31:
                    return "EnemyJuicedWormMiniboss";
                case 32:
                case 33:
                    return "EnemyJellyBeholder";
                case 34:
                case 35:
                    return "EnemyBatBurp";
                case 37:
                case 38:
                    return "EnemyHopperAOE";
                case 40:
                    return "EnemyHopperMortarMiniboss";
                case 41:
                    return "EnemyJuicedMortarHopperMiniboss";
                case 42:
                case 43:
                    return "EnemyJellyBeholder";
                case 44:
                case 45:
                    return "EnemyJellySpawner";
                case 46:
                case 47:
                    return "EnemyScuttleTurret";
                case 48:
                case 49:
                    return "EnemyJellySpikerMiniBoss";
                case 50:
                case 51:
                    return "EnemyJellyBeholder";
                case 52:
                    return "EnemySpiderJumpMiniboss";
                case 53:
                    return "EnemyMillipedePoisonerMiniboss";
                case 54:
                    return "EnemyMillipedeSplitterMiniboss";
                case 55:
                    return "EnemySpiderShooterMiniboss";
                case 56:
                    return "EnemyJellyBeholder";
                default:
                    return string.Empty;
            }
        }

        private static bool IsLayer2Command(
            int commandIndex)
        {
            switch (commandIndex)
            {
                case 27:
                case 29:
                case 31:
                case 33:
                case 35:
                case 38:
                case 41:
                case 43:
                case 45:
                case 47:
                case 49:
                case 51:
                case 54:
                    return true;
                default:
                    return false;
            }
        }

        private static FollowerLocation GetDungeonLocation(
            int dungeonNumber)
        {
            switch (dungeonNumber)
            {
                case 1:
                    return FollowerLocation.Dungeon1_1;
                case 2:
                    return FollowerLocation.Dungeon1_2;
                case 3:
                    return FollowerLocation.Dungeon1_3;
                case 4:
                    return FollowerLocation.Dungeon1_4;
                case 5:
                    return FollowerLocation.Dungeon1_5;
                case 6:
                    return FollowerLocation.Dungeon1_6;
                default:
                    return FollowerLocation.None;
            }
        }

        private static string GetNativeScene(
            int commandIndex)
        {
            switch (commandIndex)
            {
                case 1:
                    return "Dungeon Boss 1";
                case 2:
                    return "Dungeon Boss 2";
                case 3:
                    return "Dungeon Boss 3";
                case 4:
                    return "Dungeon Boss 4";
                case 5:
                    return "Dungeon Boss Wolf";
                case 6:
                    return "Dungeon Boss Yngya";
                case 7:
                    return "Dungeon Boss 5";
                case 39:
                    return "Dungeon Boss 2";
                default:
                    return null;
            }
        }

        private static FollowerLocation GetNativeLocation(
            int commandIndex)
        {
            switch (commandIndex)
            {
                case 1:
                    return FollowerLocation.Boss_1;
                case 2:
                    return FollowerLocation.Boss_2;
                case 3:
                    return FollowerLocation.Boss_3;
                case 4:
                    return FollowerLocation.Boss_4;
                case 5:
                    return FollowerLocation.Boss_Wolf;
                case 6:
                    return FollowerLocation.Boss_Yngya;
                case 7:
                    return FollowerLocation.Boss_5;
                case 39:
                    return FollowerLocation.Boss_2;
                default:
                    return FollowerLocation.None;
            }
        }

        private static string GetNativeBossRoomPath(
            int commandIndex)
        {
            switch (commandIndex)
            {
                case 1:
                    // The shipped Dungeon Boss 1 scene serializes its northern
                    // room as the DLC Executioner room.
                    return "Assets/_Rooms/Boss Room Dungeon 1_1.prefab";
                case 2:
                    return "Assets/_Rooms/Boss Room Dungeon 1_2.prefab";
                case 3:
                    return "Assets/_Rooms/Boss Room Dungeon 1_3.prefab";
                case 4:
                    return "Assets/_Rooms/Boss Room Dungeon 1_4.prefab";
                case 5:
                    return "Assets/_Rooms/Boss Room Wolf.prefab";
                case 6:
                    return "Assets/_Rooms/Boss Room Yngya.prefab";
                case 7:
                    return "Assets/_Rooms/Boss Room Dungeon 1_6.prefab";
                case 39:
                    return "Assets/_Rooms/Boss Room Dungeon 1_2.prefab";
                default:
                    return string.Empty;
            }
        }

        private static string GetNativeSceneBossClassName(
            int commandIndex)
        {
            switch (commandIndex)
            {
                case 39:
                    return "EnemyHopperMortarMiniboss";
                default:
                    return string.Empty;
            }
        }

        private static int GetNativeBossRoomX(
            int commandIndex)
        {
            switch (commandIndex)
            {
                case 1:
                case 2:
                case 3:
                case 4:
                case 5:
                case 6:
                case 7:
                case 39:
                    return 0;
                default:
                    return 0;
            }
        }

        private static int GetNativeBossRoomY(
            int commandIndex)
        {
            switch (commandIndex)
            {
                case 1:
                case 2:
                case 3:
                case 4:
                case 5:
                case 39:
                    return 1;
                case 6:
                case 7:
                    return 0;
                default:
                    return 0;
            }
        }
    }
}
