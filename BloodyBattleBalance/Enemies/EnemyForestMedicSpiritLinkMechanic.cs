using BloodyBattleBalance.GameModes;
using HarmonyLib;
using System;
using System.Collections;
using System.Collections.Generic;
using System.Reflection;
using System.Runtime.CompilerServices;
using UnityEngine;

namespace BloodyBattleBalance.Enemies
{
    internal static class EnemyForestMedicSpiritLinkMechanic
    {
        private const string TargetName =
            "Enemy Forest Medic Summoner";
        private const int MaximumAdditionalTargets = 2;
        private const float LinkDuration = 6f;
        private const float OriginalLinkCooldown = 10f;
        private const float LinkCooldownReduction = 0.75f;
        private const float LinkCooldown =
            OriginalLinkCooldown *
            (1f - LinkCooldownReduction);
        private const float CastDuration = 0.65f;
        private const float CandidateScanInterval = 0.25f;
        private const float InitialDelayMin = 1.5f;
        private const float InitialDelayMax = 2.5f;
        private const float DirectDamageShare = 0.40f;
        private const float TransferDamageShare = 0.20f;

        private sealed class MedicState
        {
            internal float NextLinkAt;
            internal float NextCandidateScanAt;
            internal bool Casting;
            internal LinkGroup ActiveGroup;
        }

        internal sealed class LinkGroup
        {
            internal EnemySummoner Caster;
            internal Health[] Members;
            internal float ExpiresAt;
            internal bool Active = true;
            internal EnemyForestMedicSpiritLinkDisplay Display;
        }

        private sealed class DamageForwardState
        {
            internal LinkGroup Group;
            internal Health Target;
            internal float DirectShare;
            internal float TransferShare;
            internal float TotalDamage;
            internal float TotalAppliedDamage;
            internal int LivingMembers;
            internal float[] BeforeHp;
            internal GameObject Attacker;
            internal Vector3 AttackLocation;
        }

        private static readonly AccessTools.FieldRef<
            EnemySummoner,
            GameObject> TargetObject =
                AccessTools.FieldRefAccess<EnemySummoner, GameObject>(
                    "TargetObject");

        private static readonly AccessTools.FieldRef<
            EnemySummoner,
            float> FleeDelay =
                AccessTools.FieldRefAccess<EnemySummoner, float>(
                    "FleeDelay");

        private static readonly AccessTools.FieldRef<
            EnemySummoner,
            float> TeleportDelay =
                AccessTools.FieldRefAccess<EnemySummoner, float>(
                    "TeleportDelay");

        private static readonly AccessTools.FieldRef<
            EnemySummoner,
            float> HealDelay =
                AccessTools.FieldRefAccess<EnemySummoner, float>(
                    "HealDelay");

        private static readonly AccessTools.FieldRef<
            EnemySummoner,
            string> IdleAnimation =
                AccessTools.FieldRefAccess<EnemySummoner, string>(
                    "idleAnimation");

        private static readonly AccessTools.FieldRef<
            EnemySimpleGuardian,
            bool> GuardianIsMiniBoss =
                AccessTools.FieldRefAccess<EnemySimpleGuardian, bool>(
                    "isMiniBoss");

        private static readonly MethodInfo TeleportRoutineMethod =
            AccessTools.Method(
                typeof(EnemySummoner),
                "DoTeleport");

        private static readonly MethodInfo HealRoutineMethod =
            AccessTools.Method(
                typeof(EnemySummoner),
                "DoHealOthers");

        private static readonly MethodInfo FindTargetToHealMethod =
            AccessTools.Method(
                typeof(EnemySummoner),
                "FindTargetToHeal");

        private static readonly FieldInfo HealthOnHitField =
            AccessTools.Field(typeof(Health), "OnHit");

        private static readonly FieldInfo HealthOnHitEarlyField =
            AccessTools.Field(typeof(Health), "OnHitEarly");

        private static readonly ConditionalWeakTable<
            EnemySummoner,
            MedicState> MedicStates =
                new ConditionalWeakTable<
                    EnemySummoner,
                    MedicState>();

        private static readonly ConditionalWeakTable<
            Health,
            LinkGroup> LinkMembers =
                new ConditionalWeakTable<Health, LinkGroup>();

        private static readonly List<LinkGroup> ActiveGroups =
            new List<LinkGroup>(8);

        private static int sharedDamageDepth;

        private static bool IsEnabled =>
            Plugin.EnablePausedEnemyPrototypes &&
            BloodyBattleDifficulty.IsEnabled;

