using System.Collections.Generic;
#if false
// 3BAI2.1 legacy combat behavior. Kept disabled for reference.
using UnityEngine;

namespace BloodyBattleBalance.TestRoom
{
    internal enum AiBehaviorStatus
    {
        Failure,
        Success
    }

    internal abstract class AiBehaviorNode
    {
        internal abstract AiBehaviorStatus Tick();
    }

    internal sealed class AiBehaviorSelector : AiBehaviorNode
    {
        private readonly AiBehaviorNode[] children;

        internal AiBehaviorSelector(params AiBehaviorNode[] children)
        {
            this.children = children;
        }

        internal override AiBehaviorStatus Tick()
        {
            foreach (var child in children)
            {
                if (child.Tick() == AiBehaviorStatus.Success)
                {
                    return AiBehaviorStatus.Success;
                }
            }

            return AiBehaviorStatus.Failure;
        }
    }

    internal sealed class AiBehaviorSequence : AiBehaviorNode
    {
        private readonly AiBehaviorNode[] children;

        internal AiBehaviorSequence(params AiBehaviorNode[] children)
        {
            this.children = children;
        }

        internal override AiBehaviorStatus Tick()
        {
            foreach (var child in children)
            {
                if (child.Tick() == AiBehaviorStatus.Failure)
                {
                    return AiBehaviorStatus.Failure;
                }
            }

            return AiBehaviorStatus.Success;
        }
    }

    internal sealed class AiBehaviorCondition : AiBehaviorNode
    {
        private readonly System.Func<bool> condition;

        internal AiBehaviorCondition(System.Func<bool> condition)
        {
            this.condition = condition;
        }

        internal override AiBehaviorStatus Tick()
        {
            return condition()
                ? AiBehaviorStatus.Success
                : AiBehaviorStatus.Failure;
        }
    }

    internal sealed class AiBehaviorAction : AiBehaviorNode
    {
        private readonly System.Func<AiBehaviorStatus> action;

        internal AiBehaviorAction(System.Func<AiBehaviorStatus> action)
        {
            this.action = action;
        }

        internal override AiBehaviorStatus Tick()
        {
            return action();
        }
    }

    internal sealed class TestRoomAiGoatBehaviorTree
    {
        private const float TargetScanInterval = 0.20f;
        private const float HazardScanInterval = 0.05f;
        private const float AttackRange = 1.65f;
        private const float ProjectileScanRadius = 10f;
        private const float ProjectileDangerRadius = 1.45f;
        private const float ProjectileDangerSeconds = 0.22f;
        private const int ProjectileEscapeDirections = 16;
        private const float ProjectileRollDuration = 0.35f;
        private const float MeleeDangerRadius = 3.0f;
        private const float TargetStickinessDistance = 1.5f;
        private const float ColliderSafetyMargin = 0.45f;
        private const float WarningSafetyMargin = 0.55f;
        private const float SurfaceSafetyMargin = 0.20f;
        private const float WarningImpactDistance = 2.5f;
        private const float TennisBallDangerRadius = 4.0f;
        private const float DodgeCooldownSeconds = 0.30f;

        private readonly TestRoomAiGoatController owner;
        private readonly AiBehaviorNode root;
        private readonly Dictionary<Health, EnemyProbe>
            enemyProbeByHealth =
                new Dictionary<Health, EnemyProbe>();
        private readonly List<EnemyProbe> enemyProbes =
            new List<EnemyProbe>();
        private readonly List<Health> staleProbeKeys =
            new List<Health>();
        private readonly HashSet<string> loggedActions =
            new HashSet<string>();

        private Health target;
        private float nextTargetScanAt;
        private float nextHazardScanAt;
        private float nextProbePruneAt;
        private float nextDodgeAt;
        private string lastLoggedAction;
        private string pendingDodgeAction = "躲危险";
        private int loggedTargetChanges;

        internal string CurrentAction { get; private set; } = "待命";

