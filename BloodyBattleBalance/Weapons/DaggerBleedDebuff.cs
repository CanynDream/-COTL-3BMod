using Spine.Unity;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.AddressableAssets;
using UnityEngine.ResourceManagement.AsyncOperations;

namespace BloodyBattleBalance.Weapons
{
    internal sealed class DaggerBleedDebuff : MonoBehaviour
    {
        private const string BloodDripSourceAddress =
            "30c995e27740a8c42a95cf117c1e3989";
        private const string BloodDripSourceAssetPath =
            "Assets/Prefabs/Enemies/DLC/Enemy Fire Flesh Swarmer.prefab";
        private const float ExpiryEpsilon = 0.0001f;

        private readonly List<float> layerTickDamages = new List<float>();
        private Health targetHealth;
        private PlayerFarming sourcePlayer;
        private DaggerBleedTint tint;
        private GameObject visualRoot;
        private GameObject bloodDripEffect;
        private Coroutine bloodDripLoadRoutine;
        private AsyncOperationHandle<GameObject> bloodDripAssetHandle;
        private float expiresAt;
        private float nextTickAt;
        private bool active;

        internal void Initialize(Health target)
        {
            targetHealth = target;

            var unit = target != null
                ? target.GetComponentInParent<UnitObject>()
                : null;
            var visualRoot = unit != null
                ? unit.gameObject
                : target != null ? target.gameObject : gameObject;
            this.visualRoot = visualRoot;
            tint = visualRoot.GetComponent<DaggerBleedTint>();
            if (tint == null)
            {
                tint = visualRoot.AddComponent<DaggerBleedTint>();
                tint.Initialize(visualRoot);
            }
        }

        internal void AddStack(
            float originalHeavyDamage,
            PlayerFarming player)
        {
            if (!GameModes.BloodyBattleDifficulty.IsEnabled ||
                targetHealth == null ||
                player == null)
            {
                return;
            }

            sourcePlayer = player;
            var now = Time.time;
            if (active && now >= expiresAt - ExpiryEpsilon)
            {
                SettleDueTicks(now);
                if (active && now >= expiresAt - ExpiryEpsilon)
                {
                    Clear("expired before reapplication");
                }
            }

            if (!active)
            {
                active = true;
                nextTickAt =
                    now + DaggerBleedMechanic.TickInterval;
            }

            var tickDamage =
                originalHeavyDamage *
                DaggerBleedMechanic.TickDamagePerOriginalDamage;
            var addedLayer =
                layerTickDamages.Count <
                DaggerBleedMechanic.MaximumStacks;
            if (addedLayer)
            {
                layerTickDamages.Add(tickDamage);
            }

            expiresAt = now + DaggerBleedMechanic.DebuffDuration;
            if (tint != null)
            {
                tint.SetStackCount(layerTickDamages.Count);
            }
            UpdateBloodDripVisual(layerTickDamages.Count);

            Plugin.DebugLog(
                "3BMod dagger bleed layer: " +
                $"target={targetHealth.name}, " +
                $"stacks={layerTickDamages.Count}/" +
                $"{DaggerBleedMechanic.MaximumStacks}, " +
                $"added={addedLayer}, originalHeavyDamage={originalHeavyDamage:F2}, " +
                $"layerTickDamage={tickDamage:F3}, " +
                $"expiresAt={expiresAt:F2}.");
        }

        private void UpdateBloodDripVisual(int stacks)
        {
            if (stacks <= 0)
            {
                return;
            }

            if (bloodDripEffect != null)
            {
                ApplyBloodDripSpeed(stacks);
            }
            else if (bloodDripLoadRoutine == null)
            {
                bloodDripLoadRoutine =
                    StartCoroutine(AttachBloodDripVisual());
            }
        }