        internal static void Initialize()
        {
            Plugin.DebugLog(
                "[3B48.0] Forest Medic Spirit Link armed: " +
                "range=unlimited, " +
                $"duration={LinkDuration:F1}s, " +
                $"cooldown={LinkCooldown:F1}s, " +
                $"cooldownReduction={LinkCooldownReduction * 100f:F0}%, " +
                $"cast={CastDuration:F2}s, " +
                $"candidateScan={CandidateScanInterval:F2}s, " +
                $"initialDelay={InitialDelayMin:F1}-{InitialDelayMax:F1}s, " +
                $"directShare={DirectDamageShare:P0}, " +
                $"transferShareEach={TransferDamageShare:P0}, " +
                "maxMembers=3.");
        }

        internal static void SetDifficultyEnabled(bool enabled)
        {
            if (!enabled)
            {
                EndAllLinks("difficulty disabled");
                EnemyForestMedicSpiritLinkDisplay
                    .ReleaseOutlineShaderAsset();
            }
        }

        internal static void Shutdown()
        {
            EndAllLinks("plugin shutdown");
            EnemyForestMedicSpiritLinkDisplay
                .ReleaseOutlineShaderAsset();
        }

        private static MedicState GetState(
            EnemySummoner enemy)
        {
            return MedicStates.GetOrCreateValue(enemy);
        }

        private static string NormalizeTargetName(
            string rawName)
        {
            if (string.IsNullOrEmpty(rawName))
            {
                return string.Empty;
            }

            var name = rawName.Trim();
            if (name.StartsWith("[", StringComparison.Ordinal))
            {
                var closingBracket = name.IndexOf(
                    "] ",
                    StringComparison.Ordinal);
                if (closingBracket >= 0)
                {
                    name = name.Substring(closingBracket + 2);
                }
            }
            else if (name.StartsWith("#", StringComparison.Ordinal))
            {
                var firstSpace = name.IndexOf(' ');
                if (firstSpace > 1 &&
                    int.TryParse(
                        name.Substring(1, firstSpace - 1),
                        out _))
                {
                    name = name.Substring(firstSpace + 1);
                }
            }

            if (name.EndsWith(")", StringComparison.Ordinal))
            {
                var countStart = name.LastIndexOf(
                    " (",
                    StringComparison.Ordinal);
                if (countStart >= 0)
                {
                    var countText = name.Substring(
                        countStart + 2,
                        name.Length - countStart - 3);
                    var slash = countText.IndexOf('/');
                    if (slash > 0 &&
                        slash < countText.Length - 1 &&
                        int.TryParse(
                            countText.Substring(0, slash),
                            out _) &&
                        int.TryParse(
                            countText.Substring(slash + 1),
                            out _))
                    {
                        name = name.Substring(0, countStart);
                    }
                }
            }

            const string CloneSuffix = "(Clone)";
            if (name.EndsWith(CloneSuffix, StringComparison.Ordinal))
            {
                name = name
                    .Substring(0, name.Length - CloneSuffix.Length)
                    .TrimEnd();
            }

            return name;
        }

        private static bool IsTarget(EnemySummoner enemy)
        {
            return enemy != null &&
                NormalizeTargetName(enemy.gameObject.name) ==
                TargetName;
        }

        private static void StartOriginalRoutine(
            EnemySummoner enemy,
            MethodInfo method)
        {
            if (enemy == null || method == null)
            {
                return;
            }

            var routine = method.Invoke(enemy, null) as IEnumerator;
            if (routine != null)
            {
                enemy.StartCoroutine(routine);
            }
        }

        private static bool IsEligibleAlliedTarget(
            EnemySummoner caster,
            Health candidate)
        {
            if (caster == null ||
                candidate == null ||
                candidate == caster.health ||
                candidate.team != Health.Team.Team2 ||
                candidate.isPlayer ||
                candidate.isPlayerAlly ||
                candidate.IsCharmedEnemy ||
                candidate.InanimateObject ||
                candidate.GetComponentInParent<
                    BloodyBattleBalance.TestRoom.TestTrainingDummy>() !=
                    null ||
                !candidate.enabled ||
                candidate.CurrentHP <= 0f)
            {
                return false;
            }

            LinkGroup ignored;
            if (LinkMembers.TryGetValue(candidate, out ignored))
            {
                return false;
            }

            var unit = candidate.GetComponentInParent<UnitObject>();
            var guardian =
                unit != null
                    ? unit.GetComponent<EnemySimpleGuardian>()
                    : null;
            if (unit == null ||
                unit.IsBoss ||
                (guardian != null &&
                 GuardianIsMiniBoss(guardian)) ||
                candidate.GetComponentInParent<BossIntro>() != null ||
                candidate.GetComponentInParent<BreakableObject>() != null ||
                candidate.GetComponentInParent<BreakableDecorationObject>() !=
                    null ||
                candidate.GetComponentInParent<BreakableTile>() != null)
            {
                return false;
            }

            var distance = Vector2.Distance(
                caster.transform.position,
                candidate.transform.position);
            return caster.CheckLineOfSightOnTarget(
                candidate.gameObject,
                candidate.transform.position,
                distance);
        }