        internal TestRoomAiGoatBehaviorTree(
            TestRoomAiGoatController controller)
        {
            owner = controller;
            root = new AiBehaviorSelector(
                new AiBehaviorSequence(
                    new AiBehaviorCondition(TryBeginHazardDodge),
                    new AiBehaviorAction(ExecuteDodge)),
                new AiBehaviorSequence(
                    new AiBehaviorCondition(
                        () => owner.IsDodgePending),
                    new AiBehaviorAction(ExecuteWaitForDodge)),
                new AiBehaviorSequence(
                    new AiBehaviorCondition(
                        () => owner.ShouldCancelNormalAttackRecovery),
                    new AiBehaviorAction(ExecuteComboRoll)),
                new AiBehaviorSequence(
                    new AiBehaviorCondition(TryAcquireCombatTarget),
                    new AiBehaviorSelector(
                        new AiBehaviorSequence(
                            new AiBehaviorCondition(IsTargetInAttackRange),
                            new AiBehaviorAction(ExecuteAttack)),
                        new AiBehaviorAction(ExecuteApproach))),
                new AiBehaviorAction(ExecuteIdle));
        }

        internal void Tick()
        {
            root.Tick();
        }

        private bool TryBeginHazardDodge()
        {
            if (Time.unscaledTime < nextHazardScanAt ||
                Time.time < nextDodgeAt ||
                !owner.CanRequestDodge())
            {
                return false;
            }

            nextHazardScanAt =
                Time.unscaledTime + HazardScanInterval;

            var goatPosition =
                (Vector2)owner.Goat.transform.position;
            Vector2 dodgeDirection;
            if (TryGetWarningCircleDanger(
                    goatPosition,
                    out dodgeDirection))
            {
                pendingDodgeAction = "躲预警圈";
            }
            else if (TryGetPoisonDanger(
                         goatPosition,
                         out dodgeDirection))
            {
                pendingDodgeAction = "躲毒区";
            }
            else if (TryGetLavaDanger(
                         goatPosition,
                         out dodgeDirection))
            {
                pendingDodgeAction = "躲火区";
            }
            else if (TryGetTriggerDanger(
                         goatPosition,
                         out dodgeDirection))
            {
                pendingDodgeAction = "躲碰撞攻击";
            }
            else if (TryGetDamageColliderDanger(
                         goatPosition,
                         out dodgeDirection))
            {
                pendingDodgeAction = "躲近战";
            }
            else if (TryGetMeleeStateDanger(
                         goatPosition,
                         out dodgeDirection))
            {
                pendingDodgeAction = "躲近战";
            }
            else if (TryGetTennisBallDanger(
                         goatPosition,
                         out dodgeDirection))
            {
                pendingDodgeAction = "躲网球";
            }
            else if (!TryGetProjectileDanger(
                         goatPosition,
                         out dodgeDirection))
            {
                return false;
            }
            else
            {
                pendingDodgeAction = "躲子弹";
            }

            owner.SetDodgeDirection(dodgeDirection);
            nextDodgeAt = Time.time + DodgeCooldownSeconds;
            return true;
        }

        private bool TryGetPoisonDanger(
            Vector2 goatPosition,
            out Vector2 dodgeDirection)
        {
            foreach (var poison in
                TestRoomAiGoatDangerCache.PoisonPools)
            {
                if (poison == null ||
                    !poison.isActiveAndEnabled)
                {
                    continue;
                }

                if (TryGetSurfaceDanger(
                        poison.collider,
                        goatPosition,
                        false,
                        out dodgeDirection))
                {
                    return true;
                }
            }

            dodgeDirection = Vector2.zero;
            return false;
        }

        private bool TryGetLavaDanger(
            Vector2 goatPosition,
            out Vector2 dodgeDirection)
        {
            foreach (var lava in
                TestRoomAiGoatDangerCache.LavaPools)
            {
                if (lava == null ||
                    !lava.isActiveAndEnabled)
                {
                    continue;
                }

                var areaBurn = lava.GetComponent<AreaBurnTick>();
                if (areaBurn == null ||
                    !areaBurn.isActiveAndEnabled ||
                    !areaBurn.gameObject.activeInHierarchy)
                {
                    continue;
                }

                var collider = areaBurn
                    .GetComponentInChildren<Collider2D>(true);
                if (TryGetSurfaceDanger(
                        collider,
                        goatPosition,
                        true,
                        out dodgeDirection))
                {
                    return true;
                }
            }

            dodgeDirection = Vector2.zero;
            return false;
        }