        private IEnumerator AttachBloodDripVisual()
        {
            var effectHandle =
                Addressables.LoadAssetAsync<GameObject>(
                    BloodDripSourceAddress);
            bloodDripAssetHandle = effectHandle;
            var timeout = Time.realtimeSinceStartup + 20f;
            while (!effectHandle.IsDone &&
                   Time.realtimeSinceStartup < timeout)
            {
                yield return null;
            }

            bloodDripLoadRoutine = null;
            if (!active ||
                !GameModes.BloodyBattleDifficulty.IsEnabled ||
                visualRoot == null)
            {
                ReleaseBloodDripAsset();
                yield break;
            }

            if (!effectHandle.IsDone ||
                effectHandle.Status != AsyncOperationStatus.Succeeded ||
                effectHandle.Result == null)
            {
                Debug.LogWarning(
                    "3BMod could not load the dagger bleed BloodDrip " +
                    $"effect from {BloodDripSourceAssetPath}: " +
                    $"done={effectHandle.IsDone}, " +
                    $"status={effectHandle.Status}, " +
                    $"error={effectHandle.OperationException}");
                ReleaseBloodDripAsset();
                yield break;
            }

            var sourceEnemy =
                effectHandle.Result.GetComponentInChildren<EnemyFleshSwarmer>(
                    true);
            var sourceDrip =
                sourceEnemy != null ? sourceEnemy.BloodDrip : null;
            if (sourceEnemy == null || sourceDrip == null)
            {
                Debug.LogWarning(
                    "3BMod found the Flesh Swarmer prefab but no usable " +
                    $"BloodDrip reference: enemy={sourceEnemy != null}, " +
                    $"drip={sourceDrip != null}.");
                ReleaseBloodDripAsset();
                yield break;
            }

            var sourceWasActive = sourceDrip.gameObject.activeSelf;
            sourceDrip.gameObject.SetActive(false);
            GameObject effectObject;
            try
            {
                effectObject = Instantiate(
                    sourceDrip.gameObject,
                    visualRoot.transform,
                    false);
            }
            finally
            {
                sourceDrip.gameObject.SetActive(sourceWasActive);
            }

            effectObject.name = "3BMod Dagger Bleed BloodDrip";
            var sourceOffset =
                sourceEnemy.transform.InverseTransformPoint(
                    sourceDrip.transform.position);
            effectObject.transform.position =
                visualRoot.transform.TransformPoint(sourceOffset);
            effectObject.transform.rotation =
                visualRoot.transform.rotation *
                Quaternion.Inverse(sourceEnemy.transform.rotation) *
                sourceDrip.transform.rotation;
            var parentScale = visualRoot.transform.lossyScale;
            var sourceScale = sourceDrip.transform.lossyScale;
            effectObject.transform.localScale = new Vector3(
                parentScale.x != 0f ? sourceScale.x / parentScale.x : sourceScale.x,
                parentScale.y != 0f ? sourceScale.y / parentScale.y : sourceScale.y,
                parentScale.z != 0f ? sourceScale.z / parentScale.z : sourceScale.z);
            StripNonVisualComponents(effectObject);
            effectObject.SetActive(true);
            bloodDripEffect = effectObject;
            ApplyBloodDripSpeed(layerTickDamages.Count);

            foreach (var particle in
                     effectObject.GetComponentsInChildren<ParticleSystem>(true))
            {
                particle.Clear(true);
                particle.Play(true);
            }

            Plugin.DebugLog(
                "3BMod dagger bleed BloodDrip attached: " +
                $"target={targetHealth.name}, " +
                $"stacks={layerTickDamages.Count}, " +
                $"animationSpeed={GetBloodDripSpeed(layerTickDamages.Count):F2}.");
        }

        private void ApplyBloodDripSpeed(int stacks)
        {
            if (bloodDripEffect == null || stacks <= 0)
            {
                return;
            }

            var speed = GetBloodDripSpeed(stacks);
            var particleCount = 0;
            foreach (var particle in
                     bloodDripEffect.GetComponentsInChildren<ParticleSystem>(true))
            {
                var main = particle.main;
                main.simulationSpeed = speed;
                particleCount++;
            }

            Plugin.DebugLog(
                "3BMod dagger bleed BloodDrip speed: " +
                $"target={targetHealth.name}, stacks={stacks}, " +
                $"animationSpeed={speed:F2}, particles={particleCount}.");
        }

        private static float GetBloodDripSpeed(int stacks)
        {
            return 0.25f * (Mathf.Clamp(
                stacks,
                1,
                DaggerBleedMechanic.MaximumStacks) + 1);
        }

        private static void StripNonVisualComponents(GameObject effectObject)
        {
            foreach (var component in
                     effectObject.GetComponentsInChildren<Component>(true))
            {
                if (component == null ||
                    component is Transform ||
                    component is ParticleSystem ||
                    component is Renderer ||
                    component is MeshFilter)
                {
                    continue;
                }

                if (component is Collider2D collider)
                {
                    collider.enabled = false;
                }
                else if (component is Rigidbody2D body)
                {
                    body.simulated = false;
                }
                else if (component is Behaviour behaviour)
                {
                    behaviour.enabled = false;
                }

                Destroy(component);
            }
        }

        private void ClearBloodDripVisual()
        {
            if (bloodDripLoadRoutine != null)
            {
                StopCoroutine(bloodDripLoadRoutine);
                bloodDripLoadRoutine = null;
            }

            if (bloodDripEffect != null)
            {
                Destroy(bloodDripEffect);
                bloodDripEffect = null;
            }

            ReleaseBloodDripAsset();
        }

        private void ReleaseBloodDripAsset()
        {
            if (!bloodDripAssetHandle.IsValid())
            {
                return;
            }

            Addressables.Release(bloodDripAssetHandle);
            bloodDripAssetHandle =
                default(AsyncOperationHandle<GameObject>);
        }

        private void Update()
        {
            if (!active)
            {
                return;
            }

            if (!GameModes.BloodyBattleDifficulty.IsEnabled)
            {
                Clear("Bloody Battle difficulty disabled");
                return;
            }

            var now = Time.time;
            SettleDueTicks(now);
            if (active && now >= expiresAt - ExpiryEpsilon)
            {
                Clear("duration elapsed");
            }
        }