        private static List<Health> FindLinkTargets(
            EnemySummoner caster)
        {
            var candidates = new List<Health>(
                MaximumAdditionalTargets);
            for (var index = 0;
                 index < Health.team2.Count;
                 index++)
            {
                var candidate = Health.team2[index];
                if (!IsEligibleAlliedTarget(caster, candidate))
                {
                    continue;
                }

                var inserted = false;
                var candidateDistance = Vector2.SqrMagnitude(
                    candidate.transform.position -
                    caster.transform.position);
                for (var candidateIndex = 0;
                     candidateIndex < candidates.Count;
                     candidateIndex++)
                {
                    var currentDistance = Vector2.SqrMagnitude(
                        candidates[candidateIndex].transform.position -
                        caster.transform.position);
                    if (candidateDistance >= currentDistance)
                    {
                        continue;
                    }

                    candidates.Insert(candidateIndex, candidate);
                    inserted = true;
                    break;
                }

                if (!inserted)
                {
                    candidates.Add(candidate);
                }
                if (candidates.Count >
                    MaximumAdditionalTargets)
                {
                    candidates.RemoveAt(candidates.Count - 1);
                }
            }

            return candidates;
        }

        private static List<Health> TryPrepareLinkCast(
            EnemySummoner enemy)
        {
            if (!IsEnabled ||
                !IsTarget(enemy) ||
                enemy.health == null ||
                enemy.health.CurrentHP <= 0f)
            {
                return null;
            }

            var state = GetState(enemy);
            if (state.Casting ||
                state.ActiveGroup != null ||
                Time.time < state.NextLinkAt ||
                Time.time < state.NextCandidateScanAt)
            {
                return null;
            }

            state.NextCandidateScanAt =
                Time.time + CandidateScanInterval;
            var targets = FindLinkTargets(enemy);
            if (targets.Count == 0)
            {
                return null;
            }

            state.Casting = true;
            state.NextLinkAt = Time.time + LinkCooldown;
            Plugin.DebugLog(
                "[3B48.0] Spirit Link cast started: " +
                $"medic={enemy.name}, time={Time.time:F3}, " +
                $"targets={DescribeMembers(targets)}, " +
                $"cooldownUntil={state.NextLinkAt:F3}.");
            return targets;
        }

        private static IEnumerator CastSpiritLinkIE(
            EnemySummoner enemy,
            List<Health> targets)
        {
            if (enemy == null || targets == null)
            {
                yield break;
            }

            var state = GetState(enemy);
            enemy.ClearPaths();
            enemy.state.CURRENT_STATE =
                StateMachine.State.SignPostAttack;
            if (!string.IsNullOrEmpty(enemy.WarningVO))
            {
                AudioManager.Instance.PlayOneShot(
                    enemy.WarningVO,
                    enemy.transform.position);
            }
            if (enemy.summonParticles != null)
            {
                var main = enemy.summonParticles.main;
                main.startDelay = 0.35f;
                enemy.summonParticles.Play();
            }
            enemy.skeletonAnimation.AnimationState.SetAnimation(
                0,
                "summon",
                false);
            enemy.skeletonAnimation.AnimationState.AddAnimation(
                0,
                IdleAnimation(enemy),
                true,
                0f);

            var elapsed = 0f;
            while (elapsed < CastDuration)
            {
                if (!IsEnabled ||
                    enemy == null ||
                    !state.Casting)
                {
                    FinishInterruptedCast(enemy, state);
                    yield break;
                }

                if (enemy.simpleSpineFlash != null)
                {
                    enemy.simpleSpineFlash.FlashWhite(
                        elapsed / CastDuration);
                }
                elapsed +=
                    Time.deltaTime *
                    enemy.skeletonAnimation.timeScale;
                yield return null;
            }

            if (!IsEnabled ||
                enemy == null ||
                !state.Casting)
            {
                FinishInterruptedCast(enemy, state);
                yield break;
            }

            if (enemy.simpleSpineFlash != null)
            {
                enemy.simpleSpineFlash.FlashWhite(false, 0.5f);
            }
            state.Casting = false;

            var validTargets = new List<Health>(
                MaximumAdditionalTargets);
            for (var index = 0;
                 index < targets.Count;
                 index++)
            {
                if (IsEligibleNewMember(enemy, targets[index]))
                {
                    validTargets.Add(targets[index]);
                }
            }

            if (validTargets.Count == 0)
            {
                state.NextLinkAt =
                    Mathf.Min(
                        state.NextLinkAt,
                        Time.time + 2f);
                Plugin.DebugLog(
                    "[3B48.0] Spirit Link cast failed: " +
                    "no target remained eligible.");
                enemy.state.CURRENT_STATE =
                    StateMachine.State.Idle;
                enemy.StartCoroutine(MedicChaseIE(enemy));
                yield break;
            }

            BeginLink(enemy, validTargets);
            Plugin.DebugLog(
                "[3B48.0] Spirit Link cast completed: " +
                $"medic={enemy.name}, time={Time.time:F3}, " +
                $"members={DescribeMembers(validTargets)}.");
            enemy.state.CURRENT_STATE =
                StateMachine.State.Idle;
            enemy.StartCoroutine(MedicChaseIE(enemy));
        }