        private bool TryGetSurfaceDanger(
            Collider2D surface,
            Vector2 goatPosition,
            bool requireEnabledCollider,
            out Vector2 dodgeDirection)
        {
            if (surface == null ||
                !surface.gameObject.activeInHierarchy)
            {
                dodgeDirection = Vector2.zero;
                return false;
            }

            if (requireEnabledCollider &&
                !surface.enabled)
            {
                dodgeDirection = Vector2.zero;
                return false;
            }

            var bounds = surface.bounds;
            bounds.Expand(SurfaceSafetyMargin * 2f);
            if (!bounds.Contains(goatPosition))
            {
                dodgeDirection = Vector2.zero;
                return false;
            }

            dodgeDirection = DirectionAway(
                bounds.center,
                goatPosition);
            return true;
        }

        private bool TryGetWarningCircleDanger(
            Vector2 goatPosition,
            out Vector2 dodgeDirection)
        {
            foreach (var bomb in
                TestRoomAiGoatDangerCache.MortarBombs)
            {
                if (bomb == null ||
                    !bomb.gameObject.activeInHierarchy ||
                    bomb.BombVisual == null ||
                    Vector2.Distance(
                        bomb.BombVisual.transform.position,
                        bomb.transform.position) >
                    WarningImpactDistance ||
                    bomb.TargetWarning == null ||
                    !bomb.TargetWarning.gameObject.activeInHierarchy ||
                    !bomb.TargetWarning.enabled)
                {
                    continue;
                }

                if (TryDodgeWarningBounds(
                        bomb.TargetWarning.bounds,
                        goatPosition,
                        out dodgeDirection))
                {
                    return true;
                }
            }

            foreach (var bomb in
                TestRoomAiGoatDangerCache.KnockableMortarBombs)
            {
                if (bomb == null ||
                    !bomb.gameObject.activeInHierarchy ||
                    bomb.BombVisual == null ||
                    Vector2.Distance(
                        bomb.BombVisual.transform.position,
                        bomb.transform.position) >
                    WarningImpactDistance ||
                    bomb.TargetWarning == null ||
                    !bomb.TargetWarning.gameObject.activeInHierarchy ||
                    !bomb.TargetWarning.enabled)
                {
                    continue;
                }

                if (TryDodgeWarningBounds(
                        bomb.TargetWarning.bounds,
                        goatPosition,
                        out dodgeDirection))
                {
                    return true;
                }
            }

            dodgeDirection = Vector2.zero;
            return false;
        }

        private bool TryDodgeWarningBounds(
            Bounds warningBounds,
            Vector2 goatPosition,
            out Vector2 dodgeDirection)
        {
            var center = (Vector2)warningBounds.center;
            var extents = warningBounds.extents;
            var radiusX = Mathf.Max(0.5f, extents.x) +
                          WarningSafetyMargin;
            var radiusY = Mathf.Max(0.5f, extents.y) +
                          WarningSafetyMargin;
            var delta = goatPosition - center;
            var inside =
                delta.x * delta.x / (radiusX * radiusX) +
                delta.y * delta.y / (radiusY * radiusY) <= 1f;
            if (!inside)
            {
                dodgeDirection = Vector2.zero;
                return false;
            }

            dodgeDirection = DirectionAway(center, goatPosition);
            return true;
        }

