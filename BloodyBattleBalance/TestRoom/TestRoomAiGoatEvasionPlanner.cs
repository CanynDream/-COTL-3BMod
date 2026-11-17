using System.Collections.Generic;
using UnityEngine;

namespace BloodyBattleBalance.TestRoom
{
    internal enum AiEvasionMotionKind
    {
        LinearProjectile,
        SteeringProjectile,
        TennisBall
    }

    internal struct AiEvasionThreat
    {
        internal int Id;
        internal AiEvasionMotionKind MotionKind;
        internal Vector2 Position;
        internal float Radius;
        internal float Angle;
        internal float Speed;
        internal float SpeedMultiplier;
        internal float Acceleration;
        internal float Deceleration;
        internal float AngleIncrement;
        internal float NoiseAmplitude;
        internal float NoiseFrequency;
        internal float TurnSpeed;
        internal float TurnSpeedMultiplier;
        internal float SpineTimeScale;
        internal float UncertaintyRadius;
        internal bool HomesOnTarget;
        internal bool TargetTracksAgent;
        internal Vector2 TargetPosition;
        internal AnimationCurve TennisBurstCurve;
        internal float TennisBurstMultiplier;
        internal float TennisLifetime;
    }

    internal enum AiEvasionAction
    {
        None,
        Move,
        Roll,
        NoSafeSolution
    }

    internal struct AiEvasionDecision
    {
        internal AiEvasionAction Action;
        internal Vector2 Direction;
        internal float SpeedScale;
        internal float FirstContactTime;
        internal float MinimumClearance;
        internal int ThreatId;
        internal int RawThreatCount;
        internal int ThreatCount;
        internal int SafeMoveCount;
        internal int SafeRollCount;
        internal float RollDuration;
        internal float WallClearance;
        internal string Reason;
    }

    internal struct AiEvasionContext
    {
        internal Vector2 AgentPosition;
        internal Vector2 AgentVelocity;
        internal float AgentRadius;
        internal float InitialSpeed;
        internal float MaxMoveSpeed;
        internal float DodgeStartSpeed;
        internal float DodgeCruiseSpeed;
        internal float MoveEntryDelay;
        internal float DodgeEntryDelay;
        internal float DodgeDuration;
        internal float DodgeMaxDuration;
        internal float Horizon;
        internal float TimeStep;
        internal float CurrentTime;
        internal float MoveCommitSeconds;
        internal Bounds WalkableBounds;
        internal bool HasWalkableBounds;
        internal bool CanMove;
        internal bool CanRoll;
        internal Vector2 PreviousDirection;
    }

    internal sealed class TestRoomAiGoatEvasionPlanner
    {
        private const int MoveDirections = 16;
        private const int RollDirections = 16;
        private const float SlowMoveScale = 0.65f;

        private AiThreatRuntime[] threatRuntime =
            new AiThreatRuntime[96];

        private readonly List<AiEvasionThreat> activeThreats =
            new List<AiEvasionThreat>();

        private Vector2 previousDirection;
        private bool hasPreviousDirection;
        private bool hasCommittedMove;
        private float committedSpeedScale;
        private float moveCommitUntil;

        internal void Reset()
        {
            previousDirection = Vector2.zero;
            hasPreviousDirection = false;
            hasCommittedMove = false;
            committedSpeedScale = 0f;
            moveCommitUntil = 0f;
        }

