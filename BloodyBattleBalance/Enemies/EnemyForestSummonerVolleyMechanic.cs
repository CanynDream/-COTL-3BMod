using BloodyBattleBalance.GameModes;
using HarmonyLib;
using Spine;
using System;
using System.Collections;
using System.Collections.Generic;
using System.Reflection;
using System.Runtime.CompilerServices;
using UnityEngine;
using UnityEngine.AddressableAssets;
using UnityEngine.ResourceManagement.AsyncOperations;

namespace BloodyBattleBalance.Enemies
{
    internal static class EnemyForestSummonerVolleyMechanic
    {
        private const string TargetName =
            "Enemy Forest Summoner";
        private const string ArcherGuid =
            "0b0dabbb6686d49aa8d9d11bb6a583b6";
        private const string ScoutGuid =
            "13b1893a8ed29450e90ab2c7e1435ca1";
        private const string SwordsmanGuid =
            "d8077aaa407824ce98a70d92f5753bc8";
        private const int AddedSwordsmanEntries = 2;
        private const int MaximumSummoned = 4;
        private const float SideArrowOffsetDegrees = 30f;
        private const float MinimumSlotSpacing = 1.5f;

        private sealed class SummonSlot
        {
            internal int Index;
            internal AssetReferenceGameObject Entry;
            internal Health Occupant;
            internal bool Pending;
            internal Vector3 SpawnPosition;
            internal bool HasSpawnPosition;
        }

        private sealed class SummonSlotsState
        {
            internal SummonSlot[] Slots;
        }

        private sealed class SummonRequest
        {
            internal EnemySummoner Enemy;
            internal SummonSlot Slot;
            internal AssetReferenceGameObject Entry;
            internal Vector3 Position;
        }

        private static readonly AccessTools.FieldRef<
            EnemySummoner,
            GameObject> TargetObject =
                AccessTools.FieldRefAccess<EnemySummoner, GameObject>(
                    "TargetObject");

        private static readonly AccessTools.FieldRef<
            EnemySummoner,
            int> SummonedCount =
                AccessTools.FieldRefAccess<EnemySummoner, int>(
                    "SummonedCount");

        private static readonly AccessTools.FieldRef<
            EnemySummoner,
            float> SummonDelay =
                AccessTools.FieldRefAccess<EnemySummoner, float>(
                    "SummonDelay");

        private static readonly AccessTools.FieldRef<
            EnemySummoner,
            float> FireBallDelay =
                AccessTools.FieldRefAccess<EnemySummoner, float>(
                    "FireBallDelay");

        private static readonly AccessTools.FieldRef<
            EnemySummoner,
            float> MortarDelay =
                AccessTools.FieldRefAccess<EnemySummoner, float>(
                    "MortarDelay");

        private static readonly AccessTools.FieldRef<
            EnemySummoner,
            float> HealDelay =
                AccessTools.FieldRefAccess<EnemySummoner, float>(
                    "HealDelay");

        private static readonly AccessTools.FieldRef<
            EnemySummoner,
            float> TeleportDelay =
                AccessTools.FieldRefAccess<EnemySummoner, float>(
                    "TeleportDelay");

        private static readonly AccessTools.FieldRef<
            EnemySummoner,
            float> FleeDelay =
                AccessTools.FieldRefAccess<EnemySummoner, float>(
                    "FleeDelay");

        private static readonly AccessTools.FieldRef<
            EnemySummoner,
            string> IdleAnimation =
                AccessTools.FieldRefAccess<EnemySummoner, string>(
                    "idleAnimation");

        private static readonly MethodInfo NativeChasePlayerMethod =
            AccessTools.Method(
                typeof(EnemySummoner),
                "ChasePlayer");

        private static readonly ConditionalWeakTable<
            EnemySummoner,
            AssetReferenceGameObject[]> OriginalEnemyLists =
                new ConditionalWeakTable<
                    EnemySummoner,
                    AssetReferenceGameObject[]>();