        private bool TryGetTriggerDanger(
            Vector2 goatPosition,
            out Vector2 dodgeDirection)
        {
            foreach (var enemy in enemyProbes)
            {
                if (!IsBaseEnemyValid(enemy.Health))
                {
                    continue;
                }

                foreach (var colliderEvents in
                    enemy.ColliderEvents)
                {
                    if (colliderEvents == null ||
                        !colliderEvents.gameObject.activeInHierarchy)
                    {
                        continue;
                    }

                    var collider =
                        colliderEvents.GetComponent<Collider2D>();
                    if (collider == null ||
                        !collider.enabled ||
                        !collider.gameObject.activeInHierarchy)
                    {
                        continue;
                    }

                    var bounds = collider.bounds;
                    bounds.Expand(ColliderSafetyMargin * 2f);
                    if (!bounds.Contains(goatPosition))
                    {
                        continue;
                    }

                    dodgeDirection = DirectionAway(
                        enemy.Health.transform.position,
                        goatPosition);
                    return true;
                }
            }

            dodgeDirection = Vector2.zero;
            return false;
        }

        private bool TryGetDamageColliderDanger(
            Vector2 goatPosition,
            out Vector2 dodgeDirection)
        {
            foreach (var enemy in enemyProbes)
            {
                if (!IsBaseEnemyValid(enemy.Health))
                {
                    continue;
                }

                foreach (var damageCollider in
                    enemy.DamageColliders)
                {
                    if (damageCollider == null ||
                        !damageCollider.isActiveAndEnabled ||
                        damageCollider.IgnorePlayer ||
                        damageCollider.damageCollider == null ||
                        !damageCollider.damageCollider.enabled ||
                        !damageCollider.damageCollider.gameObject
                            .activeInHierarchy)
                    {
                        continue;
                    }

                    var bounds =
                        damageCollider.damageCollider.bounds;
                    bounds.Expand(ColliderSafetyMargin * 2f);
                    if (!bounds.Contains(goatPosition))
                    {
                        continue;
                    }

                    dodgeDirection = DirectionAway(
                        enemy.Health.transform.position,
                        goatPosition);
                    return true;
                }
            }

            dodgeDirection = Vector2.zero;
            return false;
        }

        private bool TryGetMeleeStateDanger(
            Vector2 goatPosition,
            out Vector2 dodgeDirection)
        {
            foreach (var enemy in enemyProbes)
            {
                if (!IsBaseEnemyValid(enemy.Health))
                {
                    continue;
                }

                var enemyPosition =
                    (Vector2)enemy.Health.transform.position;
                if (Vector2.Distance(
                        enemyPosition,
                        goatPosition) > MeleeDangerRadius)
                {
                    continue;
                }

                var enemyUnit = enemy.UnitObject;
                if (enemyUnit == null ||
                    enemyUnit.state == null)
                {
                    continue;
                }

                var state = enemyUnit.state.CURRENT_STATE;
                var stateIsDanger =
                    state == StateMachine.State.SignPostAttack ||
                    state == StateMachine.State.Attacking ||
                    state == StateMachine.State.Charging ||
                    state == StateMachine.State.SignPostCounterAttack;
                if (!stateIsDanger &&
                    !IsMeleeAnimation(enemy))
                {
                    continue;
                }

                dodgeDirection = DirectionAway(
                    enemyPosition,
                    goatPosition);
                return true;
            }

            dodgeDirection = Vector2.zero;
            return false;
        }

        private static bool IsMeleeAnimation(EnemyProbe enemy)
        {
            var spine = enemy.Spine;
            var track = spine != null && spine.AnimationState != null
                ? spine.AnimationState.GetCurrent(0)
                : null;
            var animationName = track != null &&
                                track.Animation != null
                ? track.Animation.Name
                : string.Empty;
            return
                ContainsIgnoreCase(animationName, "attack") ||
                ContainsIgnoreCase(animationName, "charge") ||
                ContainsIgnoreCase(animationName, "impact") ||
                ContainsIgnoreCase(animationName, "close-combat");
        }

        private static bool ContainsIgnoreCase(
            string value,
            string token)
        {
            return value.IndexOf(
                token,
                System.StringComparison.OrdinalIgnoreCase) >= 0;
        }