        internal AiEvasionDecision Decide(
            IList<AiEvasionThreat> threats,
            AiEvasionContext context)
        {
            var decision = new AiEvasionDecision
            {
                Action = AiEvasionAction.None,
                RawThreatCount = threats != null ? threats.Count : 0,
                FirstContactTime = float.MaxValue,
                Reason = "NoThreat"
            };
            if (threats == null || threats.Count == 0)
            {
                Reset();
                return decision;
            }

            if (context.TimeStep <= 0.0001f ||
                context.Horizon <= context.TimeStep)
            {
                decision.Action = AiEvasionAction.NoSafeSolution;
                decision.Reason = "InvalidPlanningWindow";
                return decision;
            }

            FilterRelevantThreats(threats, context);
            decision.ThreatCount = activeThreats.Count;
            if (activeThreats.Count == 0)
            {
                Reset();
                decision.Reason = "NoRelevantThreat";
                return decision;
            }

            EnsureThreatCapacity(activeThreats.Count);
            if (context.CanMove &&
                hasCommittedMove &&
                context.CurrentTime <= moveCommitUntil &&
                previousDirection.sqrMagnitude > 0.0001f)
            {
                var continuation = EvaluateCandidate(
                    activeThreats,
                    context,
                    previousDirection,
                    committedSpeedScale,
                    false,
                    MoveEvaluationHorizon(context));
                if (IsSafe(continuation))
                {
                    decision.Action = AiEvasionAction.Move;
                    decision.Direction = previousDirection;
                    decision.SpeedScale = committedSpeedScale;
                    decision.FirstContactTime = float.MaxValue;
                    decision.MinimumClearance =
                        continuation.MinimumClearance;
                    decision.ThreatId = continuation.ThreatId;
                    decision.Reason = "ContinueSafeMovement";
                    return decision;
                }

                hasCommittedMove = false;
            }

            var stopEvaluation = EvaluateCandidate(
                activeThreats,
                context,
                Vector2.zero,
                0f,
                false,
                context.Horizon);
            if (IsSafe(stopEvaluation))
            {
                previousDirection = Vector2.zero;
                hasPreviousDirection = false;
                hasCommittedMove = false;
                decision.WallClearance =
                    stopEvaluation.WallProbeClearance;
                decision.MinimumClearance =
                    stopEvaluation.MinimumClearance;
                decision.FirstContactTime = float.MaxValue;
                return decision;
            }

            var bestSafeMove = new CandidateEvaluation
            {
                MinimumClearance = float.MinValue,
                FirstContactTime = float.MaxValue,
                CollisionCount = int.MaxValue
            };
            var bestFallbackMove = new CandidateEvaluation
            {
                MinimumClearance = float.MinValue,
                FirstContactTime = float.MaxValue,
                CollisionCount = int.MaxValue
            };
            var safeMoveCount = 0;
            if (context.CanMove)
            {
                for (var index = 0; index < MoveDirections; index++)
                {
                    var direction = (Vector2)Utils.DegreeToVector2(
                        360f * index / MoveDirections);
                    EvaluateMoveCandidate(
                        activeThreats,
                        context,
                        direction,
                        1f,
                        ref bestSafeMove,
                        ref bestFallbackMove,
                        ref safeMoveCount);
                    EvaluateMoveCandidate(
                        activeThreats,
                        context,
                        direction,
                        SlowMoveScale,
                        ref bestSafeMove,
                        ref bestFallbackMove,
                        ref safeMoveCount);
                }
            }

            decision.SafeMoveCount = safeMoveCount;
            if (safeMoveCount > 0)
            {
                decision.Action = AiEvasionAction.Move;
                decision.Direction = bestSafeMove.Direction;
                decision.SpeedScale = bestSafeMove.SpeedScale;
                decision.FirstContactTime = float.MaxValue;
                decision.MinimumClearance =
                    bestSafeMove.MinimumClearance;
                decision.ThreatId = bestSafeMove.ThreatId;
                decision.WallClearance =
                    bestSafeMove.WallProbeClearance;
                decision.Reason = "SafeMovement";
                previousDirection = bestSafeMove.Direction;
                hasPreviousDirection = true;
                hasCommittedMove = true;
                committedSpeedScale = bestSafeMove.SpeedScale;
                moveCommitUntil =
                    context.CurrentTime +
                    Mathf.Max(
                        context.MoveCommitSeconds,
                        context.TimeStep);
                return decision;
            }

            var bestRoll = new CandidateEvaluation
            {
                MinimumClearance = float.MinValue,
                FirstContactTime = float.MaxValue,
                CollisionCount = int.MaxValue
            };
            var safeRollCount = 0;
            var rollDuration = context.DodgeDuration;
            if (context.CanRoll)
            {
                for (var index = 0; index < RollDirections; index++)
                {
                    var direction = (Vector2)Utils.DegreeToVector2(
                        360f * index / RollDirections);
                    var evaluation = EvaluateCandidate(
                        activeThreats,
                        context,
                        direction,
                        1f,
                        true,
                        RollEvaluationHorizon(context));
                    evaluation.Direction = direction;
                    evaluation.SpeedScale = 1f;
                    if (IsSafe(evaluation))
                    {
                        safeRollCount++;
                        if (IsBetterSafeRoll(
                                evaluation,
                                direction,
                                bestRoll))
                        {
                            bestRoll = evaluation;
                        }
                    }

                }

                if (safeRollCount == 0 &&
                    context.DodgeMaxDuration >
                    context.DodgeDuration + 0.01f)
                {
                    var extendedContext = context;
                    extendedContext.DodgeDuration =
                        context.DodgeMaxDuration;
                    for (var index = 0;
                         index < RollDirections;
                         index++)
                    {
                        var direction = (Vector2)Utils.DegreeToVector2(
                            360f * index / RollDirections);
                        var evaluation = EvaluateCandidate(
                            activeThreats,
                            extendedContext,
                            direction,
                            1f,
                            true,
                            RollEvaluationHorizon(extendedContext));
                        evaluation.Direction = direction;
                        evaluation.SpeedScale = 1f;
                        if (!IsSafe(evaluation))
                        {
                            continue;
                        }

                        safeRollCount++;
                        if (IsBetterSafeRoll(
                                evaluation,
                                direction,
                                bestRoll))
                        {
                            bestRoll = evaluation;
                        }
                    }

                    if (safeRollCount > 0)
                    {
                        rollDuration =
                            context.DodgeMaxDuration;
                    }
                }
            }

            decision.SafeRollCount = safeRollCount;
            decision.RollDuration = rollDuration;
            if (safeRollCount > 0)
            {
                decision.Action = AiEvasionAction.Roll;
                decision.Direction = bestRoll.Direction;
                decision.SpeedScale = 1f;
                decision.FirstContactTime =
                    stopEvaluation.FirstContactTime;
                decision.MinimumClearance =
                    bestRoll.MinimumClearance;
                decision.ThreatId = bestRoll.ThreatId;
                decision.WallClearance =
                    bestRoll.WallProbeClearance;
                decision.Reason = "NoSafeMovement";
                previousDirection = bestRoll.Direction;
                hasPreviousDirection = true;
                hasCommittedMove = false;
                return decision;
            }

            var fallbackMove = bestFallbackMove;
            if (fallbackMove.CollisionCount < int.MaxValue)
            {
                decision.Action = AiEvasionAction.Move;
                decision.Direction = fallbackMove.Direction;
                decision.SpeedScale = fallbackMove.SpeedScale;
                decision.FirstContactTime =
                    fallbackMove.FirstContactTime;
                decision.MinimumClearance =
                    fallbackMove.MinimumClearance;
                decision.ThreatId = fallbackMove.ThreatId;
                decision.WallClearance =
                    fallbackMove.WallProbeClearance;
                decision.Reason = "LeastDamageMovement";
                previousDirection = fallbackMove.Direction;
                hasPreviousDirection = true;
                hasCommittedMove = true;
                committedSpeedScale = fallbackMove.SpeedScale;
                moveCommitUntil =
                    context.CurrentTime +
                    Mathf.Max(
                        context.TimeStep * 3f,
                        0.08f);
                return decision;
            }

            decision.Action = AiEvasionAction.NoSafeSolution;
            decision.FirstContactTime =
                stopEvaluation.FirstContactTime;
            decision.MinimumClearance =
                stopEvaluation.MinimumClearance;
            decision.ThreatId = stopEvaluation.ThreatId;
            decision.Reason = "NoCollisionFreeEvasion";
            decision.WallClearance =
                stopEvaluation.WallProbeClearance;
            hasCommittedMove = false;
            return decision;
        }

