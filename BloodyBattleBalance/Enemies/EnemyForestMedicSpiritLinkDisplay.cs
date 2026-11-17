using Spine.Unity;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.AddressableAssets;
using UnityEngine.ResourceManagement.AsyncOperations;
using UnityEngine.U2D;

namespace BloodyBattleBalance.Enemies
{
    internal sealed class EnemyForestMedicSpiritLinkDisplay :
        MonoBehaviour
    {
        private const float IconScale = 0.58f;
        private const float IconHeight = 2.45f;
        private const float OutlineWidth = 20f;

        private const string OutlineShaderAddress =
            "Assets/Spine/Runtime/spine-unity/Shaders/Outline/" +
            "Spine-Skeleton-Outline.shader";

        private static Sprite buffIcon;
        private static bool loggedIconSource;
        private static Shader outlineShader;
        private static AsyncOperationHandle<Shader> outlineShaderHandle;
        private static bool loggedOutlineProperties;

        private sealed class IconView
        {
            internal Health Member;
            internal GameObject Root;
        }

        private sealed class OutlineView
        {
            internal Health Member;
            internal MeshFilter SourceFilter;
            internal MeshRenderer SourceRenderer;
            internal GameObject Root;
            internal MeshFilter Filter;
            internal MeshRenderer Renderer;
            internal Material[] Materials;
        }

        private readonly List<IconView> icons =
            new List<IconView>(3);
        private readonly List<OutlineView> outlines =
            new List<OutlineView>(3);

        private EnemyForestMedicSpiritLinkMechanic.LinkGroup group;
        private Coroutine outlineLoadRoutine;
        private bool detaching;

        internal void Bind(
            EnemyForestMedicSpiritLinkMechanic.LinkGroup linkGroup)
        {
            group = linkGroup;
            BuildIcons();
            BeginOutlines();
            enabled = true;
            UpdateIconPositions();
        }

        internal void Detach()
        {
            detaching = true;
            group = null;
            ClearIcons();
            ClearOutlines();
            if (this != null)
            {
                Destroy(this);
            }
        }

        private void Update()
        {
            if (group == null)
            {
                return;
            }
            if (!EnemyForestMedicSpiritLinkMechanic.ValidateGroup(
                    group))
            {
                group = null;
                ClearIcons();
                ClearOutlines();
                return;
            }

            UpdateIconPositions();
        }

        private void LateUpdate()
        {
            UpdateOutlineMeshes();
        }

        private void BuildIcons()
        {
            ClearIcons();
            EnsureBuffSprites();
            if (group == null || buffIcon == null)
            {
                return;
            }

            for (var index = 0;
                 index < group.Members.Length;
                 index++)
            {
                var member = group.Members[index];
                if (member == null || member.CurrentHP <= 0f)
                {
                    continue;
                }

                var layerRenderer =
                    FindSortingRenderer(member);
                var sortingLayer =
                    layerRenderer != null &&
                    !string.IsNullOrEmpty(
                        layerRenderer.sortingLayerName)
                        ? layerRenderer.sortingLayerName
                        : "Default";
                var sortingOrder =
                    (layerRenderer != null
                        ? layerRenderer.sortingOrder
                        : 0) + 8;

                var root = new GameObject(
                    "3B48.0 Spirit Link Buff");
                root.transform.SetParent(transform, false);
                root.transform.localScale =
                    Vector3.one * IconScale;

                var iconObject = new GameObject(
                    "3B48.0 Spirit Link Buff Icon");
                iconObject.transform.SetParent(root.transform, false);
                iconObject.transform.localPosition =
                    new Vector3(0f, 0f, -0.01f);
                var icon = iconObject.AddComponent<SpriteRenderer>();
                icon.sprite = buffIcon;
                icon.color = Color.white;
                icon.sortingLayerName = sortingLayer;
                icon.sortingOrder = sortingOrder + 1;

                icons.Add(new IconView
                {
                    Member = member,
                    Root = root
                });
            }

            Plugin.DebugLog(
                "[3B48.0] Spirit Link buff icons created: " +
                $"count={icons.Count}, " +
                $"sprite={(buffIcon != null ? buffIcon.name : "<null>")}.");
        }

        private static void EnsureBuffSprites()
        {
            if (buffIcon != null)
            {
                return;
            }

            var atlas = Resources.Load<SpriteAtlas>(
                "Data/Enemy Modifiers/ModifierIcons");
            if (atlas != null)
            {
                buffIcon = atlas.GetSprite("Bomb");
            }

            var fallback = buffIcon == null
                ? Resources.LoadAll<Sprite>(
                    "Data/Enemy Modifiers/ModifierIcons")
                : null;
            if (fallback != null)
            {
                for (var index = 0;
                     index < fallback.Length;
                     index++)
                {
                    if (fallback[index] != null &&
                        fallback[index].name == "Bomb")
                    {
                        buffIcon = fallback[index];
                        break;
                    }
                }
            }

            if (!loggedIconSource)
            {
                loggedIconSource = true;
                Plugin.DebugLog(
                    "[3B48.0] Spirit Link icon source: " +
                    $"atlas={(atlas != null ? atlas.name : "<null>")}, " +
                    $"sprite={(buffIcon != null ? buffIcon.name : "<null>")}.");
            }
            if (buffIcon == null)
            {
                Debug.LogError(
                    "[3B48.0] Native Bomb modifier icon was unavailable.");
            }
        }

        private static Renderer FindSortingRenderer(
            Health member)
        {
            var unit = member.GetComponentInParent<UnitObject>();
            var root = unit != null
                ? unit.transform
                : member.transform;
            var renderers =
                root.GetComponentsInChildren<Renderer>(true);
            for (var index = 0;
                 index < renderers.Length;
                 index++)
            {
                var renderer = renderers[index];
                if (renderer != null &&
                    renderer.enabled &&
                    renderer.gameObject.activeInHierarchy)
                {
                    return renderer;
                }
            }
            return null;
        }

        private void BeginOutlines()
        {
            if (outlineShader != null)
            {
                AttachOutlines();
                return;
            }
            if (outlineLoadRoutine == null)
            {
                outlineLoadRoutine =
                    StartCoroutine(LoadOutlineShaderIE());
            }
        }

        private IEnumerator LoadOutlineShaderIE()
        {
            if (outlineShader == null)
            {
                if (!outlineShaderHandle.IsValid())
                {
                    outlineShaderHandle =
                        Addressables.LoadAssetAsync<Shader>(
                            OutlineShaderAddress);
                }

                var timeout = Time.realtimeSinceStartup + 20f;
                while (!outlineShaderHandle.IsDone &&
                       Time.realtimeSinceStartup < timeout)
                {
                    yield return null;
                }

                if (!outlineShaderHandle.IsDone ||
                    outlineShaderHandle.Status !=
                    AsyncOperationStatus.Succeeded ||
                    outlineShaderHandle.Result == null ||
                    !outlineShaderHandle.Result.isSupported)
                {
                    outlineLoadRoutine = null;
                    Debug.LogWarning(
                        "[3B48.0] Spine outline shader unavailable: " +
                        $"done={outlineShaderHandle.IsDone}, " +
                        $"status={outlineShaderHandle.Status}, " +
                        $"error={outlineShaderHandle.OperationException}.");
                    yield break;
                }

                outlineShader = outlineShaderHandle.Result;
                LogOutlineProperties(outlineShader);
            }

            outlineLoadRoutine = null;
            if (group != null && group.Active)
            {
                AttachOutlines();
            }
        }

        private static void LogOutlineProperties(
            Shader shader)
        {
            if (loggedOutlineProperties)
            {
                return;
            }
            loggedOutlineProperties = true;

            var names = new List<string>(
                shader.GetPropertyCount());
            for (var index = 0;
                 index < shader.GetPropertyCount();
                 index++)
            {
                names.Add(
                    shader.GetPropertyName(index));
            }
            Plugin.DebugLog(
                "[3B48.0] Spine outline shader ready: " +
                $"name={shader.name}, " +
                $"properties=[{string.Join(", ", names.ToArray())}].");
        }

        private void AttachOutlines()
        {
            ClearOutlines();
            if (group == null ||
                !group.Active ||
                outlineShader == null)
            {
                return;
            }

            for (var index = 0;
                 index < group.Members.Length;
                 index++)
            {
                var member = group.Members[index];
                if (member == null || member.CurrentHP <= 0f)
                {
                    continue;
                }

                var outline = CreateOutline(member);
                if (outline != null)
                {
                    outlines.Add(outline);
                }
            }

            Plugin.DebugLog(
                "[3B48.0] Spirit Link white outlines attached: " +
                $"count={outlines.Count}, " +
                $"shader={outlineShader.name}, " +
                $"width={OutlineWidth:F2}.");
        }

        private OutlineView CreateOutline(
            Health member)
        {
            var unit = member.GetComponentInParent<UnitObject>();
            var root = unit != null
                ? unit.transform
                : member.transform;
            var skeleton =
                root.GetComponentInChildren<SkeletonAnimation>(true);
            if (skeleton == null)
            {
                return null;
            }

            var sourceFilter =
                skeleton.GetComponent<MeshFilter>();
            if (sourceFilter == null)
            {
                sourceFilter =
                    skeleton.GetComponentInChildren<MeshFilter>(true);
            }
            if (sourceFilter == null ||
                sourceFilter.sharedMesh == null)
            {
                return null;
            }

            var sourceRenderer =
                sourceFilter.GetComponent<MeshRenderer>();
            if (sourceRenderer == null)
            {
                return null;
            }

            var sourceMaterials =
                sourceRenderer.sharedMaterials;
            var materialCount = Mathf.Max(
                1,
                sourceMaterials != null
                    ? sourceMaterials.Length
                    : 0);
            var materials = new Material[materialCount];
            for (var index = 0;
                 index < materialCount;
                 index++)
            {
                var sourceMaterial =
                    sourceMaterials != null &&
                    index < sourceMaterials.Length
                        ? sourceMaterials[index]
                        : null;
                materials[index] = CreateOutlineMaterial(
                    sourceMaterial);
            }
            var outlineObject = new GameObject(
                "3B48.0 Spirit Link White Outline");
            outlineObject.transform.SetParent(
                sourceFilter.transform,
                false);
            outlineObject.transform.localPosition = Vector3.zero;
            outlineObject.transform.localRotation =
                Quaternion.identity;
            outlineObject.transform.localScale = Vector3.one;
            outlineObject.layer = sourceFilter.gameObject.layer;

            var filter =
                outlineObject.AddComponent<MeshFilter>();
            filter.sharedMesh = sourceFilter.sharedMesh;

            var renderer =
                outlineObject.AddComponent<MeshRenderer>();
            renderer.sharedMaterials = materials;
            renderer.sortingLayerID =
                sourceRenderer.sortingLayerID;
            renderer.sortingOrder =
                sourceRenderer.sortingOrder - 1;
            renderer.shadowCastingMode =
                UnityEngine.Rendering.ShadowCastingMode.Off;
            renderer.receiveShadows = false;

            return new OutlineView
            {
                Member = member,
                SourceFilter = sourceFilter,
                SourceRenderer = sourceRenderer,
                Root = outlineObject,
                Filter = filter,
                Renderer = renderer,
                Materials = materials
            };
        }

        private static Material CreateOutlineMaterial(
            Material source)
        {
            var material = new Material(outlineShader)
            {
                name = "3B48.0 Spirit Link White Outline",
                hideFlags = HideFlags.DontSave
            };

            var texture = source != null
                ? source.mainTexture
                : null;
            if (texture == null && source != null)
            {
                texture = source.GetTexture("_MainTex");
            }
            if (texture == null && source != null)
            {
                texture = source.GetTexture("_MainTexture");
            }
            if (texture != null)
            {
                SetTextureIfPresent(
                    material,
                    texture,
                    "_MainTex",
                    "_MainTexture");
            }

            SetColorIfPresent(
                material,
                Color.white,
                "_Color");
            SetColorIfPresent(
                material,
                Color.white,
                "_OutlineColor");
            SetFloatIfPresent(
                material,
                OutlineWidth,
                "_OutlineWidth",
                "_OutlineThickness");
            SetFloatIfPresent(
                material,
                texture != null ? texture.width : 1024f,
                "_OutlineReferenceTexWidth");
            SetFloatIfPresent(
                material,
                1f,
                "_Use8Neighbourhood");
            SetFloatIfPresent(
                material,
                0f,
                "_OutlineMipLevel");
            if (source != null &&
                source.HasProperty("_Cutoff"))
            {
                SetFloatIfPresent(
                    material,
                    source.GetFloat("_Cutoff"),
                    "_Cutoff");
            }

            if (source != null)
            {
                material.renderQueue =
                    Mathf.Max(0, source.renderQueue - 1);
            }
            return material;
        }

        private static void SetTextureIfPresent(
            Material material,
            Texture texture,
            params string[] names)
        {
            for (var index = 0;
                 index < names.Length;
                 index++)
            {
                if (material.HasProperty(names[index]))
                {
                    material.SetTexture(names[index], texture);
                }
            }
        }

        private static void SetColorIfPresent(
            Material material,
            Color color,
            params string[] names)
        {
            for (var index = 0;
                 index < names.Length;
                 index++)
            {
                if (material.HasProperty(names[index]))
                {
                    material.SetColor(names[index], color);
                }
            }
        }

        private static void SetFloatIfPresent(
            Material material,
            float value,
            params string[] names)
        {
            for (var index = 0;
                 index < names.Length;
                 index++)
            {
                if (material.HasProperty(names[index]))
                {
                    material.SetFloat(names[index], value);
                }
            }
        }

        private void UpdateOutlineMeshes()
        {
            for (var index = 0;
                 index < outlines.Count;
                 index++)
            {
                var outline = outlines[index];
                if (outline == null || outline.Root == null)
                {
                    continue;
                }

                var alive =
                    outline.Member != null &&
                    outline.Member.CurrentHP > 0f &&
                    outline.SourceFilter != null &&
                    outline.SourceRenderer != null &&
                    outline.SourceRenderer.enabled;
                outline.Root.SetActive(alive);
                if (!alive)
                {
                    continue;
                }

                var mesh = outline.SourceFilter.sharedMesh;
                outline.Filter.sharedMesh = mesh;
                outline.Renderer.enabled =
                    mesh != null &&
                    outline.SourceRenderer.enabled;
                outline.Renderer.sortingLayerID =
                    outline.SourceRenderer.sortingLayerID;
                outline.Renderer.sortingOrder =
                    outline.SourceRenderer.sortingOrder - 1;
            }
        }

        private void ClearOutlines()
        {
            for (var index = 0;
                 index < outlines.Count;
                 index++)
            {
                var outline = outlines[index];
                if (outline == null)
                {
                    continue;
                }
                if (outline.Root != null)
                {
                    Destroy(outline.Root);
                }
                if (outline.Materials == null)
                {
                    continue;
                }
                for (var materialIndex = 0;
                     materialIndex < outline.Materials.Length;
                     materialIndex++)
                {
                    if (outline.Materials[materialIndex] != null)
                    {
                        Destroy(
                            outline.Materials[materialIndex]);
                    }
                }
            }
            outlines.Clear();
        }

        internal static void ReleaseOutlineShaderAsset()
        {
            outlineShader = null;
            if (outlineShaderHandle.IsValid())
            {
                Addressables.Release(outlineShaderHandle);
            }
            outlineShaderHandle =
                default(AsyncOperationHandle<Shader>);
        }

        private void UpdateIconPositions()
        {
            for (var index = 0;
                 index < icons.Count;
                 index++)
            {
                var icon = icons[index];
                if (icon == null || icon.Root == null)
                {
                    continue;
                }
                if (icon.Member == null ||
                    icon.Member.CurrentHP <= 0f)
                {
                    icon.Root.SetActive(false);
                    continue;
                }

                var anchor = icon.Member
                    .GetComponentInParent<UnitObject>();
                var anchorTransform = anchor != null
                    ? anchor.transform
                    : icon.Member.transform;
                icon.Root.SetActive(true);
                icon.Root.transform.position =
                    anchorTransform.position +
                    Vector3.up * IconHeight +
                    Vector3.back * 0.55f;
            }
        }

        private void ClearIcons()
        {
            for (var index = 0;
                 index < icons.Count;
                 index++)
            {
                var icon = icons[index];
                if (icon != null && icon.Root != null)
                {
                    Destroy(icon.Root);
                }
            }
            icons.Clear();
        }

        private void OnDisable()
        {
            if (!detaching &&
                group != null &&
                group.Active)
            {
                EnemyForestMedicSpiritLinkMechanic.EndGroup(
                    group,
                    "display disabled");
                group = null;
            }
        }

        private void OnDestroy()
        {
            if (!detaching &&
                group != null &&
                group.Active)
            {
                EnemyForestMedicSpiritLinkMechanic.EndGroup(
                    group,
                    "display destroyed");
                group = null;
            }

            ClearIcons();
            ClearOutlines();
        }
    }
}