        private bool TryGetProjectileDanger(
            Vector2 goatPosition,
            out Vector2 dodgeDirection)
        {
            var threatCount = 0;
            var threatCenter = Vector2.zero;
            foreach (var projectile in Projectile.Projectiles)
            {
                if (!TryGetProjectileThreat(
                        projectile,
                        goatPosition,
                        out var projectilePosition,
                        out _,
                        out _))
                {
                    continue;
                }

                threatCount++;
                threatCenter += projectilePosition;
            }

            if (threatCount == 0)
            {
                dodgeDirection = Vector2.zero;
                return false;
            }

            threatCenter /= threatCount;
            var controller = owner.Goat.playerController;
            var rollSpeed = controller != null
                ? Mathf.Max(6f, controller.DodgeSpeed * 1.2f)
                : 12f;
            var rollDuration = controller != null
                ? Mathf.Clamp(
                    controller.DodgeDuration,
                    0.2f,
                    ProjectileRollDuration)
                : ProjectileRollDuration;
            var travelDistance = rollSpeed * rollDuration;
            var bestDirection = Vector2.zero;
            var bestScore = float.MinValue;
            for (var index = 0;
                 index < ProjectileEscapeDirections;
                 index++)
            {
                var candidate = (Vector2)Utils.DegreeToVector2(
                    360f * index / ProjectileEscapeDirections);
                var endPosition =
                    goatPosition + candidate * travelDistance;
                if (!IsInsideTestRoom(endPosition))
                {
                    continue;
                }

                var minimumClearance = float.MaxValue;
                var collisions = 0;
                foreach (var projectile in Projectile.Projectiles)
                {
                    if (!TryGetProjectileThreat(
                            projectile,
                            goatPosition,
                            out var projectilePosition,
                            out var projectileVelocity,
                            out _))
                    {
                        continue;
                    }

                    var relativePosition =
                        goatPosition - projectilePosition;
                    var relativeVelocity =
                        candidate * rollSpeed -
                        projectileVelocity;
                    var denominator =
                        Vector2.Dot(
                            relativeVelocity,
                            relativeVelocity);
                    var closestTime = denominator > 0.0001f
                        ? Mathf.Clamp(
                            -Vector2.Dot(
                                relativePosition,
                                relativeVelocity) /
                            denominator,
                            0f,
                            rollDuration)
                        : 0f;
                    var closestPosition =
                        relativePosition +
                        relativeVelocity * closestTime;
                    var clearance = closestPosition.magnitude;
                    minimumClearance = Mathf.Min(
                        minimumClearance,
                        clearance);
                    if (clearance < ProjectileDangerRadius)
                    {
                        collisions++;
                    }
                }

                var outward = goatPosition - threatCenter;
                var score =
                    minimumClearance -
                    collisions * ProjectileDangerRadius;
                if (outward.sqrMagnitude > 0.01f)
                {
                    score += Vector2.Dot(
                        candidate,
                        outward.normalized) * 0.05f;
                }

                if (score <= bestScore)
                {
                    continue;
                }

                bestScore = score;
                bestDirection = candidate;
            }

            if (bestDirection.sqrMagnitude < 0.01f)
            {
                bestDirection = DirectionAway(
                    threatCenter,
                    goatPosition);
            }

            dodgeDirection = bestDirection.normalized;
            return true;
        }