        private void FilterRelevantThreats(
            IList<AiEvasionThreat> threats,
            AiEvasionContext context)
        {
            activeThreats.Clear();
            var agentReach =
                Mathf.Max(
                    context.MaxMoveSpeed,
                    context.DodgeStartSpeed) *
                context.Horizon;
            for (var index = 0; index < threats.Count; index++)
            {
                var threat = threats[index];
                var combinedRadius =
                    context.AgentRadius +
                    threat.Radius +
                    threat.UncertaintyRadius;
                var distance =
                    Vector2.Distance(
                        context.AgentPosition,
                        threat.Position);
                var threatSpeed =
                    Mathf.Abs(
                        threat.Speed *
                        threat.SpeedMultiplier);
                var broadphaseRadius =
                    agentReach +
                    threatSpeed * context.Horizon +
                    combinedRadius +
                    0.75f;
                if (distance > broadphaseRadius)
                {
                    continue;
                }

                if (threat.MotionKind ==
                        AiEvasionMotionKind.LinearProjectile &&
                    !threat.HomesOnTarget &&
                    distance >
                    combinedRadius + agentReach)
                {
                    var velocity =
                        Direction(threat.Angle) *
                        threat.Speed *
                        threat.SpeedMultiplier;
                    var toAgent =
                        context.AgentPosition - threat.Position;
                    if (Vector2.Dot(toAgent, velocity) < 0f)
                    {
                        continue;
                    }
                }

                activeThreats.Add(threat);
            }
        }

