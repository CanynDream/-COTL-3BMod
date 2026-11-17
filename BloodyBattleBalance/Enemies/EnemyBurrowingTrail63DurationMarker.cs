using BloodyBattleBalance.GameModes;
using Spine.Unity;
using UnityEngine;

namespace BloodyBattleBalance.Enemies
{
    [DefaultExecutionOrder(1000)]
    internal sealed class EnemyBurrowingTrail63DurationMarker :
        MonoBehaviour
    {
        private const float ColliderStart = 0.8f;
        private const float ExtendedActiveDuration = 2f;
        private const float ExtendedAnimationTimeScale = 0.25f;

        private EnemyBurrowingTrail trail;
        private SkeletonAnimation spine;
        private Collider2D damageCollider;
        private float elapsed;
        private bool active;

        internal bool IsActive => active;

        internal void Activate()
        {
            trail = GetComponent<EnemyBurrowingTrail>();
            spine = GetComponentInChildren<SkeletonAnimation>(true);
            damageCollider = trail != null
                ? trail.DamageCollider
                : null;
            elapsed = 0f;
            active = true;

            if (damageCollider != null)
            {
                damageCollider.enabled = false;
            }
        }

        private void Update()
        {
            if (!active)
            {
                return;
            }

            if (!BloodyBattleDifficulty.IsEnabled)
            {
                Restore();
                active = false;
                return;
            }

            if (PlayerRelic.TimeFrozen)
            {
                if (spine != null)
                {
                    spine.timeScale = 0.0001f;
                }

                return;
            }

            elapsed += Time.deltaTime;
            if (spine != null)
            {
                spine.timeScale = ExtendedAnimationTimeScale;
            }

            if (damageCollider == null)
            {
                return;
            }

            damageCollider.enabled =
                elapsed >= ColliderStart &&
                elapsed <=
                    ColliderStart + ExtendedActiveDuration;
        }

        private void OnDisable()
        {
            Restore();
            active = false;
        }

        private void Restore()
        {
            if (spine != null)
            {
                spine.timeScale = 1f;
            }
        }
    }
}