        private bool TryGetProjectileThreat(
            Projectile projectile,
            Vector2 goatPosition,
            out Vector2 projectilePosition,
            out Vector2 projectileVelocity,
            out float timeToImpact)
        {
            projectilePosition = Vector2.zero;
            projectileVelocity = Vector2.zero;
            timeToImpact = float.MaxValue;
            if (projectile == null ||
                !projectile.gameObject.activeInHierarchy ||
                projectile.team == Health.Team.PlayerTeam ||
                projectile.Owner == owner.Goat.health)
            {
                return false;
            }

            projectilePosition =
                (Vector2)projectile.transform.position;
            var toGoat = goatPosition - projectilePosition;
            var distance = toGoat.magnitude;
            if (distance > ProjectileScanRadius ||
                distance < 0.01f)
            {
                return false;
            }

            var radians = projectile.Angle * Mathf.Deg2Rad;
            var travelDirection =
                new Vector2(Mathf.Cos(radians), Mathf.Sin(radians));
            var speed = Mathf.Max(
                0.1f,
                Mathf.Abs(
                    projectile.Speed *
                    projectile.SpeedMultiplier));
            projectileVelocity = travelDirection * speed;
            var forward = Vector2.Dot(toGoat, travelDirection);
            var lateral = Mathf.Abs(
                travelDirection.x * toGoat.y -
                travelDirection.y * toGoat.x);
            timeToImpact = forward > 0f
                ? forward / speed
                : float.MaxValue;
            return
                (forward > 0f &&
                 lateral <= ProjectileDangerRadius &&
                 timeToImpact <= ProjectileDangerSeconds) ||
                distance <= ProjectileDangerRadius;
        }

        private bool TryGetTennisBallDanger(
            Vector2 goatPosition,
            out Vector2 dodgeDirection)
        {
            foreach (var ball in TennisBall.TennisBalls)
            {
                if (ball == null ||
                    !ball.gameObject.activeInHierarchy ||
                    ball.ownerUnit == null ||
                    ball.ownerUnit.team == Health.Team.PlayerTeam)
                {
                    continue;
                }

                var ballPosition =
                    (Vector2)ball.transform.position;
                var toGoat = goatPosition - ballPosition;
                var distance = toGoat.magnitude;
                if (distance > TennisBallDangerRadius ||
                    distance < 0.01f)
                {
                    continue;
                }

                var travelDirection = ball.nav != null
                    ? (Vector2)ball.nav.forward
                    : toGoat / distance;
                if (travelDirection.sqrMagnitude < 0.01f)
                {
                    travelDirection = toGoat / distance;
                }

                var lateral = Mathf.Abs(
                    travelDirection.x * toGoat.y -
                    travelDirection.y * toGoat.x);
                if (lateral > 1.6f &&
                    Vector2.Dot(toGoat, travelDirection) < 0f)
                {
                    continue;
                }

                dodgeDirection = new Vector2(
                    -travelDirection.y,
                    travelDirection.x);
                if (Vector2.Dot(
                        dodgeDirection,
                        goatPosition -
                        (Vector2)ball.transform.position) < 0f)
                {
                    dodgeDirection = -dodgeDirection;
                }

                return true;
            }

            dodgeDirection = Vector2.zero;
            return false;
        }

        private AiBehaviorStatus ExecuteDodge()
        {
            SetAction(pendingDodgeAction);
            owner.StopMovement();
            owner.RequestDodge();
            return AiBehaviorStatus.Success;
        }

        private AiBehaviorStatus ExecuteComboRoll()
        {
            SetAction("后摇翻滚");
            owner.StartComboCancelRoll();
            return AiBehaviorStatus.Success;
        }

        private AiBehaviorStatus ExecuteWaitForDodge()
        {
            SetAction("等待翻滚");
            return AiBehaviorStatus.Success;
        }

        private bool TryAcquireCombatTarget()
        {
            if (Time.unscaledTime >= nextTargetScanAt)
            {
                nextTargetScanAt =
                    Time.unscaledTime + TargetScanInterval;
                RefreshEnemyProbes();
                var previousTarget = target;
                target = FindClosestEnemy();
                if (target != previousTarget)
                {
                    LogTargetChange(previousTarget, target);
                }
            }

            return IsCombatTargetValid(target);
        }

