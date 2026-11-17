using UnityEngine;

namespace BloodyBattleBalance.Enemies
{
    internal sealed class EnemySpiderEggHatchCountdownDisplay :
        MonoBehaviour
    {
        private const int SegmentCount = 40;
        private const float RingRadius = 0.74f;
        private const float RingCenterY = 0.18f;
        private static readonly Vector3 RingCenter =
            new Vector3(0f, RingCenterY, -0.5f);
        private static readonly Color FullColor =
            new Color(1f, 0.88f, 0.20f, 1f);
        private static readonly Color EmptyColor =
            new Color(1f, 0.24f, 0.04f, 1f);

        private GameObject ringRoot;
        private LineRenderer backgroundRing;
        private LineRenderer glowRing;
        private LineRenderer progressRing;
        private LineRenderer progressHead;
        private Material backgroundMaterial;
        private Material glowMaterial;
        private Material progressMaterial;
        private bool initialized;

        internal void Initialize(
            int sortingLayerId,
            int sortingOrder)
        {
            var shader = Shader.Find("Sprites/Default");
            if (shader == null)
            {
                Plugin.Log?.LogWarning(
                    "[3B46.2] Sprites/Default shader unavailable; " +
                    "hatch countdown disabled.");
                return;
            }

            ringRoot = new GameObject("3B46.2 Hatch Countdown");
            ringRoot.transform.SetParent(transform, false);
            backgroundMaterial = new Material(shader)
            {
                name = "3B46.2 Hatch Countdown Background"
            };
            glowMaterial = new Material(shader)
            {
                name = "3B46.2 Hatch Countdown Glow"
            };
            progressMaterial = new Material(shader)
            {
                name = "3B46.2 Hatch Countdown Progress"
            };

            backgroundRing = CreateRing(
                "Background",
                backgroundMaterial,
                0.055f,
                true,
                sortingLayerId,
                sortingOrder + 18);
            glowRing = CreateRing(
                "Glow",
                glowMaterial,
                0.20f,
                false,
                sortingLayerId,
                sortingOrder + 19);
            progressRing = CreateRing(
                "Progress",
                progressMaterial,
                0.12f,
                false,
                sortingLayerId,
                sortingOrder + 20);
            progressHead = CreateRing(
                "Progress Head",
                progressMaterial,
                0.12f,
                false,
                sortingLayerId,
                sortingOrder + 21);
            progressHead.numCapVertices = 6;

            SetFullCircle(backgroundRing);
            backgroundRing.startColor = new Color(
                0.025f,
                0.012f,
                0.008f,
                0.82f);
            backgroundRing.endColor = backgroundRing.startColor;
            initialized = true;
            SetRemaining(1f);

            Plugin.DebugLog(
                "[3B46.2] Hatch countdown halo ready: " +
                $"segments={SegmentCount}, radius={RingRadius:F2}, " +
                "depth=-0.50.");
        }

        internal void SetRemaining(float remainingProgress)
        {
            if (!initialized ||
                glowRing == null ||
                progressRing == null)
            {
                return;
            }

            var amount = Mathf.Clamp01(remainingProgress);
            if (amount <= 0f)
            {
                glowRing.positionCount = 0;
                progressRing.positionCount = 0;
                progressHead.positionCount = 0;
                return;
            }

            var visibleSegments = Mathf.Max(
                1,
                Mathf.CeilToInt(SegmentCount * amount));
            var positionCount = visibleSegments + 1;
            glowRing.positionCount = positionCount;
            progressRing.positionCount = positionCount;
            for (var index = 0; index < positionCount; index++)
            {
                var t = index == visibleSegments
                    ? amount
                    : index / (float)SegmentCount;
                var point = RingPoint(t);
                glowRing.SetPosition(index, point);
                progressRing.SetPosition(index, point);
            }

            var pulse = 0.88f +
                Mathf.Sin(Time.time * 10f) * 0.12f;
            var color = Color.Lerp(
                EmptyColor,
                FullColor,
                amount);
            color.r = Mathf.Clamp01(color.r * pulse);
            color.g = Mathf.Clamp01(color.g * pulse);
            color.b = Mathf.Clamp01(color.b * pulse);
            progressRing.startColor = color;
            progressRing.endColor = color;
            progressRing.startWidth = Mathf.Lerp(0.10f, 0.14f, amount);
            progressRing.endWidth = progressRing.startWidth;

            var glowColor = color;
            glowColor.a = 0.22f * pulse;
            glowRing.startColor = glowColor;
            glowRing.endColor = glowColor;
            UpdateProgressHead(RingPoint(amount), color);
        }

        internal void HideAndDestroy()
        {
            initialized = false;
            if (ringRoot != null)
            {
                Destroy(ringRoot);
                ringRoot = null;
            }

            DestroyMaterial(ref backgroundMaterial);
            DestroyMaterial(ref glowMaterial);
            DestroyMaterial(ref progressMaterial);
            backgroundRing = null;
            glowRing = null;
            progressRing = null;
            progressHead = null;
        }

        private LineRenderer CreateRing(
            string objectName,
            Material material,
            float width,
            bool loop,
            int sortingLayerId,
            int sortingOrder)
        {
            var lineObject = new GameObject(objectName);
            lineObject.transform.SetParent(ringRoot.transform, false);
            var line = lineObject.AddComponent<LineRenderer>();
            line.useWorldSpace = false;
            line.loop = loop;
            line.positionCount = SegmentCount + 1;
            line.startWidth = width;
            line.endWidth = width;
            line.numCapVertices = 4;
            line.numCornerVertices = 3;
            line.alignment = LineAlignment.View;
            line.textureMode = LineTextureMode.Stretch;
            line.sharedMaterial = material;
            line.sortingLayerID = sortingLayerId;
            line.sortingOrder = sortingOrder;
            return line;
        }

        private static void SetFullCircle(LineRenderer line)
        {
            if (line == null)
            {
                return;
            }

            line.positionCount = SegmentCount + 1;
            for (var index = 0; index <= SegmentCount; index++)
            {
                line.SetPosition(
                    index,
                    RingPoint(index / (float)SegmentCount));
            }
        }

        private void UpdateProgressHead(Vector3 center, Color color)
        {
            if (progressHead == null)
            {
                return;
            }

            const float halfSize = 0.08f;
            progressHead.positionCount = 5;
            progressHead.SetPosition(
                0,
                center + Vector3.left * halfSize);
            progressHead.SetPosition(
                1,
                center + Vector3.up * halfSize);
            progressHead.SetPosition(
                2,
                center + Vector3.right * halfSize);
            progressHead.SetPosition(
                3,
                center + Vector3.down * halfSize);
            progressHead.SetPosition(
                4,
                center + Vector3.left * halfSize);
            progressHead.startColor = color;
            progressHead.endColor = color;
        }

        private static Vector3 RingPoint(float normalizedTime)
        {
            var angle = (
                90f -
                normalizedTime * 360f) * Mathf.Deg2Rad;
            return RingCenter + new Vector3(
                Mathf.Cos(angle) * RingRadius,
                Mathf.Sin(angle) * RingRadius,
                0f);
        }

        private static void DestroyMaterial(ref Material material)
        {
            if (material == null)
            {
                return;
            }

            Destroy(material);
            material = null;
        }

        private void OnDestroy()
        {
            HideAndDestroy();
        }
    }
}