        private static bool IsEligibleNewMember(
            EnemySummoner caster,
            Health candidate)
        {
            return IsEligibleAlliedTarget(
                caster,
                candidate);
        }

        private static void FinishInterruptedCast(
            EnemySummoner enemy,
            MedicState state)
        {
            if (state != null)
            {
                state.Casting = false;
            }
            if (enemy == null)
            {
                return;
            }

            if (enemy.summonParticles != null)
            {
                enemy.summonParticles.Stop(
                    true,
                    ParticleSystemStopBehavior
                        .StopEmittingAndClear);
            }
            if (enemy.simpleSpineFlash != null)
            {
                enemy.simpleSpineFlash.FlashWhite(false);
            }
            if (enemy.state != null)
            {
                enemy.state.CURRENT_STATE =
                    StateMachine.State.Idle;
            }
            if (IsEnabled && enemy.gameObject.activeInHierarchy)
            {
                enemy.StartCoroutine(MedicChaseIE(enemy));
            }
        }

        private static void BeginLink(
            EnemySummoner caster,
            List<Health> additionalTargets)
        {
            var members = new List<Health>(
                MaximumAdditionalTargets + 1)
            {
                caster.health
            };
            for (var index = 0;
                 index < additionalTargets.Count &&
                 members.Count < MaximumAdditionalTargets + 1;
                 index++)
            {
                var target = additionalTargets[index];
                if (target != null &&
                    target.CurrentHP > 0f)
                {
                    members.Add(target);
                }
            }
            if (members.Count < 2)
            {
                return;
            }

            var group = new LinkGroup
            {
                Caster = caster,
                Members = members.ToArray(),
                ExpiresAt = Time.time + LinkDuration
            };
            ActiveGroups.Add(group);
            for (var index = 0;
                 index < group.Members.Length;
                 index++)
            {
                LinkMembers.Remove(group.Members[index]);
                LinkMembers.Add(group.Members[index], group);
            }

            var state = GetState(caster);
            state.ActiveGroup = group;
            var display =
                caster.GetComponent<
                    EnemyForestMedicSpiritLinkDisplay>();
            if (display == null)
            {
                display = caster.gameObject.AddComponent<
                    EnemyForestMedicSpiritLinkDisplay>();
            }
            group.Display = display;
            display.Bind(group);

            Plugin.DebugLog(
                "[3B48.0] Spirit Link formed: " +
                $"medic={caster.name}, members={members.Count}, " +
                $"time={Time.time:F3}, " +
                $"duration={LinkDuration:F1}s, " +
                $"memberState={DescribeMembers(members)}, " +
                $"expiresAt={group.ExpiresAt:F3}" +
                ".");
        }