        private Health FindClosestEnemy()
        {
            var goatPosition = owner.Goat.transform.position;
            Health closest = null;
            var closestDistance = float.MaxValue;
            foreach (var enemy in enemyProbes)
            {
                var candidate = enemy.Health;
                if (!IsBaseEnemyValid(candidate))
                {
                    continue;
                }

                var position = candidate.transform.position;
                if (!IsInsideTestRoom(position))
                {
                    continue;
                }

                var distance =
                    Vector2.SqrMagnitude(
                        (Vector2)position -
                        (Vector2)goatPosition);
                if (distance >= closestDistance)
                {
                    continue;
                }

                closest = candidate;
                closestDistance = distance;
            }

            if (closest == null ||
                target == null ||
                target == closest ||
                !IsCombatTargetValid(target))
            {
                return closest;
            }

            var currentDistance =
                Vector2.SqrMagnitude(
                    (Vector2)target.transform.position -
                    (Vector2)goatPosition);
            var stickiness =
                TargetStickinessDistance *
                TargetStickinessDistance;
            return currentDistance <= closestDistance + stickiness
                ? target
                : closest;
        }

        private bool IsCombatTargetValid(Health candidate)
        {
            if (!IsBaseEnemyValid(candidate))
            {
                return false;
            }

            return IsInsideTestRoom(candidate.transform.position);
        }

        private static bool IsInsideTestRoom(Vector3 position)
        {
            Bounds bounds;
            if (!TestRoomController.TryGetWalkableBounds(out bounds))
            {
                return true;
            }

            return
                position.x >= bounds.min.x &&
                position.x <= bounds.max.x &&
                position.y >= bounds.min.y &&
                position.y <= bounds.max.y;
        }

        private bool IsBaseEnemyValid(Health candidate)
        {
            if (!HasLiveEnemyHealth(candidate))
            {
                return false;
            }

            var probe = GetOrCreateEnemyProbe(candidate);
            return
                probe != null &&
                probe.UnitObject != null;
        }

        private static bool HasLiveEnemyHealth(Health candidate)
        {
            return
                candidate != null &&
                candidate.gameObject.activeInHierarchy &&
                candidate.enabled &&
                candidate.HP > 0f &&
                !candidate.invincible &&
                !candidate.untouchable &&
                !candidate.ImmuneToPlayer &&
                !Projectile.Contains(candidate) &&
                !ProjectileGhost.Contains(candidate);
        }

        private bool IsTargetInAttackRange()
        {
            if (!IsCombatTargetValid(target))
            {
                return false;
            }

            var probe = GetOrCreateEnemyProbe(target);
            var surfaceDistance = Mathf.Max(
                0f,
                Vector2.Distance(
                    owner.Goat.transform.position,
                    target.transform.position) -
                probe.TargetRadius);
            return surfaceDistance <= AttackRange;
        }

        private AiBehaviorStatus ExecuteAttack()
        {
            var aimAngle = Utils.GetAngle(
                owner.Goat.transform.position,
                target.transform.position);
            owner.Face(aimAngle);
            owner.StopMovement();
            if (owner.CanRequestAttack())
            {
                owner.RequestAttack();
                SetAction("攻击");
            }
            else
            {
                SetAction("攻击中");
            }

            return AiBehaviorStatus.Success;
        }

        private AiBehaviorStatus ExecuteApproach()
        {
            var direction =
                (Vector2)target.transform.position -
                (Vector2)owner.Goat.transform.position;
            owner.SetMovement(direction.normalized);
            owner.Face(Utils.GetAngle(
                owner.Goat.transform.position,
                target.transform.position));
            SetAction("接近敌人");
            return AiBehaviorStatus.Success;
        }

        private AiBehaviorStatus ExecuteIdle()
        {
            owner.StopMovement();
            SetAction("待命");
            return AiBehaviorStatus.Success;
        }

        private void RefreshEnemyProbes()
        {
            foreach (var candidate in Health.team2)
            {
                if (!HasLiveEnemyHealth(candidate))
                {
                    continue;
                }

                GetOrCreateEnemyProbe(candidate);
            }

            if (Time.unscaledTime < nextProbePruneAt)
            {
                return;
            }

            nextProbePruneAt = Time.unscaledTime + 2f;
            for (var index = enemyProbes.Count - 1;
                 index >= 0;
                 index--)
            {
                if (enemyProbes[index].Health != null)
                {
                    continue;
                }

                enemyProbes.RemoveAt(index);
            }

            staleProbeKeys.Clear();
            foreach (var pair in enemyProbeByHealth)
            {
                if (pair.Key == null)
                {
                    staleProbeKeys.Add(pair.Key);
                }
            }

            foreach (var key in staleProbeKeys)
            {
                enemyProbeByHealth.Remove(key);
            }
        }

