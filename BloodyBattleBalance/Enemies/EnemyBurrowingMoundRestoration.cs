using HarmonyLib;
using Spine.Unity;
using System;
using System.Collections;
using System.IO;
using UnityEngine;

namespace BloodyBattleBalance.Enemies
{
    internal static class EnemyBurrowingMoundRestoration
    {
        private const string TraceTag = "[DEBUG-3B63]";
        private const string ClipKeyword = "_CLIPBELOWGROUND";
        private const string ClipProperty = "_ClipBelowGround";
        private static float nextDetailedTraceAt;

        private static readonly string[] TargetTrailNames =
        {
            "Enemy Forest Burrowing Spiker Worm Trail",
            "Enemy Forest Burrowing Worm Trail",
            "Enemy Forest Burrowing Spiker Worm Trail Swamp Variant"
        };

        internal static void Initialize()
        {
            Trace(
                "module initialized: test-room burrowing mound clipping restoration.");
        }

        internal static void Shutdown()
        {
        }

        private static bool IsTarget(EnemyBurrowingTrail trail)
        {
            if (trail == null)
            {
                return false;
            }

            var name = NormalizeName(trail.gameObject.name);
            for (var index = 0;
                 index < TargetTrailNames.Length;
                 index++)
            {
                if (string.Equals(
                        name,
                        TargetTrailNames[index],
                        StringComparison.Ordinal))
                {
                    return true;
                }
            }

            return false;
        }

        private static void RestoreMound(
            EnemyBurrowingTrail trail)
        {
            var target = IsTarget(trail);
            if (!target ||
                !TestRoom.TestRoomController.IsInTestRoom)
            {
                return;
            }

            var skeleton =
                trail.GetComponentInChildren<SkeletonAnimation>(true);
            var renderer =
                skeleton != null
                    ? skeleton.GetComponent<MeshRenderer>()
                    : trail.GetComponentInChildren<MeshRenderer>(true);
            if (skeleton == null || renderer == null)
            {
                Trace(
                    $"target trail missing visual " +
                    $"name={trail.gameObject.name}, " +
                    $"skeleton={skeleton != null}, " +
                    $"renderer={renderer != null}.");
                return;
            }

            var material = renderer.material;
            var clippedBefore =
                material.IsKeywordEnabled(ClipKeyword);
            var clipBefore =
                material.GetFloat(ClipProperty);
            var sortingLayerBefore = renderer.sortingLayerID;
            var sortingOrderBefore = renderer.sortingOrder;
            var skeletonEnabledBefore = skeleton.enabled;
            material.DisableKeyword(ClipKeyword);
            material.SetFloat(ClipProperty, 0f);

            renderer.enabled = true;
            renderer.sortingLayerName = "Ground";
            renderer.sortingOrder = 2;
            var lod = skeleton.GetComponent<SkeletonAnimationLODManager>();
            if (lod != null)
            {
                lod.IgnoreCulling = true;
                lod.DisableLODManager(true);
            }
            else
            {
                skeleton.enabled = true;
            }
            skeleton.ForceVisible = true;
            if (Time.unscaledTime >= nextDetailedTraceAt)
            {
                nextDetailedTraceAt = Time.unscaledTime + 1f;
                trail.StartCoroutine(
                    TraceTrailLifecycle(trail, skeleton, renderer));
                Trace(
                    $"{TraceTag} selected trail " +
                    $"instance={trail.GetInstanceID()}, " +
                    $"skin={skeleton.initialSkinName}, " +
                    $"material={material.name}, " +
                    $"shader={material.shader?.name}, " +
                    $"clipKeyword={clippedBefore}->" +
                    $"{material.IsKeywordEnabled(ClipKeyword)}, " +
                    $"clipValue={clipBefore:F1}->" +
                    $"{material.GetFloat(ClipProperty):F1}, " +
                    $"sortingLayer={sortingLayerBefore}->" +
                    $"{renderer.sortingLayerID}, " +
                    $"sortingOrder={sortingOrderBefore}->" +
                    $"{renderer.sortingOrder}, " +
                    $"skeletonEnabled={skeletonEnabledBefore}->" +
                    $"{skeleton.enabled}, " +
                    $"lodDisabled={lod != null}, " +
                    $"rendererEnabled={renderer.enabled}.");
            }
        }

        private static IEnumerator TraceTrailLifecycle(
            EnemyBurrowingTrail trail,
            SkeletonAnimation skeleton,
            MeshRenderer renderer)
        {
            yield return new WaitForSeconds(0.05f);
            if (trail == null || skeleton == null || renderer == null)
            {
                yield break;
            }

            TraceVisualState(trail, skeleton, renderer, 0.05f);
            yield return new WaitForSeconds(0.2f);
            if (trail == null || skeleton == null || renderer == null)
            {
                yield break;
            }

            TraceVisualState(trail, skeleton, renderer, 0.25f);
            yield return new WaitForSeconds(0.35f);
            if (trail == null || skeleton == null || renderer == null)
            {
                yield break;
            }

            TraceVisualState(trail, skeleton, renderer, 0.6f);
            yield return new WaitForSeconds(0.3f);
            if (trail == null || skeleton == null || renderer == null)
            {
                yield break;
            }

            TraceVisualState(trail, skeleton, renderer, 0.9f);
        }

