using BloodyBattleBalance.GameModes;
using HarmonyLib;
using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace BloodyBattleBalance.Enemies
{
    internal static class EnemySpiderPoisonMortarMechanic
    {
        private const string TargetName = "Enemy Spider Poison Mortar";
        private const int BombCount = 5;
        private const float PoisonMortarSpeedMultiplier = 1.25f;

        private static readonly AccessTools.FieldRef<
            EnemySpiderMortar,
            string> ShootAnticipationAnimation =
                AccessTools.FieldRefAccess<EnemySpiderMortar, string>(
                    "shootAnticipationAnimation");

        private static readonly AccessTools.FieldRef<
            EnemySpiderMortar,
            string> ShootAnimation =
                AccessTools.FieldRefAccess<EnemySpiderMortar, string>(
                    "shootAnimation");

        private static readonly AccessTools.FieldRef<
            EnemySpiderMortar,
            EnemyBomb> ShootPrefab =
                AccessTools.FieldRefAccess<EnemySpiderMortar, EnemyBomb>(
                    "shootPrefab");

        private static readonly AccessTools.FieldRef<
            EnemySpiderMortar,
            float> ShootAnticipation =
                AccessTools.FieldRefAccess<EnemySpiderMortar, float>(
                    "shootAnticipation");

        private static readonly AccessTools.FieldRef<
            EnemySpiderMortar,
            float> ShootDuration =
                AccessTools.FieldRefAccess<EnemySpiderMortar, float>(
                    "shootDuration");

        private static readonly AccessTools.FieldRef<
            EnemySpiderMortar,
            float> ShootCooldown =
                AccessTools.FieldRefAccess<EnemySpiderMortar, float>(
                    "shootCooldown");

        private static readonly AccessTools.FieldRef<
            EnemySpiderMortar,
            float> TimeBetweenShooting =
                AccessTools.FieldRefAccess<EnemySpiderMortar, float>(
                    "timeBetweenShooting");

        private static readonly AccessTools.FieldRef<
            EnemySpiderMortar,
            bool> ShootAtTarget =
                AccessTools.FieldRefAccess<EnemySpiderMortar, bool>(
                    "shootAtTarget");

        private static readonly AccessTools.FieldRef<
            EnemySpiderMortar,
            float> ShootTimestamp =
                AccessTools.FieldRefAccess<EnemySpiderMortar, float>(
                    "shootTimestamp");

        private static readonly AccessTools.FieldRef<
            EnemySpider,
            bool> UpdateDirection =
                AccessTools.FieldRefAccess<EnemySpider, bool>(
                    "updateDirection");

        private static readonly AccessTools.FieldRef<
            EnemySpider,
            string> WarningSfx =
                AccessTools.FieldRefAccess<EnemySpider, string>(
                    "warningSfx");

        private static readonly AccessTools.FieldRef<
            EnemySpider,
            string> AttackSfx =
                AccessTools.FieldRefAccess<EnemySpider, string>(
                    "attackSfx");

        private static readonly AccessTools.FieldRef<
            SpiderBomb,
            GameObject> AdditionalObjectToSpawn =
                AccessTools.FieldRefAccess<SpiderBomb, GameObject>(
                    "additionalObjectToSpawn");

        private static readonly AccessTools.FieldRef<
            SpiderBomb,
            float> AdditionalRadius =
                AccessTools.FieldRefAccess<SpiderBomb, float>(
                    "additionalRadius");

        private static readonly List<SpiderBomb> TrackedBombs =
            new List<SpiderBomb>(12);

        private static bool IsEnabled =>
            BloodyBattleDifficulty.IsEnabled;

        internal static void Initialize()
        {
            Plugin.DebugLog(
                "[3B47.0] Poison mortar five-bomb volley armed: " +
                "targets=player/current,facing,behind,left,right; " +
                $"speed={PoisonMortarSpeedMultiplier:F2}x; " +
                "poison zones=non-overlapping tangent.");
        }

        internal static void SetDifficultyEnabled(bool enabled)
        {
            if (!enabled)
            {
                ClearTrackedBombs();
            }
        }

        internal static void Shutdown()
        {
            ClearTrackedBombs();
        }

        private static string NormalizeTargetName(string rawName)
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

        private static bool IsTarget(EnemySpiderMortar enemy)
        {
            return enemy != null &&
                NormalizeTargetName(enemy.gameObject.name) ==
                TargetName;
        }

        private static float ResolvePoisonClusterRadius(
            EnemyBomb prefab)
        {
            var spiderBomb = prefab as SpiderBomb;
            if (spiderBomb == null)
            {
                return Mathf.Max(
                    0.01f,
                    prefab.circleCollider2D != null
                        ? prefab.circleCollider2D.radius
                        : 0f);
            }

            var poisonPrefab =
                AdditionalObjectToSpawn(spiderBomb);
            var scatterRadius = Mathf.Max(
                0f,
                AdditionalRadius(spiderBomb));
            var trapPoison = poisonPrefab != null
                ? poisonPrefab.GetComponent<TrapPoison>()
                : null;
            var circle = trapPoison != null
                ? trapPoison.collider as CircleCollider2D
                : null;
            if (circle == null)
            {
                return Mathf.Max(
                    0.01f,
                    scatterRadius +
                    (spiderBomb.circleCollider2D != null
                        ? spiderBomb.circleCollider2D.radius
                        : 0f));
            }

            var poisonTransform = circle.transform;
            var scale = poisonTransform != null
                ? Mathf.Max(
                    Mathf.Abs(poisonTransform.lossyScale.x),
                    Mathf.Abs(poisonTransform.lossyScale.y))
                : 1f;
            var colliderEnvelope =
                (circle.radius + circle.offset.magnitude) *
                Mathf.Max(0.01f, scale);
            return Mathf.Max(
                0.01f,
                scatterRadius + colliderEnvelope);
        }

        private static PlayerFarming ResolvePlayerFarming(
            Health target)
        {
            if (target == null)
            {
                return null;
            }

            var player = target.GetComponent<PlayerFarming>();
            if (player == null)
            {
                player = target.GetComponentInParent<PlayerFarming>();
            }
            return player;
        }

        private static float ResolveFacingAngle(
            EnemySpiderMortar enemy,
            Health target)
        {
            var player = ResolvePlayerFarming(target);
            if (player != null && player.state != null)
            {
                return player.state.facingAngle;
            }

            if (target != null)
            {
                var unit = target.GetComponent<UnitObject>();
                if (unit != null &&
                    Mathf.Abs(unit.vx) + Mathf.Abs(unit.vy) >
                    0.001f)
                {
                    return Utils.GetAngle(
                        Vector3.zero,
                        new Vector3(unit.vx, unit.vy, 0f));
                }
            }

            return enemy.state != null
                ? enemy.state.facingAngle
                : 0f;
        }

        private static void SpawnPoisonVolley(
            EnemySpiderMortar enemy,
            Health target,
            EnemyBomb shootPrefab)
        {
            if (enemy == null ||
                target == null ||
                shootPrefab == null)
            {
                return;
            }

            var playerPosition = target.transform.position;
            var facingAngle = ResolveFacingAngle(enemy, target);
            var facingDirection =
                (Vector3)Utils.DegreeToVector2(facingAngle);
            facingDirection.z = 0f;
            if (facingDirection.sqrMagnitude < 0.001f)
            {
                facingDirection = Vector3.right;
            }
            facingDirection.Normalize();

            var spacing =
                ResolvePoisonClusterRadius(shootPrefab) * 2f;
            var leftDirection = new Vector3(
                -facingDirection.y,
                facingDirection.x,
                0f);
            var positions = new[]
            {
                playerPosition,
                playerPosition + facingDirection * spacing,
                playerPosition - facingDirection * spacing,
                playerPosition + leftDirection * spacing,
                playerPosition - leftDirection * spacing
            };
            var flightDuration =
                ShootDuration(enemy) /
                PoisonMortarSpeedMultiplier;

            for (var index = 0;
                 index < Mathf.Min(BombCount, positions.Length);
                 index++)
            {
                var bomb = UnityEngine.Object.Instantiate(
                    shootPrefab,
                    positions[index],
                    Quaternion.identity,
                    enemy.transform.parent);
                bomb.Play(
                    enemy.transform.position,
                    flightDuration,
                    enemy.health.team,
                    null);

                var spiderBomb = bomb as SpiderBomb;
                if (spiderBomb != null)
                {
                    Track(spiderBomb);
                }
            }

            Plugin.DebugLog(
                "[3B47.0] Poison mortar volley launched: " +
                $"enemy={enemy.name}, " +
                $"time={Time.time:F3}, " +
                $"player={playerPosition}, " +
                $"facing={facingAngle:F1}, " +
                $"spacing={spacing:F3}, " +
                $"flight={flightDuration:F3}s, " +
                $"speed={PoisonMortarSpeedMultiplier:F2}x, " +
                $"count={BombCount}.");
        }

        private static void Track(SpiderBomb bomb)
        {
            if (bomb == null)
            {
                return;
            }

            if (!TrackedBombs.Contains(bomb))
            {
                TrackedBombs.Add(bomb);
            }
            if (bomb.GetComponent<
                    EnemySpiderPoisonMortarBombMarker>() == null)
            {
                bomb.gameObject.AddComponent<
                    EnemySpiderPoisonMortarBombMarker>();
            }
        }

        private static void Forget(SpiderBomb bomb)
        {
            if (bomb != null)
            {
                TrackedBombs.Remove(bomb);
            }
        }

        private static void ClearTrackedBombs()
        {
            var bombs = new List<SpiderBomb>(TrackedBombs);
            TrackedBombs.Clear();
            for (var index = 0;
                 index < bombs.Count;
                 index++)
            {
                var bomb = bombs[index];
                if (bomb != null)
                {
                    bomb.gameObject.Recycle();
                }
            }
        }

        private static void ResetAttack(
            EnemySpiderMortar enemy)
        {
            if (enemy == null)
            {
                return;
            }

            enemy.TargetEnemy = null;
            if (enemy.state != null)
            {
                enemy.state.CURRENT_STATE = StateMachine.State.Idle;
            }
            UpdateDirection(enemy) = true;
        }

        private static IEnumerator ShootFiveBombVolleyIE(
            EnemySpiderMortar enemy)
        {
            var target = enemy.GetClosestTarget(
                false,
                true,
                true,
                false);
            if (target == null ||
                ShootPrefab(enemy) == null)
            {
                yield break;
            }

            UpdateDirection(enemy) = false;
            enemy.state.CURRENT_STATE =
                StateMachine.State.SignPostAttack;
            enemy.ClearPaths();
            enemy.Spine.AnimationState.SetAnimation(
                0,
                ShootAnticipationAnimation(enemy),
                false);
            if (ShootAtTarget(enemy) && target != null)
            {
                var angle = Utils.GetAngle(
                    enemy.transform.position,
                    target.transform.position);
                enemy.state.facingAngle = angle;
                enemy.state.LookAngle = angle;
            }

            AudioManager.Instance.PlayOneShot(
                WarningSfx(enemy),
                enemy.transform.position);
            yield return new WaitForEndOfFrame();

            if (!IsEnabled || enemy == null)
            {
                ResetAttack(enemy);
                yield break;
            }

            if (enemy.Body != null && enemy.Body.Spine != null)
            {
                enemy.Body.Spine.skeleton.ScaleX = 1f;
            }
            if (enemy.Body != null)
            {
                enemy.Body.transform.localScale = new Vector3(
                    enemy.Spine.skeleton.ScaleX,
                    1f,
                    1f);
            }

            var elapsed = 0f;
            var anticipation = ShootAnticipation(enemy);
            while (elapsed < anticipation)
            {
                if (!IsEnabled)
                {
                    ResetAttack(enemy);
                    yield break;
                }

                var amount = elapsed / anticipation;
                if (enemy.SimpleSpineFlash != null)
                {
                    enemy.SimpleSpineFlash.FlashWhite(amount);
                }
                elapsed += Time.deltaTime * enemy.Spine.timeScale;
                yield return null;
            }

            if (!IsEnabled || enemy == null)
            {
                ResetAttack(enemy);
                yield break;
            }

            if (enemy.SimpleSpineFlash != null)
            {
                enemy.SimpleSpineFlash.FlashWhite(false, 0.5f);
            }
            enemy.Spine.AnimationState.SetAnimation(
                0,
                ShootAnimation(enemy),
                false);
            enemy.Spine.AnimationState.AddAnimation(
                0,
                enemy.IdleAnimation,
                true,
                0f);
            enemy.state.CURRENT_STATE =
                StateMachine.State.Attacking;

            SpawnPoisonVolley(
                enemy,
                target,
                ShootPrefab(enemy));
            AudioManager.Instance.PlayOneShot(
                AttackSfx(enemy),
                enemy.transform.position);
            AudioManager.Instance.PlayOneShot(
                "event:/enemy/spit_gross_projectile",
                enemy.gameObject);

            var cooldownElapsed = 0f;
            var cooldown = ShootCooldown(enemy);
            while (cooldownElapsed < cooldown)
            {
                if (!IsEnabled)
                {
                    ResetAttack(enemy);
                    yield break;
                }

                cooldownElapsed +=
                    Time.deltaTime * enemy.Spine.timeScale;
                yield return null;
            }

            if (enemy == null)
            {
                yield break;
            }
            enemy.TargetEnemy = null;
            enemy.state.CURRENT_STATE = StateMachine.State.Idle;
            ShootTimestamp(enemy) =
                GameManager.GetInstance().CurrentTime +
                TimeBetweenShooting(enemy);
            UpdateDirection(enemy) = true;
        }

        [HarmonyPatch(
            typeof(EnemySpiderMortar),
            "ShootIE")]
        private static class ShootIEPatch
        {
            private static bool Prefix(
                EnemySpiderMortar __instance,
                ref IEnumerator __result)
            {
                if (!IsEnabled || !IsTarget(__instance))
                {
                    return true;
                }

                __result = ShootFiveBombVolleyIE(__instance);
                return false;
            }
        }

        internal static void NotifyBombReleased(
            SpiderBomb bomb)
        {
            Forget(bomb);
        }
    }

    public sealed class EnemySpiderPoisonMortarBombMarker :
        MonoBehaviour
    {
        private SpiderBomb bomb;

        private void Awake()
        {
            bomb = GetComponent<SpiderBomb>();
        }

        private void OnDisable()
        {
            EnemySpiderPoisonMortarMechanic.NotifyBombReleased(
                bomb);
        }
    }
}