        private void SettleDueTicks(float now)
        {
            while (active &&
                   nextTickAt <= expiresAt + ExpiryEpsilon &&
                   nextTickAt <= now + ExpiryEpsilon)
            {
                nextTickAt += DaggerBleedMechanic.TickInterval;
                if (targetHealth == null || targetHealth.HP <= 0f)
                {
                    Clear("target is no longer damageable");
                    return;
                }

                var damage = 0f;
                foreach (var layerDamage in layerTickDamages)
                {
                    damage += layerDamage;
                }

                if (damage <= 0f)
                {
                    continue;
                }

                var attacker = sourcePlayer != null
                    ? sourcePlayer.gameObject
                    : PlayerFarming.Instance != null
                        ? PlayerFarming.Instance.gameObject
                        : null;
                if (attacker == null)
                {
                    Clear("source player no longer exists");
                    return;
                }

                var dealt = DaggerBleedMechanic.DealTickDamage(
                    targetHealth,
                    damage,
                    attacker);
                Plugin.DebugLog(
                    "3BMod dagger bleed tick: " +
                    $"target={targetHealth.name}, " +
                    $"stacks={layerTickDamages.Count}, damage={damage:F3}, " +
                    $"accepted={dealt}, expiresIn=" +
                    $"{Mathf.Max(0f, expiresAt - now):F2}s.");
            }
        }

        private void Clear(string reason)
        {
            if (!active)
            {
                return;
            }

            var previousStacks = layerTickDamages.Count;
            active = false;
            layerTickDamages.Clear();
            if (tint != null)
            {
                tint.SetStackCount(0);
            }
            ClearBloodDripVisual();

            Plugin.DebugLog(
                "3BMod dagger bleed cleared: " +
                $"target={(targetHealth != null ? targetHealth.name : "destroyed")}, " +
                $"previousStacks={previousStacks}, reason={reason}.");
        }

        private void OnDestroy()
        {
            Clear("debuff component destroyed");
            targetHealth = null;
            sourcePlayer = null;
            tint = null;
            visualRoot = null;
        }
    }

    internal sealed class DaggerBleedTint : MonoBehaviour
    {
        private sealed class RendererState
        {
            internal Renderer Renderer;
            internal Color OriginalColor;
        }

        private static readonly int ColorPropertyId =
            Shader.PropertyToID("_Color");
        private static readonly Color MaximumBleedColor =
            new Color32(198, 50, 53, 255);

        private readonly List<RendererState> renderers =
            new List<RendererState>();
        private readonly MaterialPropertyBlock propertyBlock =
            new MaterialPropertyBlock();
        private float tintStrength;

        internal int RendererCount => renderers.Count;

        internal void Initialize(GameObject target)
        {
            renderers.Clear();
            foreach (var meshRenderer in
                     target.GetComponentsInChildren<MeshRenderer>(true))
            {
                if (meshRenderer.GetComponentInParent<SkeletonAnimation>() == null)
                {
                    continue;
                }

                var material = meshRenderer.sharedMaterial;
                var originalColor =
                    material != null &&
                    material.HasProperty(ColorPropertyId)
                        ? material.GetColor(ColorPropertyId)
                        : Color.white;
                renderers.Add(new RendererState
                {
                    Renderer = meshRenderer,
                    OriginalColor = originalColor
                });
            }

            Plugin.DebugLog(
                "3BMod dagger bleed tint initialized: " +
                $"target={target.name}, renderers={renderers.Count}, " +
                $"maximumColor={MaximumBleedColor}.");
        }

        internal void SetStackCount(int stacks)
        {
            tintStrength = Mathf.Clamp01(
                (float)stacks / DaggerBleedMechanic.MaximumStacks);
            enabled = tintStrength > 0f;
            if (enabled)
            {
                ApplyTint();
            }
            else
            {
                RestoreTint();
            }
        }

        private void LateUpdate()
        {
            if (tintStrength <= 0f)
            {
                return;
            }

            ApplyTint();
        }

        private void ApplyTint()
        {
            foreach (var state in renderers)
            {
                if (state.Renderer == null)
                {
                    continue;
                }

                propertyBlock.Clear();
                state.Renderer.GetPropertyBlock(propertyBlock);
                propertyBlock.SetColor(
                    ColorPropertyId,
                    Color.Lerp(
                        state.OriginalColor,
                        MaximumBleedColor,
                        tintStrength));
                state.Renderer.SetPropertyBlock(propertyBlock);
            }
        }

        private void RestoreTint()
        {
            foreach (var state in renderers)
            {
                if (state.Renderer == null)
                {
                    continue;
                }

                propertyBlock.Clear();
                state.Renderer.GetPropertyBlock(propertyBlock);
                propertyBlock.SetColor(
                    ColorPropertyId,
                    state.OriginalColor);
                state.Renderer.SetPropertyBlock(propertyBlock);
            }
        }

        private void OnDestroy()
        {
            RestoreTint();
            renderers.Clear();
        }
    }
}