        internal static bool ValidateGroup(LinkGroup group)
        {
            if (group == null ||
                !group.Active ||
                !IsEnabled ||
                group.Caster == null)
            {
                return false;
            }

            if (Time.time >= group.ExpiresAt)
            {
                EndGroup(group, "duration expired");
                return false;
            }

            PruneDeadMembers(group);
            if (!group.Active)
            {
                return false;
            }

            for (var index = 1;
                 index < group.Members.Length;
                 index++)
            {
                var member = group.Members[index];
                if (member == null || member.CurrentHP <= 0f)
                {
                    continue;
                }

                var distance = Vector2.Distance(
                    group.Caster.transform.position,
                    member.transform.position);
                if (!group.Caster.CheckLineOfSightOnTarget(
                        member.gameObject,
                        member.transform.position,
                        distance))
                {
                    EndGroup(group, "line of sight broken");
                    return false;
                }
            }

            return group.Active;
        }

        private static void PruneDeadMembers(LinkGroup group)
        {
            if (group == null || !group.Active)
            {
                return;
            }

            if (group.Caster == null ||
                group.Caster.health == null ||
                group.Caster.health.CurrentHP <= 0f)
            {
                EndGroup(group, "medic died");
                return;
            }

            var aliveMembers = 0;
            for (var index = 0;
                 index < group.Members.Length;
                 index++)
            {
                var member = group.Members[index];
                if (member == null || member.CurrentHP <= 0f)
                {
                    if (member != null)
                    {
                        LinkMembers.Remove(member);
                    }
                    continue;
                }
                aliveMembers++;
            }

            if (aliveMembers < 2)
            {
                EndGroup(group, "not enough living members");
            }
        }

        internal static void EndGroup(
            LinkGroup group,
            string reason)
        {
            if (group == null || !group.Active)
            {
                return;
            }

            group.Active = false;
            ActiveGroups.Remove(group);
            for (var index = 0;
                 index < group.Members.Length;
                 index++)
            {
                if (group.Members[index] != null)
                {
                    LinkMembers.Remove(group.Members[index]);
                }
            }

            if (group.Caster != null)
            {
                var state = GetState(group.Caster);
                if (state.ActiveGroup == group)
                {
                    state.ActiveGroup = null;
                }
            }

            var display = group.Display;
            group.Display = null;
            if (display != null)
            {
                display.Detach();
            }

            Plugin.DebugLog(
                "[3B48.0] Spirit Link ended: " +
                $"reason={reason}, " +
                $"medic=" +
                $"{(group.Caster != null ? group.Caster.name : "<none>")}, " +
                $"time={Time.time:F3}, " +
                $"memberState={DescribeMembers(group.Members)}" +
                ".");
        }

        private static void EndAllLinks(string reason)
        {
            var groups = new List<LinkGroup>(ActiveGroups);
            for (var index = 0;
                 index < groups.Count;
                 index++)
            {
                EndGroup(groups[index], reason);
            }
            ActiveGroups.Clear();
        }

        private static void CancelForMedic(
            EnemySummoner enemy,
            string reason)
        {
            if (enemy == null)
            {
                return;
            }

            var state = GetState(enemy);
            state.Casting = false;
            if (state.ActiveGroup != null)
            {
                EndGroup(state.ActiveGroup, reason);
            }
        }

        private static IEnumerator MedicChaseIE(
            EnemySummoner enemy)
        {
            if (enemy == null)
            {
                yield break;
            }

            enemy.state.CURRENT_STATE =
                StateMachine.State.Idle;
            while (enemy != null &&
                   enemy.gameObject.activeInHierarchy)
            {
                if (!IsEnabled)
                {
                    yield break;
                }

                var target =
                    PlayerFarming.FindClosestPlayer(
                        enemy.transform.position);
                if (target == null)
                {
                    yield return null;
                    continue;
                }

                TargetObject(enemy) = target.gameObject;
                enemy.state.facingAngle = Utils.GetAngle(
                    enemy.transform.position,
                    target.transform.position);
                var distance = Vector3.Distance(
                    target.transform.position,
                    enemy.transform.position);
                FleeDelay(enemy) -=
                    Time.deltaTime *
                    enemy.skeletonAnimation.timeScale;
                TeleportDelay(enemy) -=
                    Time.deltaTime *
                    enemy.skeletonAnimation.timeScale;
                if ((FleeDelay(enemy) < 0f &&
                     distance < enemy.TeleportFleeRadius) ||
                    TeleportDelay(enemy) < 0f)
                {
                    FleeDelay(enemy) =
                        enemy.TeleportFleeDelayMax;
                    TeleportDelay(enemy) = UnityEngine.Random.Range(
                        enemy.TeleportDelayMin,
                        enemy.TeleportDelayMax);
                    yield return enemy.StartCoroutine(
                        (IEnumerator)TeleportRoutineMethod.Invoke(
                            enemy,
                            null));
                }

                var linkTargets =
                    TryPrepareLinkCast(enemy);
                if (linkTargets != null)
                {
                    enemy.StopAllCoroutines();
                    enemy.StartCoroutine(
                        CastSpiritLinkIE(
                            enemy,
                            linkTargets));
                    yield break;
                }

                if (enemy.HealOthers &&
                    (HealDelay(enemy) -=
                        Time.deltaTime *
                        enemy.skeletonAnimation.timeScale) < 0f &&
                    Health.team2.Count > 1)
                {
                    HealDelay(enemy) =
                        UnityEngine.Random.Range(3f, 4f);
                    LogHealSchedule(enemy);
                    StartHealObservation(enemy);
                    enemy.StopAllCoroutines();
                    StartOriginalRoutine(
                        enemy,
                        HealRoutineMethod);
                    yield break;
                }

                yield return null;
            }
        }

