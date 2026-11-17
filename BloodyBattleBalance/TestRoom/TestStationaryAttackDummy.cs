using HarmonyLib;
using UnityEngine;

namespace BloodyBattleBalance.TestRoom
{
    internal sealed class TestStationaryAttackDummy : MonoBehaviour
    {
        private static readonly AccessTools.FieldRef<
            EnemySimpleGuardian,
            float> GlobalAttackDelay =
                AccessTools.FieldRefAccess<EnemySimpleGuardian, float>(
                    "GlobalAttackDelay");

        private EnemySimpleGuardian guardian;
        private Rigidbody2D[] bodies;
        private Vector3 lockedLocalPosition;
        private float originalMaxSpeed;
        private float originalSpeedMultiplier;
        private float originalGlobalAttackDelay;
        private bool originalCanDoRingShot;
        private bool originalCanDoBoomerangShot;
        private bool originalCanDoPatternShot;
        private bool movementEnabled;
        private bool attackEnabled;

        internal bool MovementEnabled => movementEnabled;
        internal bool AttackEnabled => attackEnabled;

        internal void Initialize(EnemySimpleGuardian target)
        {
            guardian = target;
            lockedLocalPosition = transform.localPosition;
            bodies = GetComponentsInChildren<Rigidbody2D>(true);

            originalMaxSpeed = guardian.maxSpeed;
            originalSpeedMultiplier = guardian.SpeedMultiplier;
            originalGlobalAttackDelay = GlobalAttackDelay(guardian);
            originalCanDoRingShot = guardian.CanDoRingShot;
            originalCanDoBoomerangShot = guardian.CanDoBoomerangShot;
            originalCanDoPatternShot = guardian.CanDoPatternShot;
            guardian.isImmuneToKnockback = true;

            movementEnabled = false;
            attackEnabled = false;
            SetAttackEnabled(false);
        }

        internal void SetMovementEnabled(bool enabled)
        {
            if (guardian == null)
            {
                movementEnabled = false;
                return;
            }

            movementEnabled = enabled;
            ApplyState();
            Plugin.DebugLog(
                $"3BMod melee training dummy movement toggle: " +
                $"enabled={movementEnabled}, attackEnabled={attackEnabled}, " +
                $"maxSpeed={guardian.maxSpeed:F2}, " +
                $"usePathing={guardian.UsePathing}, " +
                $"position={transform.position}.");
        }

        internal void SetAttackEnabled(bool enabled)
        {
            if (guardian == null)
            {
                attackEnabled = false;
                return;
            }

            attackEnabled = enabled;
            ApplyState();
            Plugin.DebugLog(
                $"3BMod melee training dummy attack toggle: " +
                $"enabled={attackEnabled}, movementEnabled={movementEnabled}, " +
                $"maxSpeed={guardian.maxSpeed:F2}, " +
                $"usePathing={guardian.UsePathing}, " +
                $"position={transform.position}.");
        }

        private void LateUpdate()
        {
            if (!movementEnabled)
            {
                LockPosition();
            }
        }

        private void ApplyState()
        {
            if (guardian == null)
            {
                return;
            }

            ConfigureGuardian();
            StopNativeMotion();
            if (guardian.enabled)
            {
                guardian.StopAllCoroutines();
            }

            // Restart through one native OnDisable/OnEnable cycle. This cleanly
            // cancels a half-finished attack and re-enters WaitForTarget.
            guardian.enabled = false;
            if (movementEnabled || attackEnabled)
            {
                guardian.enabled = true;
            }

            ConfigureGuardian();
            ConfigureBodies();
            if (!movementEnabled)
            {
                LockPosition();
            }
        }

        private void ConfigureGuardian()
        {
            guardian.SeperateObject = movementEnabled;
            guardian.UsePathing = movementEnabled;
            guardian.maxSpeed =
                movementEnabled ? originalMaxSpeed : 0f;
            guardian.SpeedMultiplier =
                movementEnabled ? originalSpeedMultiplier : 0f;

            GlobalAttackDelay(guardian) = attackEnabled
                ? originalGlobalAttackDelay
                : float.MaxValue;
            guardian.CanDoRingShot =
                attackEnabled && originalCanDoRingShot;
            guardian.CanDoBoomerangShot =
                attackEnabled && originalCanDoBoomerangShot;
            guardian.CanDoPatternShot =
                attackEnabled && originalCanDoPatternShot;

            if (!attackEnabled &&
                guardian.damageColliderEvents != null)
            {
                guardian.damageColliderEvents.SetActive(false);
            }
        }

        private void ConfigureBodies()
        {
            if (bodies == null)
            {
                return;
            }

            foreach (var body in bodies)
            {
                if (body == null)
                {
                    continue;
                }

                body.velocity = Vector2.zero;
                body.angularVelocity = 0f;
                body.gravityScale = 0f;
                body.constraints = movementEnabled
                    ? RigidbodyConstraints2D.FreezeRotation
                    : RigidbodyConstraints2D.FreezeAll;
            }
        }

        private void StopNativeMotion()
        {
            guardian.ClearPaths();
            guardian.speed = 0f;
            guardian.moveVX = 0f;
            guardian.moveVY = 0f;
            guardian.vx = 0f;
            guardian.vy = 0f;
            guardian.state.CURRENT_STATE = StateMachine.State.Idle;
            guardian.state.Timer = 0f;

            foreach (var body in bodies)
            {
                if (body != null)
                {
                    body.velocity = Vector2.zero;
                    body.angularVelocity = 0f;
                }
            }
        }

        private void LockPosition()
        {
            transform.localPosition = lockedLocalPosition;
            if (bodies == null)
            {
                return;
            }

            foreach (var body in bodies)
            {
                if (body == null)
                {
                    continue;
                }

                body.velocity = Vector2.zero;
                body.angularVelocity = 0f;
                body.constraints = RigidbodyConstraints2D.FreezeAll;
            }
        }

        private void OnDestroy()
        {
            guardian = null;
            bodies = null;
        }
    }
}