        private void EvaluateMoveCandidate(
            IList<AiEvasionThreat> threats,
            AiEvasionContext context,
            Vector2 direction,
            float speedScale,
            ref CandidateEvaluation bestSafe,
            ref CandidateEvaluation bestFallback,
            ref int safeCount)
        {
            var evaluation = EvaluateCandidate(
                threats,
                context,
                direction,
                speedScale,
                false,
                MoveEvaluationHorizon(context));
            evaluation.Direction = direction;
            evaluation.SpeedScale = speedScale;
            if (IsSafe(evaluation))
            {
                safeCount++;
                if (IsBetterSafeMove(
                        evaluation,
                        direction,
                        speedScale,
                        bestSafe))
                {
                    bestSafe = evaluation;
                }
                return;
            }

            if (IsBetterFallback(evaluation, bestFallback))
            {
                bestFallback = evaluation;
            }
        }

        private static float MoveEvaluationHorizon(
            AiEvasionContext context)
        {
            return Mathf.Clamp(
                context.MoveCommitSeconds +
                context.TimeStep * 2f,
                context.TimeStep * 2f,
                context.Horizon);
        }

        private static float RollEvaluationHorizon(
            AiEvasionContext context)
        {
            return Mathf.Clamp(
                context.DodgeEntryDelay +
                context.DodgeDuration +
                context.TimeStep * 2f,
                context.TimeStep * 2f,
                context.Horizon);
        }