        private static bool IsPlayerDamage(
            GameObject attacker)
        {
            if (attacker == null)
            {
                return false;
            }

            if (attacker.GetComponent<PlayerFarming>() != null ||
                attacker.GetComponentInParent<PlayerFarming>() != null)
            {
                return true;
            }

            var spellOwnership =
                attacker.GetComponent<ISpellOwning>();
            var owner = spellOwnership != null
                ? spellOwnership.GetOwner()
                : null;
            return owner != null &&
                (owner.GetComponent<PlayerFarming>() != null ||
                 owner.GetComponentInParent<PlayerFarming>() != null);
        }

        private static bool IsShareableAttack(
            Health.AttackTypes attackType,
            Health.AttackFlags attackFlags)
        {
            if (attackFlags.HasFlag(
                    Health.AttackFlags.ForceKill) ||
                attackFlags.HasFlag(
                    Health.AttackFlags.NonLethal))
            {
                return false;
            }

            switch (attackType)
            {
                case Health.AttackTypes.Melee:
                case Health.AttackTypes.Heavy:
                case Health.AttackTypes.Projectile:
                case Health.AttackTypes.Bullet:
                case Health.AttackTypes.NoKnockBack:
                    return true;
                default:
                    return false;
            }
        }

        private static int CountLivingMembers(
            LinkGroup group)
        {
            if (group == null || !group.Active)
            {
                return 0;
            }

            var count = 0;
            for (var index = 0;
                 index < group.Members.Length;
                 index++)
            {
                var member = group.Members[index];
                if (member != null && member.CurrentHP > 0f)
                {
                    count++;
                }
            }
            return count;
        }

        private static void ForwardSharedDamage(
            Health source,
            DamageForwardState state)
        {
            if (state == null ||
                source == null ||
                state.Group == null ||
                !state.Group.Active)
            {
                return;
            }

            sharedDamageDepth++;
            try
            {
                for (var index = 0;
                     index < state.Group.Members.Length;
                     index++)
                {
                    var target =
                        state.Group.Members[index];
                    if (target == null ||
                        target == source ||
                        target.CurrentHP <= 0f ||
                        !state.Group.Active)
                    {
                        continue;
                    }

                    DealSharedDamageWithoutReaction(
                        target,
                        state.TransferShare,
                        state.Attacker,
                        state.AttackLocation);
                }
            }
            finally
            {
                sharedDamageDepth--;
                if (state.Group != null &&
                    state.Group.Active)
                {
                    PruneDeadMembers(state.Group);
                }
            }
        }

        private static void LogSharedDamage(
            DamageForwardState state)
        {
            if (state == null || state.Group == null)
            {
                return;
            }

            var before = new List<string>();
            var after = new List<string>();
            for (var index = 0;
                 index < state.Group.Members.Length;
                 index++)
            {
                var member = state.Group.Members[index];
                var beforeHp = state.BeforeHp != null &&
                    index < state.BeforeHp.Length
                        ? state.BeforeHp[index]
                        : 0f;
                before.Add(
                    $"{(member != null ? member.name : "<destroyed>")}=" +
                    $"{beforeHp:F2}");
                after.Add(
                    $"{(member != null ? member.name : "<destroyed>")}=" +
                    $"{(member != null ? member.CurrentHP : 0f):F2}");
            }

            Plugin.DebugLog(
                "[3B48.0] Spirit Link damage split: " +
                $"target={(state.Target != null ? state.Target.name : "<destroyed>")}, " +
                $"attacker={(state.Attacker != null ? state.Attacker.name : "<none>")}, " +
                $"total={state.TotalDamage:F3}, " +
                $"direct={state.DirectShare:F3}, " +
                $"transferEach={state.TransferShare:F3}, " +
                $"teamTotal={state.TotalAppliedDamage:F3}, " +
                $"livingMembers={state.LivingMembers}, " +
                $"time={Time.time:F3}, " +
                $"hpBefore=[{string.Join(", ", before.ToArray())}], " +
                $"hpAfter=[{string.Join(", ", after.ToArray())}], " +
                $"active={state.Group.Active}.");
        }