        private static void TraceVisualState(
            EnemyBurrowingTrail trail,
            SkeletonAnimation skeleton,
            MeshRenderer renderer,
            float elapsed)
        {
            var current = skeleton.AnimationState != null
                ? skeleton.AnimationState.GetCurrent(0)
                : null;
            var animation = current != null &&
                current.Animation != null
                    ? current.Animation.Name
                    : "<none>";
            var moundSlot = skeleton.Skeleton != null
                ? skeleton.Skeleton.FindSlot("DigMound")
                : null;
            var moundAttachment = moundSlot != null &&
                moundSlot.Attachment != null
                    ? moundSlot.Attachment.Name
                    : "<none>";
            var damageCollider = trail.DamageCollider;
            var colliderEvents = trail.ColliderEvents;
            var player = PlayerFarming.Instance;
            var playerCollider = player != null
                ? player.GetComponent<Collider2D>()
                : null;
            var camera = Camera.main;
            var viewport = camera != null
                ? camera.WorldToViewportPoint(
                    trail.transform.position)
                : Vector3.zero;
            var ignorePlayerCollision =
                damageCollider != null &&
                playerCollider != null &&
                Physics2D.GetIgnoreLayerCollision(
                    damageCollider.gameObject.layer,
                    playerCollider.gameObject.layer);
            Trace(
                $"{TraceTag} trail sample " +
                $"instance={trail.GetInstanceID()}, " +
                $"elapsed={elapsed:F2}, " +
                $"activeSelf={trail.gameObject.activeSelf}, " +
                $"activeInHierarchy={trail.gameObject.activeInHierarchy}, " +
                $"parent={trail.transform.parent?.name}, " +
                $"position={trail.transform.position}, " +
                $"viewport={viewport}, " +
                $"animation={animation}, " +
                $"animationTime={current?.TrackTime ?? 0f:F3}, " +
                $"moundAttachment={moundAttachment}, " +
                $"skeletonEnabled={skeleton.enabled}, " +
                $"forceVisible={skeleton.ForceVisible}, " +
                $"rendererEnabled={renderer.enabled}, " +
                $"rendererVisible={renderer.isVisible}, " +
                $"bounds={renderer.bounds.size}, " +
                $"damageCollider=" +
                $"{(damageCollider != null ? damageCollider.name : "<null>")}, " +
                $"damageEnabled={damageCollider != null && damageCollider.enabled}, " +
                $"damageActive={damageCollider != null && damageCollider.gameObject.activeInHierarchy}, " +
                $"damageLayer={damageCollider?.gameObject.layer ?? -1}, " +
                $"colliderEvents=" +
                $"{(colliderEvents != null ? colliderEvents.name : "<null>")}, " +
                $"playerCollider=" +
                $"{(playerCollider != null ? playerCollider.name : "<null>")}, " +
                $"playerLayer={playerCollider?.gameObject.layer ?? -1}, " +
                $"ignorePlayerCollision={ignorePlayerCollision}, " +
                $"timeFrozen={PlayerRelic.TimeFrozen}.");
        }

        private static string NormalizeName(string rawName)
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
            const string cloneSuffix = "(Clone)";
            if (name.EndsWith(cloneSuffix, StringComparison.Ordinal))
            {
                name = name
                    .Substring(0, name.Length - cloneSuffix.Length)
                    .TrimEnd();
            }
            return name;
        }

        private static void Trace(string message)
        {
            if (!Plugin.EnableRuntimeTraces)
            {
                return;
            }

            try
            {
                var directory = Path.GetFullPath(
                    Path.Combine(
                        BepInEx.Paths.PluginPath,
                        "..",
                        "..",
                        "ModDev",
                        ".test-captures"));
                Directory.CreateDirectory(directory);
                File.AppendAllText(
                    Path.Combine(
                        directory,
                        "3b63.0-runtime.log"),
                    $"{DateTime.Now:yyyy-MM-dd HH:mm:ss.fff} " +
                    $"{message}{Environment.NewLine}");
            }
            catch
            {
            }
        }

        [HarmonyPatch(
            typeof(EnemyBurrowingTrail),
            "Start")]
        private static class TrailStartPatch
        {
            private static void Postfix(
                EnemyBurrowingTrail __instance)
            {
                RestoreMound(__instance);
            }
        }

        [HarmonyPatch(
            typeof(EnemyWormTurret),
            "OnDamageTriggerEnter")]
        private static class TrailDamageTriggerPatch
        {
            private static void Prefix(
                EnemyWormTurret __instance,
                Collider2D collider)
            {
                if (!TestRoom.TestRoomController.IsInTestRoom)
                {
                    return;
                }

                var targetHealth = collider != null
                    ? collider.GetComponent<Health>()
                    : null;
                Trace(
                    $"{TraceTag} native damage entered " +
                    $"enemy={__instance.name}, " +
                    $"target={collider?.name}, " +
                    $"targetTeam=" +
                    $"{(targetHealth != null ? targetHealth.team.ToString() : "<none>")}, " +
                    $"enemyTeam={__instance.health?.team}.");
            }
        }
    }
}