        private CandidateEvaluation EvaluateCandidate(
            IList<AiEvasionThreat> threats,
            AiEvasionContext context,
            Vector2 direction,
            float speedScale,
            bool isRoll,
            float horizon)
        {
            for (var index = 0; index < threats.Count; index++)
            {
                threatRuntime[index] = new AiThreatRuntime
                {
                    Snapshot = threats[index],
                    Position = threats[index].Position,
                    Angle = threats[index].Angle,
                    Speed = threats[index].Speed,
                    TennisLifetime = threats[index].TennisLifetime
                };
            }

            var result = new CandidateEvaluation
            {
                MinimumClearance = float.MaxValue,
                FirstContactTime = float.MaxValue,
                CollisionCount = 0,
                ThreatId = 0,
                EndPosition = context.AgentPosition,
                WallProbeClearance = 0f
            };
            if (context.HasWalkableBounds &&
                !isRoll &&
                direction.sqrMagnitude > 0.0001f)
            {
                var probeDistance = Mathf.Max(
                    context.AgentRadius * 2f,
                    context.MaxMoveSpeed *
                    context.MoveCommitSeconds);
                var probePosition =
                    context.AgentPosition +
                    direction.normalized * probeDistance;
                result.WallProbeClearance =
                    BoundsClearance(
                        probePosition,
                        context.WalkableBounds);
                if (!IsInsideBounds(
                        probePosition,
                        context.WalkableBounds,
                        context.AgentRadius + 0.12f))
                {
                    result.BoundaryCollisionCount++;
                    result.FirstBoundaryTime = 0f;
                }
            }
            var agentPosition = context.AgentPosition;
            var initialDirection = context.AgentVelocity.sqrMagnitude >
                                  0.0001f
                ? context.AgentVelocity.normalized
                : direction;
            var agentHeading = initialDirection.sqrMagnitude >
                               0.0001f
                ? Utils.GetAngle(Vector3.zero, initialDirection)
                : 0f;
            var agentSpeed = context.InitialSpeed;
            var elapsed = 0f;
            var rollStarted = false;
            while (elapsed < horizon)
            {
                var dt = Mathf.Min(
                    context.TimeStep,
                    horizon - elapsed);
                if (dt <= 0.00001f)
                {
                    break;
                }

                var previousAgentPosition = agentPosition;
                StepAgent(
                    context,
                    direction,
                    speedScale,
                    isRoll,
                    elapsed,
                    ref rollStarted,
                    ref agentHeading,
                    ref agentSpeed,
                    ref agentPosition,
                    dt);

                elapsed += dt;
                var projectileIgnoredByDodge =
                    isRoll &&
                    elapsed >
                    context.DodgeEntryDelay +
                    context.TimeStep &&
                    elapsed <=
                    context.DodgeEntryDelay +
                    context.DodgeDuration;
                for (var index = 0; index < threats.Count; index++)
                {
                    ref var runtime = ref threatRuntime[index];
                    var previousThreatPosition = runtime.Position;
                    StepThreat(
                        ref runtime,
                        agentPosition,
                        elapsed,
                        dt);
                    if (projectileIgnoredByDodge &&
                        runtime.Snapshot.MotionKind !=
                        AiEvasionMotionKind.TennisBall)
                    {
                        continue;
                    }

                    var relativeFrom =
                        previousAgentPosition - previousThreatPosition;
                    var relativeTo =
                        agentPosition - runtime.Position;
                    var minimumDistance = DistancePointToSegment(
                        Vector2.zero,
                        relativeFrom,
                        relativeTo);
                    var combinedRadius =
                        context.AgentRadius +
                        runtime.Snapshot.Radius +
                        runtime.Snapshot.UncertaintyRadius;
                    var safetyMargin = Mathf.Max(
                        0.12f,
                        context.AgentRadius * 0.4f);
                    var clearance =
                        minimumDistance -
                        combinedRadius -
                        safetyMargin;
                    if (clearance < result.MinimumClearance)
                    {
                        result.MinimumClearance = clearance;
                        result.ThreatId = runtime.Snapshot.Id;
                    }

                    if (clearance < 0f)
                    {
                        result.CollisionCount++;
                        if (elapsed < result.FirstContactTime)
                        {
                            result.FirstContactTime = elapsed;
                            result.ThreatId = runtime.Snapshot.Id;
                        }
                    }
                }

                if (context.HasWalkableBounds &&
                    !IsInsideBounds(
                        agentPosition,
                        context.WalkableBounds,
                        context.AgentRadius + 0.08f))
                {
                    result.BoundaryCollisionCount++;
                    if (elapsed < result.FirstContactTime)
                    {
                        result.FirstBoundaryTime = elapsed;
                    }
                }
            }

            result.EndPosition = agentPosition;
            if (context.HasWalkableBounds &&
                result.WallProbeClearance <= 0f)
            {
                result.WallProbeClearance =
                    BoundsClearance(
                        agentPosition,
                        context.WalkableBounds);
            }
            return result;
        }

        private static void StepAgent(
            AiEvasionContext context,
            Vector2 direction,
            float speedScale,
            bool isRoll,
            float elapsed,
            ref bool rollStarted,
            ref float heading,
            ref float speed,
            ref Vector2 position,
            float dt)
        {
            if (isRoll)
            {
                if (elapsed < context.DodgeEntryDelay)
                {
                    position += Direction(heading) * speed * dt;
                    return;
                }

                if (!rollStarted)
                {
                    rollStarted = true;
                    heading = Utils.GetAngle(Vector3.zero, direction);
                    speed = context.DodgeStartSpeed;
                }

                position += Direction(heading) * speed * dt;
                speed = Mathf.Lerp(speed, context.DodgeCruiseSpeed, 2f * dt);
                return;
            }

            if (elapsed < context.MoveEntryDelay)
            {
                position += Direction(heading) * speed * dt;
                return;
            }

            var isStopping = direction.sqrMagnitude <= 0.0001f ||
                             speedScale <= 0.0001f;
            if (isStopping)
            {
                speed += (0f - speed) / 3f * dt;
                position += Direction(heading) * speed * dt;
                return;
            }

            heading = Utils.GetAngle(Vector3.zero, direction);
            var targetSpeed = context.MaxMoveSpeed * speedScale;
            speed += (targetSpeed - speed) / 7f * dt;
            position += Direction(heading) * speed * dt;
        }