        private static string DescribeMembers(
            IEnumerable<Health> members)
        {
            var descriptions = new List<string>();
            if (members != null)
            {
                foreach (var member in members)
                {
                    if (member == null)
                    {
                        descriptions.Add("<destroyed>");
                        continue;
                    }

                    descriptions.Add(
                        $"{member.name}[hp={member.CurrentHP:F2}/" +
                        $"{member.totalHP:F2}," +
                        $"pos={member.transform.position.x:F2}," +
                        $"{member.transform.position.y:F2}]");
                }
            }
            return descriptions.Count > 0
                ? string.Join("; ", descriptions.ToArray())
                : "<none>";
        }

        private static void LogHealSchedule(
            EnemySummoner enemy)
        {
            Health target = null;
            try
            {
                target = FindTargetToHealMethod != null
                    ? FindTargetToHealMethod.Invoke(
                        enemy,
                        null) as Health
                    : null;
            }
            catch (Exception exception)
            {
                Debug.LogWarning(
                    "[3B48.0] Could not inspect native heal target: " +
                    exception);
            }

            Plugin.DebugLog(
                "[3B48.0] Native heal scheduled: " +
                $"medic={enemy.name}, time={Time.time:F3}, " +
                $"healDelay={HealDelay(enemy):F3}, " +
                $"targetState={DescribeMembers(new[] { target })}.");
        }

        private static void StartHealObservation(
            EnemySummoner enemy)
        {
            if (enemy == null)
            {
                return;
            }

            var observer =
                enemy.GetComponent<
                    EnemyForestMedicHealLogObserver>();
            if (observer == null)
            {
                observer = enemy.gameObject.AddComponent<
                    EnemyForestMedicHealLogObserver>();
            }
            observer.Observe(enemy);
        }

        private static void DealSharedDamageWithoutReaction(
            Health target,
            float damage,
            GameObject attacker,
            Vector3 attackLocation)
        {
            if (target == null ||
                damage <= 0f ||
                target.CurrentHP <= 0f)
            {
                return;
            }

            var onHit = HealthOnHitField.GetValue(target);
            var onHitEarly =
                HealthOnHitEarlyField.GetValue(target);
            var onHitCallback = target.OnHitCallback;
            var impactOnHit = target.ImpactOnHit;
            var bloodOnHit = target.BloodOnHit;
            var screenshakeOnHit = target.ScreenshakeOnHit;
            var screenshakeOnDie = target.ScreenshakeOnDie;

            try
            {
                HealthOnHitField.SetValue(target, null);
                HealthOnHitEarlyField.SetValue(target, null);
                target.OnHitCallback = null;
                target.ImpactOnHit = false;
                target.BloodOnHit = false;
                target.ScreenshakeOnHit = false;
                target.ScreenshakeOnDie = false;

                target.DealDamage(
                    damage,
                    attacker,
                    attackLocation,
                    false,
                    Health.AttackTypes.NoReaction,
                    true,
                    Health.AttackFlags.DoesntChargeRelics);
            }
            finally
            {
                HealthOnHitField.SetValue(target, onHit);
                HealthOnHitEarlyField.SetValue(
                    target,
                    onHitEarly);
                target.OnHitCallback = onHitCallback;
                target.ImpactOnHit = impactOnHit;
                target.BloodOnHit = bloodOnHit;
                target.ScreenshakeOnHit = screenshakeOnHit;
                target.ScreenshakeOnDie = screenshakeOnDie;
                if (target.CurrentHP > 0f)
                {
                    target.DisplayHPBar();
                }
            }
        }