        private EnemyProbe GetOrCreateEnemyProbe(Health health)
        {
            if (health == null)
            {
                return null;
            }

            EnemyProbe probe;
            if (enemyProbeByHealth.TryGetValue(health, out probe))
            {
                return probe;
            }

            probe = new EnemyProbe
            {
                Health = health,
                UnitObject =
                    health.GetComponent<UnitObject>() ??
                    health.GetComponentInParent<UnitObject>(),
                DamageColliders =
                    health.GetComponentsInChildren<DamageCollider>(true),
                ColliderEvents =
                    health.GetComponentsInChildren<ColliderEvents>(true),
                Spine = health.GetComponentInChildren<
                    Spine.Unity.SkeletonAnimation>(true)
            };
            probe.TargetRadius = ResolveTargetRadius(health);
            enemyProbeByHealth.Add(health, probe);
            enemyProbes.Add(probe);
            return probe;
        }

        private static float ResolveTargetRadius(Health health)
        {
            var colliders = health.GetComponents<Collider2D>();
            if (colliders.Length == 0)
            {
                var unit =
                    health.GetComponent<UnitObject>() ??
                    health.GetComponentInParent<UnitObject>();
                if (unit != null)
                {
                    colliders = unit.GetComponents<Collider2D>();
                }
            }

            if (colliders.Length == 0)
            {
                colliders =
                    health.GetComponentsInChildren<Collider2D>(true);
            }

            var radius = 0f;
            foreach (var collider in colliders)
            {
                if (collider == null ||
                    collider.isTrigger)
                {
                    continue;
                }

                var extents = collider.bounds.extents;
                radius = Mathf.Max(
                    radius,
                    Mathf.Max(extents.x, extents.y));
            }

            return Mathf.Max(0.4f, radius);
        }

        private void LogTargetChange(
            Health previousTarget,
            Health currentTarget)
        {
            if (loggedTargetChanges >= 20)
            {
                return;
            }

            loggedTargetChanges++;
            var probe = GetOrCreateEnemyProbe(currentTarget);
            Plugin.Log?.LogInfo(
                "[3BAI2.0] Target changed: " +
                $"from={(previousTarget != null ? previousTarget.name : "<none>")}, " +
                $"to={(currentTarget != null ? currentTarget.name : "<none>")}, " +
                $"hp={(currentTarget != null ? currentTarget.HP : 0f):F1}, " +
                $"inanimate={(currentTarget != null && currentTarget.InanimateObject)}, " +
                $"unit={(probe != null && probe.UnitObject != null)}, " +
                $"radius={(probe != null ? probe.TargetRadius : 0f):F2}.");
        }

        private Vector2 DirectionAway(
            Vector3 dangerPosition,
            Vector2 goatPosition)
        {
            var delta =
                goatPosition -
                (Vector2)dangerPosition;
            if (delta.sqrMagnitude > 0.01f)
            {
                return delta.normalized;
            }

            return (Vector2)Utils.DegreeToVector2(
                owner.Goat.state.facingAngle + 180f);
        }

        private void SetAction(string action)
        {
            CurrentAction = action;
            if (string.Equals(
                    lastLoggedAction,
                    action,
                    System.StringComparison.Ordinal))
            {
                return;
            }

            lastLoggedAction = action;
            if (loggedActions.Add(action))
            {
                Plugin.Log?.LogInfo(
                    "[3BAI2.0] First behavior action: " +
                    action + ".");
            }
        }

        private sealed class EnemyProbe
        {
            internal Health Health;
            internal UnitObject UnitObject;
            internal DamageCollider[] DamageColliders;
            internal ColliderEvents[] ColliderEvents;
            internal Spine.Unity.SkeletonAnimation Spine;
            internal float TargetRadius;
        }
    }
}
#endif