        private static void StepThreat(
            ref AiThreatRuntime runtime,
            Vector2 agentPosition,
            float elapsed,
            float dt)
        {
            var snapshot = runtime.Snapshot;
            var targetPosition = snapshot.TargetTracksAgent
                ? agentPosition
                : snapshot.TargetPosition;

            if (snapshot.MotionKind == AiEvasionMotionKind.TennisBall)
            {
                var targetHeading = Utils.GetAngle(
                    runtime.Position,
                    targetPosition);
                var turnAmount = Mathf.Clamp01(
                    dt * Mathf.Max(0f, runtime.Snapshot.TurnSpeed));
                runtime.Angle = Mathf.LerpAngle(
                    runtime.Angle,
                    targetHeading,
                    turnAmount);
                var burst = snapshot.TennisBurstCurve != null
                    ? snapshot.TennisBurstCurve.Evaluate(
                        runtime.TennisLifetime) *
                      snapshot.TennisBurstMultiplier
                    : 0f;
                var speed = Mathf.Max(0f, runtime.Speed + burst);
                runtime.Position +=
                    Direction(runtime.Angle) * speed * dt;
                runtime.TennisLifetime += dt;
                return;
            }

            if (snapshot.HomesOnTarget)
            {
                var targetHeading = Utils.GetAngle(
                    runtime.Position,
                    targetPosition);
                var turnFactor =
                    dt *
                    snapshot.TurnSpeed *
                    snapshot.TurnSpeedMultiplier *
                    snapshot.SpineTimeScale;
                if (Mathf.Abs(
                        Mathf.DeltaAngle(
                            runtime.Angle,
                            targetHeading)) > 180f)
                {
                    turnFactor *= 0.5f;
                }
                runtime.Angle = Mathf.LerpAngle(
                    runtime.Angle,
                    targetHeading,
                    turnFactor);
            }

            runtime.Angle = Mathf.Repeat(
                runtime.Angle + snapshot.AngleIncrement,
                360f);
            var movementAngle = runtime.Angle;
            if (snapshot.NoiseAmplitude > 0f &&
                snapshot.NoiseFrequency > 0f)
            {
                movementAngle +=
                    (-0.5f +
                     Mathf.PerlinNoise(
                         (Time.time + elapsed) *
                         snapshot.NoiseFrequency,
                         0f)) *
                    snapshot.NoiseAmplitude;
            }

            runtime.Speed +=
                (snapshot.Acceleration -
                 snapshot.Deceleration) *
                dt *
                snapshot.SpineTimeScale;
            runtime.Position +=
                Direction(movementAngle) *
                runtime.Speed *
                snapshot.SpeedMultiplier *
                dt *
                snapshot.SpineTimeScale;
        }

        private bool IsBetterSafeMove(
            CandidateEvaluation candidate,
            Vector2 direction,
            float speedScale,
            CandidateEvaluation best)
        {
            if (!IsSafe(best))
            {
                return true;
            }

            var candidateWall = Mathf.Clamp(
                candidate.WallProbeClearance,
                0f,
                100f);
            var bestWall = Mathf.Clamp(
                best.WallProbeClearance,
                0f,
                100f);
            if (candidateWall > bestWall + 0.12f)
            {
                return true;
            }

            if (candidateWall < bestWall - 0.12f)
            {
                return false;
            }

            var candidateScore =
                CandidateScore(candidate, direction, speedScale);
            var bestScore =
                CandidateScore(best, best.Direction, best.SpeedScale);
            return candidateScore > bestScore;
        }

        private bool IsBetterSafeRoll(
            CandidateEvaluation candidate,
            Vector2 direction,
            CandidateEvaluation best)
        {
            if (!IsSafe(best))
            {
                return true;
            }

            return CandidateScore(candidate, direction, 1f) >
                   CandidateScore(best, best.Direction, best.SpeedScale);
        }

