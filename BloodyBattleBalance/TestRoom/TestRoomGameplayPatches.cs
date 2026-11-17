using UnityEngine;

namespace BloodyBattleBalance.TestRoom
{
    internal static class TestRoomGameplaySetup
    {
        internal static void UnlockHeavyAttackForTestData(DataManager testData)
        {
            if (testData == null ||
                testData.UnlockedUpgrades.Contains(
                    UpgradeSystem.Type.PUpgrade_HeavyAttacks))
            {
                return;
            }

            // Keep the native PlayerWeapon heavy-attack path intact. The arena
            // supplies this progression flag through its disposable test data,
            // rather than overriding UpgradeSystem.GetUnlocked at query time.
            testData.UnlockedUpgrades.Add(
                UpgradeSystem.Type.PUpgrade_HeavyAttacks);

            Plugin.DebugLog(
                "3BMod enabled native heavy attacks in disposable test data.");
        }
    }
}