        [HarmonyPatch(
            typeof(Health),
            nameof(Health.DealDamage))]
        private static class SharedDamagePatch
        {
            [HarmonyPriority(Priority.Last)]
            private static void Prefix(
                Health __instance,
                GameObject Attacker,
                ref float Damage,
                Vector3 AttackLocation,
                bool dealDamageImmediately,
                Health.AttackTypes AttackType,
                Health.AttackFlags AttackFlags,
                out DamageForwardState __state)
            {
                __state = null;
                if (!IsEnabled ||
                    sharedDamageDepth > 0 ||
                    __instance == null ||
                    __instance.team != Health.Team.Team2 ||
                    !dealDamageImmediately ||
                    Damage <= 0f ||
                    !IsPlayerDamage(Attacker) ||
                    !IsShareableAttack(
                        AttackType,
                        AttackFlags))
                {
                    return;
                }

                LinkGroup group;
                if (!LinkMembers.TryGetValue(
                        __instance,
                        out group) ||
                    group == null ||
                    !group.Active)
                {
                    return;
                }

                var livingMembers = CountLivingMembers(group);
                if (livingMembers < 2)
                {
                    return;
                }

                var totalDamage = Damage;
                var directShare =
                    totalDamage * DirectDamageShare;
                var transferShare =
                    totalDamage * TransferDamageShare;
                var beforeHp = new float[group.Members.Length];
                for (var index = 0;
                     index < group.Members.Length;
                     index++)
                {
                    beforeHp[index] =
                        group.Members[index] != null
                            ? group.Members[index].CurrentHP
                            : 0f;
                }
                __state = new DamageForwardState
                {
                    Group = group,
                    Target = __instance,
                    DirectShare = directShare,
                    TransferShare = transferShare,
                    TotalDamage = totalDamage,
                    TotalAppliedDamage =
                        directShare +
                        transferShare *
                        (livingMembers - 1),
                    LivingMembers = livingMembers,
                    BeforeHp = beforeHp,
                    Attacker = Attacker,
                    AttackLocation = AttackLocation
                };
                Damage = directShare;
            }

            private static void Postfix(
                bool __result,
                DamageForwardState __state)
            {
                if (!__result || __state == null)
                {
                    return;
                }
                ForwardSharedDamage(
                    __state.Target,
                    __state);
                LogSharedDamage(__state);
            }
        }

        [HarmonyPatch(
            typeof(EnemySummoner),
            "ChasePlayer")]
        private static class ChasePlayerPatch
        {
            private static bool Prefix(
                EnemySummoner __instance,
                ref IEnumerator __result)
            {
                if (!IsEnabled || !IsTarget(__instance))
                {
                    return true;
                }

                __result = MedicChaseIE(__instance);
                return false;
            }
        }

        [HarmonyPatch(
            typeof(EnemySummoner),
            nameof(EnemySummoner.OnEnable))]
        private static class OnEnablePatch
        {
            private static void Postfix(
                EnemySummoner __instance)
            {
                if (!IsTarget(__instance))
                {
                    return;
                }

                CancelForMedic(
                    __instance,
                    "object enabled");
                var state = GetState(__instance);
                state.Casting = false;
                state.NextLinkAt =
                    Time.time +
                    UnityEngine.Random.Range(
                        InitialDelayMin,
                        InitialDelayMax);
                state.NextCandidateScanAt = 0f;
            }
        }

        [HarmonyPatch(
            typeof(EnemySummoner),
            nameof(EnemySummoner.OnDisable))]
        private static class OnDisablePatch
        {
            private static void Postfix(
                EnemySummoner __instance)
            {
                if (IsTarget(__instance))
                {
                    CancelForMedic(
                        __instance,
                        "medic disabled");
                }
            }
        }

        [HarmonyPatch(
            typeof(EnemySummoner),
            nameof(EnemySummoner.OnDie))]
        private static class OnDiePatch
        {
            private static void Prefix(
                EnemySummoner __instance)
            {
                if (IsTarget(__instance))
                {
                    CancelForMedic(
                        __instance,
                        "medic died");
                }
            }
        }

        [HarmonyPatch(
            typeof(EnemySummoner),
            nameof(EnemySummoner.OnHit))]
        private static class OnHitPatch
        {
            private static void Prefix(
                EnemySummoner __instance)
            {
                if (!IsTarget(__instance))
                {
                    return;
                }

                var state = GetState(__instance);
                if (!state.Casting)
                {
                    return;
                }

                state.Casting = false;
                if (__instance.summonParticles != null)
                {
                    __instance.summonParticles.Stop(
                        true,
                        ParticleSystemStopBehavior
                            .StopEmittingAndClear);
                }
                if (__instance.simpleSpineFlash != null)
                {
                    __instance.simpleSpineFlash.FlashWhite(false);
                }
                Plugin.DebugLog(
                    "[3B48.0] Spirit Link cast interrupted: " +
                    $"medic={__instance.name}, time={Time.time:F3}.");
            }
        }
    }
}