        private static readonly ConditionalWeakTable<
            EnemySummoner,
            SummonSlotsState> SummonSlots =
                new ConditionalWeakTable<
                    EnemySummoner,
                    SummonSlotsState>();

        private static readonly HashSet<EnemySummoner>
            ActiveSummoners =
                new HashSet<EnemySummoner>();

        private static readonly HashSet<Projectile>
            ActiveVolleyProjectiles =
                new HashSet<Projectile>();

        private static bool initialized;
        private static bool allowNativeChase;

        private static bool IsEnabled =>
            BloodyBattleDifficulty.IsEnabled;

        internal static void Initialize()
        {
            initialized = true;
            Debug.Log(
                "[3B49.0] Forest Summoner volley armed: " +
                $"target={TargetName}, " +
                $"summonEntry=Enemy Forest Swordsman x" +
                $"{AddedSwordsmanEntries}, " +
                $"maximumSummoned={MaximumSummoned}, " +
                $"arrows=3, sideOffset={SideArrowOffsetDegrees:F0}deg.");
        }

        internal static void SetDifficultyEnabled(bool enabled)
        {
            if (!initialized)
            {
                return;
            }

            if (enabled)
            {
                foreach (var health in Health.team2)
                {
                    var summoner =
                        health != null
                            ? health.GetComponent<EnemySummoner>()
                            : null;
                    if (ShouldApply(summoner))
                    {
                        ApplyEnemyList(summoner);
                    }
                }
                return;
            }

            ClearRuntimeObjects("difficulty disabled");
        }

        internal static void Shutdown()
        {
            initialized = false;
            ClearRuntimeObjects("plugin shutdown");
        }

        private static bool ShouldApply(EnemySummoner enemy)
        {
            return IsEnabled &&
                enemy != null &&
                enemy.health != null &&
                string.Equals(
                    NormalizeTargetName(enemy.gameObject.name),
                    TargetName,
                    StringComparison.Ordinal);
        }

        private static bool ShouldContinueEnhanced(
            EnemySummoner enemy)
        {
            return IsEnabled &&
                enemy != null &&
                enemy.health != null &&
                enemy.health.CurrentHP > 0f &&
                string.Equals(
                    NormalizeTargetName(enemy.gameObject.name),
                    TargetName,
                    StringComparison.Ordinal);
        }

        private static void ApplyEnemyList(EnemySummoner enemy)
        {
            if (enemy.EnemyList == null ||
                !OriginalEnemyLists.TryGetValue(
                    enemy,
                    out var original))
            {
                original = enemy.EnemyList;
                if (original == null)
                {
                    original = new AssetReferenceGameObject[0];
                }
                else
                {
                    original =
                        (AssetReferenceGameObject[])original.Clone();
                }
                OriginalEnemyLists.Remove(enemy);
                OriginalEnemyLists.Add(enemy, original);
            }

            var enhanced = new AssetReferenceGameObject[
                original.Length + AddedSwordsmanEntries];
            Array.Copy(original, enhanced, original.Length);
            for (var index = original.Length;
                index < enhanced.Length;
                index++)
            {
                enhanced[index] =
                    new AssetReferenceGameObject(SwordsmanGuid);
            }
            enemy.EnemyList = enhanced;
            SummonSlots.Remove(enemy);
            SummonSlots.Add(
                enemy,
                new SummonSlotsState
                {
                    Slots = new[]
                    {
                        new SummonSlot
                        {
                            Index = 0,
                            Entry = new AssetReferenceGameObject(
                                ArcherGuid)
                        },
                        new SummonSlot
                        {
                            Index = 1,
                            Entry = new AssetReferenceGameObject(
                                ScoutGuid)
                        },
                        new SummonSlot
                        {
                            Index = 2,
                            Entry = new AssetReferenceGameObject(
                                SwordsmanGuid)
                        },
                        new SummonSlot
                        {
                            Index = 3,
                            Entry = new AssetReferenceGameObject(
                                SwordsmanGuid)
                        }
                    }
                });
            ActiveSummoners.Add(enemy);

            Debug.Log(
                "[3B49.0] Forest Summoner queue armed: " +
                $"enemy={enemy.name}, " +
                $"entries={enhanced.Length}, " +
                "slots=Archer,Scout,Swordsman,Swordsman, " +
                $"addedSwordsmen={AddedSwordsmanEntries}, " +
                $"maximumSummoned={MaximumSummoned}.");
        }

