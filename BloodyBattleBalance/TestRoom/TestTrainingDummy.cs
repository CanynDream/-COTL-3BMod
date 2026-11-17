using System.Globalization;
using UnityEngine;

namespace BloodyBattleBalance.TestRoom
{
    internal sealed class TestTrainingDummy : MonoBehaviour
    {
        private const float PopupGroupWindow = 0.2f;
        private const float PopupHorizontalSpacing = 1.2f;
        private const float PopupVerticalOffset = 2.2f;

        private Health health;
        private Health.HealthEvent damageHandler;
        private float lastPopupTime;
        private int popupSequence;

        internal void Initialize(Health target)
        {
            health = target;
            damageHandler = OnDamaged;
            health.OnDamaged += damageHandler;
            RestoreHealth();
        }

        internal void RestoreHealth()
        {
            if (health == null)
            {
                return;
            }

            health.HP = health.totalHP;
        }

        private void LateUpdate()
        {
            RestoreHealth();
        }

        private void OnDestroy()
        {
            if (health != null && damageHandler != null)
            {
                health.OnDamaged -= damageHandler;
            }

            health = null;
            damageHandler = null;
        }

        private void OnDamaged(
            GameObject attacker,
            Vector3 attackLocation,
            float damage,
            Health.AttackTypes attackType,
            Health.AttackFlags attackFlags)
        {
            RestoreHealth();
            ShowDamagePopup(damage, attackType, attackFlags);
            var attackerPlayer = attacker != null
                ? attacker.GetComponentInParent<PlayerFarming>()
                : PlayerFarming.Instance;
            if (attackerPlayer == null)
            {
                attackerPlayer = PlayerFarming.Instance;
            }
            var weapon = attackerPlayer != null
                ? attackerPlayer.currentWeapon.ToString()
                : "Unknown";
            var attackDistance = attackerPlayer != null
                ? Vector2.Distance(
                    attackerPlayer.transform.position,
                    transform.position)
                : -1f;

            Plugin.DebugLog(
                $"3BMod training-dummy hit: weapon={weapon}, " +
                $"damage={damage:F2}, attack={attackType}, flags={attackFlags}, " +
                $"playerDistance={attackDistance:F2}.");
        }

        private void ShowDamagePopup(
            float damage,
            Health.AttackTypes attackType,
            Health.AttackFlags attackFlags)
        {
            if (Time.time - lastPopupTime > PopupGroupWindow)
            {
                popupSequence = 0;
            }

            var lane = popupSequence % 5;
            var row = (popupSequence / 5) % 3;
            popupSequence++;
            lastPopupTime = Time.time;

            var horizontalOffset =
                (lane - 2) * PopupHorizontalSpacing;
            var verticalOffset =
                PopupVerticalOffset + row * PopupHorizontalSpacing;
            var isCritical =
                (attackFlags & Health.AttackFlags.Crit) != 0;
            var text = damage.ToString("0.##", CultureInfo.InvariantCulture);
            if (isCritical)
            {
                text += "!";
            }

            UITextPopUp.Create(
                $"-{text}",
                GetDamageColor(attackType, attackFlags, isCritical),
                gameObject,
                new Vector3(horizontalOffset, verticalOffset, 0f));
        }

        private static Color GetDamageColor(
            Health.AttackTypes attackType,
            Health.AttackFlags attackFlags,
            bool isCritical)
        {
            if (isCritical)
            {
                return new Color(1f, 0.3f, 0.2f);
            }

            if ((attackFlags & Health.AttackFlags.Penetration) != 0)
            {
                return new Color(0.35f, 0.9f, 1f);
            }

            if (attackType == Health.AttackTypes.Heavy)
            {
                return new Color(1f, 0.7f, 0.2f);
            }

            return Color.white;
        }
    }
}