        private bool IsBetterFallback(
            CandidateEvaluation candidate,
            CandidateEvaluation best)
        {
            if (candidate.CollisionCount < best.CollisionCount)
            {
                return true;
            }

            if (candidate.CollisionCount > best.CollisionCount)
            {
                return false;
            }

            if (candidate.BoundaryCollisionCount <
                best.BoundaryCollisionCount)
            {
                return true;
            }

            if (candidate.BoundaryCollisionCount >
                best.BoundaryCollisionCount)
            {
                return false;
            }

            if (candidate.FirstContactTime >
                best.FirstContactTime + 0.0001f)
            {
                return true;
            }

            if (Mathf.Abs(
                    candidate.FirstContactTime -
                    best.FirstContactTime) > 0.0001f)
            {
                return false;
            }

            if (candidate.MinimumClearance >
                best.MinimumClearance + 0.0001f)
            {
                return true;
            }

            if (Mathf.Abs(
                    candidate.MinimumClearance -
                    best.MinimumClearance) > 0.0001f ||
                !hasPreviousDirection ||
                candidate.Direction.sqrMagnitude <= 0.0001f ||
                best.Direction.sqrMagnitude <= 0.0001f)
            {
                return false;
            }

            return Vector2.Dot(
                       candidate.Direction,
                       previousDirection) >
                   Vector2.Dot(
                       best.Direction,
                       previousDirection) +
                   0.0001f;
        }

        private float CandidateScore(
            CandidateEvaluation candidate,
            Vector2 direction,
            float speedScale)
        {
            var continuity = 0f;
            if (hasPreviousDirection &&
                previousDirection.sqrMagnitude > 0.0001f &&
                direction.sqrMagnitude > 0.0001f)
            {
                continuity =
                    Vector2.Dot(previousDirection, direction) * 0.35f;
            }

            return
                candidate.MinimumClearance * 2f +
                continuity +
                speedScale * 0.05f +
                Mathf.Clamp(
                    candidate.WallProbeClearance,
                    0f,
                    2f) *
                1.0f;
        }

        private void EnsureThreatCapacity(int count)
        {
            if (count <= threatRuntime.Length)
            {
                return;
            }

            System.Array.Resize(
                ref threatRuntime,
                Mathf.NextPowerOfTwo(count));
        }

        private static bool IsInsideBounds(
            Vector2 position,
            Bounds bounds,
            float margin)
        {
            return
                position.x >= bounds.min.x + margin &&
                position.x <= bounds.max.x - margin &&
                position.y >= bounds.min.y + margin &&
                position.y <= bounds.max.y - margin;
        }

        private static float BoundsClearance(
            Vector2 position,
            Bounds bounds)
        {
            return Mathf.Min(
                Mathf.Min(
                    position.x - bounds.min.x,
                    bounds.max.x - position.x),
                Mathf.Min(
                    position.y - bounds.min.y,
                    bounds.max.y - position.y));
        }

        private static bool IsSafe(CandidateEvaluation candidate)
        {
            return
                candidate.CollisionCount == 0 &&
                candidate.BoundaryCollisionCount == 0;
        }

        private static Vector2 Direction(float angle)
        {
            return (Vector2)Utils.DegreeToVector2(angle);
        }

        private static float DistancePointToSegment(
            Vector2 point,
            Vector2 from,
            Vector2 to)
        {
            var segment = to - from;
            var lengthSquared = segment.sqrMagnitude;
            if (lengthSquared <= 0.000001f)
            {
                return Vector2.Distance(point, from);
            }

            var t = Mathf.Clamp01(
                Vector2.Dot(point - from, segment) /
                lengthSquared);
            return Vector2.Distance(
                point,
                from + segment * t);
        }

        private struct CandidateEvaluation
        {
            internal Vector2 Direction;
            internal float SpeedScale;
            internal float FirstContactTime;
            internal float FirstBoundaryTime;
            internal float MinimumClearance;
            internal int CollisionCount;
            internal int BoundaryCollisionCount;
            internal int ThreatId;
            internal Vector2 EndPosition;
            internal float WallProbeClearance;
        }

        private struct AiThreatRuntime
        {
            internal AiEvasionThreat Snapshot;
            internal Vector2 Position;
            internal float Angle;
            internal float Speed;
            internal float TennisLifetime;
        }
    }
}