        private static SummonSlot ReserveEmptySummonSlot(
            EnemySummoner enemy)
        {
            if (!SummonSlots.TryGetValue(enemy, out var state) ||
                state.Slots == null)
            {
                return null;
            }

            foreach (var slot in state.Slots)
            {
                if (!slot.Pending && slot.Occupant == null)
                {
                    slot.Pending = true;
                    return slot;
                }
            }
            return null;
        }

        private static void RestoreEnemyList(EnemySummoner enemy)
        {
            if (enemy == null)
            {
                return;
            }

            if (OriginalEnemyLists.TryGetValue(
                enemy,
                out var original))
            {
                enemy.EnemyList = original;
                OriginalEnemyLists.Remove(enemy);
            }
            SummonSlots.Remove(enemy);
            ActiveSummoners.Remove(enemy);
        }

        private static IEnumerator ChasePlayerWithFourSummons(
            EnemySummoner enemy)
        {
            enemy.state.CURRENT_STATE =
                StateMachine.State.Idle;
            while (true)
            {
                if (!ShouldContinueEnhanced(enemy))
                {
                    ResumeNativeChasePlayer(enemy);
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
                var scale = enemy.skeletonAnimation.timeScale;

                FleeDelay(enemy) -= Time.deltaTime * scale;
                TeleportDelay(enemy) -= Time.deltaTime * scale;
                if ((FleeDelay(enemy) < 0f &&
                        distance < enemy.TeleportFleeRadius) ||
                    TeleportDelay(enemy) < 0f)
                {
                    if (FleeDelay(enemy) < 0f &&
                        distance < enemy.TeleportFleeRadius)
                    {
                        FireBallDelay(enemy) =
                            UnityEngine.Random.Range(0f, 1f);
                        SummonDelay(enemy) =
                            UnityEngine.Random.Range(0f, 1f);
                    }
                    FleeDelay(enemy) =
                        enemy.TeleportFleeDelayMax;
                    TeleportDelay(enemy) =
                        UnityEngine.Random.Range(
                            enemy.TeleportDelayMin,
                            enemy.TeleportDelayMax);
                    yield return enemy.StartCoroutine(
                        InvokePrivateRoutine(
                            enemy,
                            "DoTeleport"));
                }

                if (enemy.Summon &&
                    (SummonDelay(enemy) -=
                        Time.deltaTime * scale) < 0f &&
                    SummonedCount(enemy) < MaximumSummoned)
                {
                    enemy.StopAllCoroutines();
                    enemy.StartCoroutine(
                        DoSummonWithQueue(enemy));
                    yield break;
                }

                if (enemy.FireBalls &&
                    (FireBallDelay(enemy) -=
                        Time.deltaTime * scale) < 0f)
                {
                    enemy.StopAllCoroutines();
                    FireBallDelay(enemy) =
                        UnityEngine.Random.Range(2f, 3f);
                    enemy.StartCoroutine(
                        InvokePrivateRoutine(
                            enemy,
                            "DoThrowFireBall"));
                    yield break;
                }

                if (enemy.Mortar &&
                    (MortarDelay(enemy) -=
                        Time.deltaTime * scale) < 0f)
                {
                    enemy.StopAllCoroutines();
                    MortarDelay(enemy) =
                        UnityEngine.Random.Range(3f, 5f);
                    enemy.StartCoroutine(
                        InvokePrivateRoutine(
                            enemy,
                            "DoThrowMortar"));
                    yield break;
                }

                if (enemy.HealOthers &&
                    (HealDelay(enemy) -=
                        Time.deltaTime * scale) < 0f &&
                    Health.team2.Count > 1)
                {
                    enemy.StopAllCoroutines();
                    HealDelay(enemy) =
                        UnityEngine.Random.Range(3f, 4f);
                    enemy.StartCoroutine(
                        InvokePrivateRoutine(
                            enemy,
                            "DoHealOthers"));
                    yield break;
                }

                yield return null;
            }
        }

        private static IEnumerator DoSummonWithQueue(
            EnemySummoner enemy)
        {
            enemy.ClearPaths();
            var refillBudget = enemy.NumToSpawn;
            var target = TargetObject(enemy);
            if (target == null)
            {
                target =
                    PlayerFarming.FindClosestPlayerGameObject(
                        enemy.transform.position);
                if (target != null)
                {
                    TargetObject(enemy) = target;
                }
            }
            var summonFacing = target != null
                ? Utils.GetAngle(
                    enemy.transform.position,
                    target.transform.position)
                : enemy.state.facingAngle;
            while (refillBudget > 0)
            {
                var slot = ReserveEmptySummonSlot(enemy);
                if (slot == null)
                {
                    break;
                }

                var spawnEntry = slot.Entry;
                if (spawnEntry == null)
                {
                    slot.Pending = false;
                    Debug.LogError(
                        "[3B49.0] Summon slot has no entry: " +
                        $"slot={slot.Index}.");
                    break;
                }

                if (!string.IsNullOrEmpty(enemy.WarningVO))
                {
                    AudioManager.Instance.PlayOneShot(
                        enemy.WarningVO,
                        enemy.transform.position);
                }

                var summonMain = enemy.summonParticles.main;
                summonMain.startDelay = 1.5f;
                enemy.summonParticles.Play();
                enemy.skeletonAnimation.AnimationState.SetAnimation(
                    0,
                    "summon",
                    false);
                enemy.skeletonAnimation.AnimationState.AddAnimation(
                    0,
                    IdleAnimation(enemy),
                    true,
                    0f);

                var position = ResolveSlotSpawnPosition(
                    enemy,
                    summonFacing,
                    slot.Index);
                BeginSummonRequest(
                    enemy,
                    slot,
                    spawnEntry,
                    position);
                SummonDelay(enemy) = 4f;

                var elapsed = 0f;
                while (elapsed < 1.6f)
                {
                    elapsed +=
                        Time.deltaTime *
                        enemy.skeletonAnimation.timeScale;
                    yield return null;
                }
                refillBudget--;
            }

            enemy.StopAllCoroutines();
            enemy.StartCoroutine(
                ChasePlayerWithFourSummons(enemy));
        }

        private static void BeginSummonRequest(
            EnemySummoner enemy,
            SummonSlot slot,
            AssetReferenceGameObject entry,
            Vector3 position)
        {
            SummonedCount(enemy)++;
            Health.team2.Add(null);
            Interaction_Chest.Instance?.Enemies.Add(null);
            var request = new SummonRequest
            {
                Enemy = enemy,
                Slot = slot,
                Entry = entry,
                Position = position
            };
            slot.SpawnPosition = position;
            slot.HasSpawnPosition = true;
            Addressables_wrapper.InstantiateAsync(
                request.Entry,
                request.Position,
                Quaternion.identity,
                request.Enemy.transform.parent,
                handle => CompleteSummonRequest(
                    request,
                    handle));
        }

        private static void CompleteSummonRequest(
            SummonRequest request,
            AsyncOperationHandle<GameObject> handle)
        {
            if (Health.team2.Contains(null))
            {
                Health.team2.Remove(null);
                Interaction_Chest.Instance?.Enemies.Remove(null);
            }

            var enemy = request.Enemy;
            var slot = request.Slot;
            if (handle.Result == null)
            {
                slot.Pending = false;
                slot.HasSpawnPosition = false;
                SummonedCount(enemy) =
                    Mathf.Max(0, SummonedCount(enemy) - 1);
                Debug.LogError(
                    "[3B49.0] Summoned enemy failed: " +
                    $"slot={slot.Index}, " +
                    $"asset={request.Entry.AssetGUID}.");
                return;
            }

            var spawned = handle.Result;
            spawned.transform.position = request.Position;
            EnemySpawner.CreateWithAndInitInstantiatedEnemy(
                request.Position,
                spawned.transform.parent,
                spawned);
            spawned.SetActive(false);
            var spawnedHealth = spawned.GetComponent<Health>();
            if (spawnedHealth == null)
            {
                slot.Pending = false;
                slot.HasSpawnPosition = false;
                SummonedCount(enemy) =
                    Mathf.Max(0, SummonedCount(enemy) - 1);
                Debug.LogError(
                    "[3B49.0] Summoned enemy has no Health: " +
                    $"slot={slot.Index}, " +
                    $"asset={request.Entry.AssetGUID}.");
                return;
            }

            slot.Pending = false;
            slot.HasSpawnPosition = false;
            slot.Occupant = spawnedHealth;
            Health.DieAction onSpawnedDied = null;
            onSpawnedDied = (
                attacker,
                attackLocation,
                victim,
                attackType,
                attackFlags) =>
            {
                if (slot.Occupant == victim)
                {
                    slot.Occupant = null;
                }
                slot.Pending = false;
                slot.HasSpawnPosition = false;
                SummonedCount(enemy) =
                    Mathf.Max(0, SummonedCount(enemy) - 1);
                if (victim != null)
                {
                    victim.OnDie -= onSpawnedDied;
                }
                Debug.Log(
                    "[3B49.0] Summon slot emptied: " +
                    $"enemy={enemy.name}, " +
                    $"slot={slot.Index}, " +
                    $"asset={request.Entry.AssetGUID}, " +
                    $"summonedCount={SummonedCount(enemy)}.");
            };
            spawnedHealth.OnDie += onSpawnedDied;
            spawnedHealth.CanIncreaseDamageMultiplier = false;
            Interaction_Chest.Instance?.AddEnemy(spawnedHealth);
            var loot = spawned.GetComponent<DropLootOnDeath>();
            if (loot != null)
            {
                loot.SetAllowExtraItems(false);
            }

            Debug.Log(
                "[3B49.0] Forest Summoner summoned: " +
                $"slot={slot.Index}, " +
                $"enemy={spawned.name}, " +
                $"asset={request.Entry.AssetGUID}, " +
                $"requested=({request.Position.x:F2}," +
                $"{request.Position.y:F2}), " +
                $"actual=({spawned.transform.position.x:F2}," +
                $"{spawned.transform.position.y:F2}), " +
                $"summonedCount={SummonedCount(enemy)}.");
        }

        private static Vector3 ResolveSlotSpawnPosition(
            EnemySummoner enemy,
            float facing,
            int slotIndex)
        {
            var offset = slotIndex == 2
                ? -90f
                : slotIndex == 3
                    ? 180f
                    : slotIndex == 1
                        ? 90f
                        : 0f;
            var angle = facing + offset;
            var candidateOffsets = new[]
            {
                offset,
                offset + 90f,
                offset - 90f,
                offset + 180f,
                offset + 45f,
                offset - 45f,
                offset + 135f,
                offset - 135f
            };
            foreach (var candidateOffset in candidateOffsets)
            {
                var candidateAngle =
                    facing + candidateOffset;
                var radians =
                    candidateAngle * Mathf.Deg2Rad;
                var normalized = new Vector3(
                    Mathf.Cos(radians),
                    Mathf.Sin(radians),
                    0f);
                if (Physics2D.Raycast(
                    enemy.transform.position,
                    normalized,
                    2f,
                    enemy.layerToCheck) ||
                    !IsSpacedFromOtherSlots(
                        enemy,
                        slotIndex,
                        enemy.transform.position +
                            normalized * 2f))
                {
                    continue;
                }
                return enemy.transform.position +
                    normalized * 2f;
            }

            var fallbackRadians = angle * Mathf.Deg2Rad;
            return enemy.transform.position +
                new Vector3(
                    Mathf.Cos(fallbackRadians),
                    Mathf.Sin(fallbackRadians),
                    0f) * 2f;
        }

        private static bool IsSpacedFromOtherSlots(
            EnemySummoner enemy,
            int slotIndex,
            Vector3 candidate)
        {
            if (!SummonSlots.TryGetValue(enemy, out var state) ||
                state.Slots == null)
            {
                return true;
            }

            foreach (var other in state.Slots)
            {
                if (other.Index == slotIndex)
                {
                    continue;
                }

                Vector3 occupiedPosition;
                if (other.Occupant != null)
                {
                    occupiedPosition =
                        other.Occupant.transform.position;
                }
                else if (other.Pending &&
                    other.HasSpawnPosition)
                {
                    occupiedPosition = other.SpawnPosition;
                }
                else
                {
                    continue;
                }

                if (Vector3.Distance(
                    candidate,
                    occupiedPosition) < MinimumSlotSpacing)
                {
                    return false;
                }
            }
            return true;
        }

        private static IEnumerator InvokePrivateRoutine(
            EnemySummoner enemy,
            string methodName)
        {
            var method = AccessTools.Method(
                typeof(EnemySummoner),
                methodName);
            if (method == null)
            {
                Debug.LogError(
                    "[3B49.0] Missing EnemySummoner routine: " +
                    methodName);
                yield break;
            }

            var routine = method.Invoke(
                enemy,
                null) as IEnumerator;
            if (routine == null)
            {
                yield break;
            }
            yield return enemy.StartCoroutine(routine);
        }

        private static void ResumeNativeChasePlayer(
            EnemySummoner enemy)
        {
            if (enemy == null ||
                NativeChasePlayerMethod == null)
            {
                return;
            }

            IEnumerator routine;
            allowNativeChase = true;
            try
            {
                routine = NativeChasePlayerMethod.Invoke(
                    enemy,
                    null) as IEnumerator;
            }
            finally
            {
                allowNativeChase = false;
            }

            if (routine == null)
            {
                return;
            }
            enemy.StopAllCoroutines();
            enemy.StartCoroutine(routine);
        }

        private static void FireThreeWayVolley(
            EnemySummoner enemy)
        {
            if (!string.IsNullOrEmpty(enemy.AttackVO))
            {
                AudioManager.Instance.PlayOneShot(
                    enemy.AttackVO,
                    enemy.transform.position);
            }

            var target = TargetObject(enemy);
            var centerAngle = target != null
                ? Utils.GetAngle(
                    enemy.transform.position,
                    target.transform.position)
                : enemy.state.facingAngle;
            if (target != null)
            {
                enemy.state.facingAngle = centerAngle;
            }

            SpawnArrow(enemy, centerAngle);
            SpawnArrow(
                enemy,
                centerAngle - SideArrowOffsetDegrees);
            SpawnArrow(
                enemy,
                centerAngle + SideArrowOffsetDegrees);

            Debug.Log(
                "[3B49.0] Forest Summoner three-way volley: " +
                $"enemy={enemy.name}, " +
                $"center={centerAngle:F2}, " +
                $"left={centerAngle - SideArrowOffsetDegrees:F2}, " +
                $"right={centerAngle + SideArrowOffsetDegrees:F2}.");
        }

        private static void SpawnArrow(
            EnemySummoner enemy,
            float angle)
        {
            if (enemy.Arrow == null)
            {
                Debug.LogWarning(
                    "[3B49.0] Forest Summoner has no Arrow prefab.");
                return;
            }

            var arrowObject = ObjectPool.Spawn(
                enemy.Arrow,
                enemy.transform.parent);
            var projectile = arrowObject != null
                ? arrowObject.GetComponent<Projectile>()
                : null;
            if (projectile == null)
            {
                if (arrowObject != null)
                {
                    ObjectPool.Recycle(arrowObject);
                }
                Debug.LogWarning(
                    "[3B49.0] Summoner Arrow has no Projectile.");
                return;
            }

            projectile.transform.position =
                enemy.transform.position;
            projectile.Angle = angle;
            projectile.team = enemy.health.team;
            projectile.Owner = enemy.health;
            ActiveVolleyProjectiles.Add(projectile);
        }

        private static void ClearRuntimeObjects(string reason)
        {
            var projectiles =
                new Projectile[ActiveVolleyProjectiles.Count];
            ActiveVolleyProjectiles.CopyTo(projectiles);
            foreach (var projectile in projectiles)
            {
                if (projectile != null)
                {
                    ObjectPool.Recycle(projectile.gameObject);
                }
            }
            ActiveVolleyProjectiles.Clear();

            var summoners =
                new EnemySummoner[ActiveSummoners.Count];
            ActiveSummoners.CopyTo(summoners);
            foreach (var summoner in summoners)
            {
                RestoreEnemyList(summoner);
            }
            ActiveSummoners.Clear();

            Debug.Log(
                "[3B49.0] Runtime objects cleared: " +
                $"reason={reason}, " +
                $"projectiles={projectiles.Length}, " +
                $"summoners={summoners.Length}.");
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
            if (name.StartsWith("#", StringComparison.Ordinal))
            {
                var firstSpace = name.IndexOf(' ');
                if (firstSpace >= 0)
                {
                    name = name.Substring(firstSpace + 1).TrimStart();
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

        private static void ClearPooledArrowTrails(
            Projectile projectile)
        {
            if (!IsEnabled ||
                projectile == null ||
                !string.Equals(
                    NormalizeTargetName(
                        projectile.gameObject.name),
                    "Arrow_Hitback",
                    StringComparison.Ordinal))
            {
                return;
            }

            foreach (var trail in
                projectile.GetComponentsInChildren<Ara.AraTrail>(
                    true))
            {
                if (trail != null)
                {
                    trail.Clear();
                }
            }
        }

        [HarmonyPatch(
            typeof(EnemySummoner),
            "OnEnable")]
        private static class OnEnablePatch
        {
            private static void Postfix(EnemySummoner __instance)
            {
                if (ShouldApply(__instance))
                {
                    ApplyEnemyList(__instance);
                }
            }
        }

        [HarmonyPatch(
            typeof(EnemySummoner),
            "OnDisable")]
        private static class OnDisablePatch
        {
            private static void Postfix(EnemySummoner __instance)
            {
                RestoreEnemyList(__instance);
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
                if (allowNativeChase ||
                    NativeChasePlayerMethod == null ||
                    !ShouldApply(__instance))
                {
                    return true;
                }

                __result =
                    ChasePlayerWithFourSummons(__instance);
                return false;
            }
        }

        [HarmonyPatch(
            typeof(EnemySummoner),
            "DoSummon")]
        private static class DoSummonPatch
        {
            private static bool Prefix(
                EnemySummoner __instance,
                ref IEnumerator __result)
            {
                if (!ShouldApply(__instance))
                {
                    return true;
                }

                __result =
                    DoSummonWithQueue(__instance);
                return false;
            }
        }

        [HarmonyPatch(
            typeof(EnemySummoner),
            "HandleAnimationStateEvent")]
        private static class HandleAnimationStateEventPatch
        {
            private static bool Prefix(
                EnemySummoner __instance,
                TrackEntry trackEntry,
                Spine.Event e)
            {
                if (!ShouldApply(__instance) ||
                    e == null ||
                    e.Data == null ||
                    !string.Equals(
                        e.Data.Name,
                        "Fireball",
                        StringComparison.Ordinal))
                {
                    return true;
                }

                FireThreeWayVolley(__instance);
                return false;
            }
        }

        [HarmonyPatch(
            typeof(Projectile),
            "OnEnable")]
        private static class ProjectileEnablePatch
        {
            private static void Postfix(
                Projectile __instance)
            {
                ClearPooledArrowTrails(__instance);
            }
        }

        [HarmonyPatch(
            typeof(Projectile),
            "OnDisable")]
        private static class ProjectileDisablePatch
        {
            private static void Postfix(Projectile __instance)
            {
                ActiveVolleyProjectiles.Remove(__instance);
            }
        }

    }
}
