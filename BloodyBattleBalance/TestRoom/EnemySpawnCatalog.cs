using System.Collections.Generic;

namespace BloodyBattleBalance.TestRoom
{
    internal enum BarrierEyeVariant
    {
        Native,
        Dvd
    }

    internal sealed class EnemySpawnEntry
    {
        internal EnemySpawnEntry(string addressKey, string name)
        {
            AddressKey = addressKey;
            Name = name.Trim();
        }

        internal string AddressKey { get; }
        internal string Name { get; }
    }

    internal static class EnemySpawnCatalog
    {
        private static readonly Dictionary<int, EnemySpawnEntry> Entries =
            new Dictionary<int, EnemySpawnEntry>
            {
                { 1, new EnemySpawnEntry("b055069ec74c2a640ab1fda7602b5f99", "Enemy Barrier Eye") },
                { 2, new EnemySpawnEntry("fe71f34148487674b8b1a209da485b0d", "Enemy Barrier Eye Small") },
                { 3, new EnemySpawnEntry("0b0dabbb6686d49aa8d9d11bb6a583b6", "Enemy Forest Archer") },
                { 4, new EnemySpawnEntry("c566bf8a5dc274456918d81ee6bc72bf", "Enemy Forest Archer Tennis") },
                { 5, new EnemySpawnEntry("ee732f8f29a056f4e83bab6ec7fb13c2", "Enemy Forest Archer Triple Shot") },
                { 6, new EnemySpawnEntry("c0e4e03e162d44b80b5aaa7f6cf502d2", "Enemy Forest Brute") },
                { 7, new EnemySpawnEntry("d3c857fa62085e84091d8540ccf397b1", "Enemy Forest Medic Summoner") },
                { 8, new EnemySpawnEntry("47ac58a357fec4733aaae909880513a1", "Enemy Forest Scamp") },
                { 9, new EnemySpawnEntry("13b1893a8ed29450e90ab2c7e1435ca1", "Enemy Forest Scamp - Scout Spawn") },
                { 10, new EnemySpawnEntry("ebadba0ec637b44e0b25310eda9ee183", "Enemy Forest Scout") },
                { 11, new EnemySpawnEntry("483404ae48fc543fcb610819544e85bc", "Enemy Forest Summoner") },
                { 12, new EnemySpawnEntry("d8077aaa407824ce98a70d92f5753bc8", "Enemy Forest Swordsman") },
                { 13, new EnemySpawnEntry("028b1f39d9935c24b8f7eb83224e2374", "Enemy Forest Swordsman Two Hit") },
                { 14, new EnemySpawnEntry("6995ae9bf45e24d1d89b37e727012ad1", "Enemy Forest Wizard") },
                { 15, new EnemySpawnEntry("68fa40231fc892b44825727dde19773f", "Enemy Shadow Archer") },
                { 16, new EnemySpawnEntry("ac7711e8895566a419f4d330d5d89cbe", "Enemy Shadow Scamp") },
                { 17, new EnemySpawnEntry("5d4d09290ef1632488df486ae4954ffb", "Enemy Shadow Swordsman") },
                { 18, new EnemySpawnEntry("6d2276b83c54a4040b51e7a968956822", "Enemy Simple Guardian") },
                { 19, new EnemySpawnEntry("e63257ab69e54a44ba1478374267a1ba", "Enemy Simple Guardian Enforcer") },
                { 20, new EnemySpawnEntry("72dcd7d6ddc92584ebd62d4f35611786", "Enemy Simple Guardian Executioner") },
                { 21, new EnemySpawnEntry("766e13e6adaaa404380dff5ca8a38a98", "Enemy Skeleton Lamb Archer") },
                { 22, new EnemySpawnEntry("617c6d0ca5de67b4194c83779e22d57e", "Enemy Skeleton Lamb Swordsman") },
                { 23, new EnemySpawnEntry("c5e7dd08c60829844b711c863d4845e9", "Enemy Archer Bell") },
                { 24, new EnemySpawnEntry("24bf6693e4881e844b364e54e414d00d", "Enemy Archer Mutated") },
                { 25, new EnemySpawnEntry("f9498e85ab0ea784cb1313023f221765", "Enemy Bell Knight") },
                { 26, new EnemySpawnEntry("bef2ed6ec61c40f45b7dd06f1d2274ea", "Enemy Blood Waller") },
                { 27, new EnemySpawnEntry("4aa72eafc7b0b824a879ff5bd0e4d4ec", "Enemy Boomerang Hopper") },
                { 28, new EnemySpawnEntry("346c8af64d6ba4e4a867f03c02a6fd2d", "Enemy Bulb Lamb") },
                { 29, new EnemySpawnEntry("9302cf94daba4324ca490703ba440737", "Enemy Crossbow Wolf") },
                { 30, new EnemySpawnEntry("6b0d5a0b7d250b04994957f78e561912", "Enemy Dog Mage") },
                { 31, new EnemySpawnEntry("30c995e27740a8c42a95cf117c1e3989", "Enemy Fire Flesh Swarmer") },
                { 32, new EnemySpawnEntry("f0f2cba5087914becbea355b7a328d28", "Enemy Fire Flesh Swarmer Breeder") },
                { 33, new EnemySpawnEntry("07021dccfd776b7439d77eedce24eff0", "Enemy Fire Segmented Worm") },
                { 34, new EnemySpawnEntry("9493243422a7b497aaa13d13d4744449", "Enemy Hole") },
                { 35, new EnemySpawnEntry("8259cb64261423a42ada2de3c41a2ef5", "Enemy Jailer") },
                { 36, new EnemySpawnEntry("85f2a6bb7ec7f854a898707163630f58", "Enemy Kebab") },
                { 37, new EnemySpawnEntry("b075cfcf8769ce14d84eee935a356ed2", "Enemy Lamb Flesh") },
                { 38, new EnemySpawnEntry("d8ecb475e0931462498b4993cd131347", "Enemy Lava Hopper Big") },
                { 39, new EnemySpawnEntry("c2e9fae740ea549eb806725ffe6d3b5e", "Enemy Lava Ignitor") },
                { 40, new EnemySpawnEntry("a80546ec19e24f243a96d6d4ad2b0388", "Enemy Lava Snail") },
                { 41, new EnemySpawnEntry("81958f02a5d0de3478562f1459337e41", "Enemy Lava Snail Big") },
                { 42, new EnemySpawnEntry("de0e48550b1c9a44b9f67fdffb1bb991", "Enemy Necromancer") },
                { 43, new EnemySpawnEntry("2bf6e30ea79dc5c41bb77fac3a61d55f", "Enemy Oogler") },
                { 44, new EnemySpawnEntry("f1503da0c6c94024390a387f9f680d2e", "Enemy Pet Guardian") },
                { 45, new EnemySpawnEntry("6e7dd821b32391e409724f01d661fbbb", "Enemy Swordsman Bell") },
                { 46, new EnemySpawnEntry("c712f3df7c587b14fb622f39a9df6ecf", "Enemy Swordsman Mutated") },
                { 47, new EnemySpawnEntry("96acd1e904126f647a80ab2af49b748b", "Enemy Swordsman Wolf") },
                { 48, new EnemySpawnEntry("6be4bf000527c7341beffa3495bd85ac", "Trap Wolf Turret") },
                { 49, new EnemySpawnEntry("5ef1c38669c5885489173d80dba87e86", "Enemy Winter Burrow Dog") },
                { 50, new EnemySpawnEntry("2a665cdc789f3174e824d6c98197f67a", "Enemy Winter Charger Dog") },
                { 51, new EnemySpawnEntry("0b446540f56e52a4c985434b6394e0ef", "Enemy Winter Exploding Dog") },
                { 52, new EnemySpawnEntry("7f2819c19aa49d64db1f746d88a962c7", "Enemy Winter Icicle Slam") },
                { 53, new EnemySpawnEntry("b1f856bad41526440b6805d62d8c199e", "Enemy Winter Lightning Cross") },
                { 54, new EnemySpawnEntry("e59ba62578863de408965069c031b7b8", "Enemy Winter Lightning Tracker") },
                { 55, new EnemySpawnEntry("63b8ac9c9b1f843daab45ba68b8ba2b8", "Enemy Winter Pack Dog") },
                { 56, new EnemySpawnEntry("47aad7887d787ed46a1799a73e4e4fd2", "Enemy Winter Quad Lightning Summoner") },
                { 57, new EnemySpawnEntry("9b4c7cbafb099284da7a6d87c0312f66", "Enemy Winter Scout") },
                { 58, new EnemySpawnEntry("1aa7f0c8b375a1c469a696d0b9d95702", "Enemy Winter Wolf Guardian Axe") },
                { 59, new EnemySpawnEntry("ed9e5bc4280946a48a74b72c709f47b7", "Enemy Winter Wolf Guardian Staff") },
                { 60, new EnemySpawnEntry("aeaa9ac7bbd8c4b4d9b33863055fd2ac", "Enemy Winter Wolf Guardian Sword") },
                { 61, new EnemySpawnEntry("177e9c3993fd77a40ad92e3d9bd1fe73", "Enemy Woodman") },
                { 62, new EnemySpawnEntry("7dcf45a3ae7c0894c80f313882aae83e", "Enemy Woodman Big") },
                { 63, new EnemySpawnEntry("4d3dd14b9706744a598560d205293075", "Enemy Forest Burrowing Spiker Worm") },
                { 64, new EnemySpawnEntry("8c7b00f74009f4214b15fef408c9dcd8", "Enemy Forest Burrowing Worm") },
                { 65, new EnemySpawnEntry("1e0c7395c2afd204896e220c1de4b2fa", "Enemy Forest Burrowing Worm Chaser") },
                { 66, new EnemySpawnEntry("8341f8a4e73274e129da3997b5a7c3de", "Enemy Forest Chaser Worm") },
                { 67, new EnemySpawnEntry("7c90afa23fe964502ae8798b66464828", "Enemy Forest Chaser Worm Big") },
                { 68, new EnemySpawnEntry("f43e4c46743ab4d6db23de45f7cabf60", "Enemy Forest Flying Worm") },
                { 69, new EnemySpawnEntry("86588f5aa223b4663ae443ca97af1d17", "Enemy Forest Patrol Worm") },
                { 70, new EnemySpawnEntry("eb26325c4f4eb45a0b90cfbff4561d82", "Enemy Forest Turret") },
                { 71, new EnemySpawnEntry("48a5ae15e66ec4a02884179317f987ac", "Enemy Forest Turret Area Attack") },
                { 72, new EnemySpawnEntry("b41ff5630be114d49b7a175b1e7d8799", "Enemy Forest Chasing") },
                { 73, new EnemySpawnEntry("89b1fbe33f08b4dc6946ff051c4ca1e5", "Enemy Forest Flying Hopper") },
                { 74, new EnemySpawnEntry("9c1ce2187d1664f58b2097ef0241b135", "Enemy Forest Hopper") },
                { 75, new EnemySpawnEntry("56826659d81712c43af7c3a57f685e15", "Enemy Forest Hopper AOE") },
                { 76, new EnemySpawnEntry("0d2e8e454685d49eabf867d14873281f", "Enemy Forest Hopper Big") },
                { 77, new EnemySpawnEntry("3a6ccf87f0e93024abaaf613d6390651", "Enemy Forest Hopper Big Target") },
                { 78, new EnemySpawnEntry("e4bc38bcf93bfea419c6d79f50a2002d", "Enemy Forest Hopper Burp") },
                { 79, new EnemySpawnEntry("2ec0cc8e260cf9a488d40fd58806235b", "Enemy Forest Hopper Poison") },
                { 80, new EnemySpawnEntry("5908faedcdc9e42d698d1de84d19e212", "Enemy Forest Mortar Hopper") },
                { 81, new EnemySpawnEntry("97259fc37f581f94dba8be149bfba116", "Enemy Forest Turret - Changing Direction") },
                { 82, new EnemySpawnEntry("5155d7a3ab3d1c3499319cb9f9901d98", "Enemy Forest Turret -Forced Direction") },
                { 83, new EnemySpawnEntry("2b11a445229cd2843a1a364908f82788", "Enemy Forest Burrowing Spiker Worm Variant") },
                { 84, new EnemySpawnEntry("b6be01f32253c5d4284c5156a9f47535", "Enemy Forest Charger") },
                { 85, new EnemySpawnEntry("d86f2679e7cf24493a62d5a336cd92fc", "Enemy Forest Exploding Charger") },
                { 86, new EnemySpawnEntry("58673dc0464a64b188493556fa8e1a61", "Enemy Forest Jelly Spawner") },
                { 87, new EnemySpawnEntry("98ece1dc68cf554439c86d0266d77c63", "Enemy Forest Jelly Spawner Explosive") },
                { 88, new EnemySpawnEntry("5585ed755c6d642c2b028c56c86a0dc8", "Enemy Forest Jellyfish Exploder") },
                { 89, new EnemySpawnEntry("baa8e68fc6e374399a374bd5e4499cec", "Enemy Forest Jellyfish Exploder Baby") },
                { 90, new EnemySpawnEntry("a6107eeab438246c587b2757bb611651", "Enemy Forest Jellyfish Exploder Big") },
                { 91, new EnemySpawnEntry("2089737f8b2934521ba885c83c8b0cef", "Enemy Forest Jellyfish Spiker") },
                { 92, new EnemySpawnEntry("95dad1088818342f99a7c0a196317e09", "Enemy Forest Jellyfish Spiker Big") },
                { 93, new EnemySpawnEntry("a0aed5bc5f72fc24081abe641334ef9f", "Enemy Forest Jellyfish Spiker Variant") },
                { 94, new EnemySpawnEntry("19948de4d578fee45a381d99751a0267", "Enemy Forest Patrol Worm Variant") },
                { 95, new EnemySpawnEntry("9101330c86c834de098ea6240c112ed6", "Enemy Forest Scuttle Ringshot Turret") },
                { 96, new EnemySpawnEntry("cecc53cc5f9c84bf6a9811ad09b04905", "Enemy Forest Scuttle Turret") },
                { 97, new EnemySpawnEntry("02ed443c0ce52485a970d053bfcbd298", "Enemy Dash Spider Big") },
                { 98, new EnemySpawnEntry("03e02ff75816b874f9ab23619eb96cfb", "Enemy Dash Spider Medium") },
                { 99, new EnemySpawnEntry("e740eaac560ef7d4d860871a2a913cd1", "Enemy Dash Spider Small") },
                { 100, new EnemySpawnEntry("c6e791362774af745a149a8e8ada9ec3", "Enemy Forest Millipede") },
                { 101, new EnemySpawnEntry("9f2ada59f76258643b202aceb2a17297", "Enemy Jump Spider Big") },
                { 102, new EnemySpawnEntry("bc393b14ea1d3ec4fa650ebfa6fdddfa", "Enemy Jump Spider Medium") },
                { 103, new EnemySpawnEntry("20c54c1a21841d749b6c32e5eb7ad25d", "Enemy Jump Spider Small") },
                { 104, new EnemySpawnEntry("67e3c8fa4185d894ba93a3fd2fc55b4c", "Enemy Scorpion Shooter Big") },
                { 105, new EnemySpawnEntry("dc1511ad0d720c34a8859040a3d1b023", "Enemy Scorpion Shooter Medium") },
                { 106, new EnemySpawnEntry("823b02965ac5918468944bb964ea382b", "Enemy Scorpion Shooter Medium Variant") },
                { 107, new EnemySpawnEntry("7bc19309acda52f45bc1c25041fda3ce", "Enemy Spider Poison Mortar") },
                { 108, new EnemySpawnEntry("320b2868f394b224595d14795838efd4", "Enemy Dash Spider Big Variant") },
                { 109, new EnemySpawnEntry("7e6d955d34e74fe4ebcdb8f2d9432ba0", "Enemy Dead Lamb") },
                { 110, new EnemySpawnEntry("83e7c03f75840a442b59bb0af900c55d", "Enemy Forest Jellyfish Exploder Big Variant") },
                { 111, new EnemySpawnEntry("199c61a93587df247a06a79bbfe5aa5d", "Enemy Forest Zombie Variant") }
            };

        internal static EnemySpawnEntry BarrierTrio { get; } =
            new EnemySpawnEntry(
                "f37b0ceb131ea4654ace86d74016df08",
                "Barrier Eye Trio (with Forest Scamps)");

        internal static EnemySpawnEntry DvdBarrierTrio { get; } =
            new EnemySpawnEntry(
                "f37b0ceb131ea4654ace86d74016df08",
                "DVD Barrier Eye Trio");

        internal static EnemySpawnEntry BarrierEyes { get; } =
            new EnemySpawnEntry(
                "f37b0ceb131ea4654ace86d74016df08",
                "Barrier Eye Trio");

        internal static int Count => Entries.Count;

        internal static bool TryGet(int index, out EnemySpawnEntry entry)
        {
            return Entries.TryGetValue(index, out entry);
        }
    }
}
