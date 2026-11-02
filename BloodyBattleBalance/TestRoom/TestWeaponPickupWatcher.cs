using UnityEngine;

namespace BloodyBattleBalance.TestRoom
{
    internal sealed class TestWeaponPickupWatcher : MonoBehaviour
    {
        internal TestRoomController Owner;
        internal Interaction_WeaponPickUp Interaction;
        internal EquipmentType WeaponType;

        private bool reported;

        private void LateUpdate()
        {
            if (reported || Owner == null || Interaction == null)
            {
                return;
            }

            if (Interaction.IconSpriteRenderer != null &&
                !Interaction.IconSpriteRenderer.enabled)
            {
                reported = true;
                Owner.OnWeaponPickupDetected(WeaponType);
            }
        }
    }
}
