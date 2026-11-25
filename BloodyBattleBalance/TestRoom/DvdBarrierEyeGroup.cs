using HarmonyLib;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using UnityEngine;

namespace BloodyBattleBalance.TestRoom
{
    [DefaultExecutionOrder(1000)]
    internal sealed class DvdBarrierEyeGroup : MonoBehaviour
    {
        private const float MovementSpeed = 2.5f;
        private const float GrayDuration = 2f;
        private const float SafeEdgePadding = 0.75f;
        private const float LaserRefreshInterval = 0.2f;
        private const float DirectionJitter = 8f;
        private const float LaserGlowWidth = 0.46f;
        private const float LaserBeamWidth = 0.16f;
        private const float LaserCoreWidth = 0.045f;
        private const float DamageBeamWidth = 0.075f;
        private const float LaserJitter = 0.14f;
        private const int LaserSegments = 11;
        private const float SparkEmissionRate = 56f;
        private const float WallProbeRadiusPadding = 0.02f;

        private static readonly float[] DiagonalAngles =
        {
            35f,
            145f,
            215f,
            325f
        };

        private static readonly FieldInfo DamageDealtField =
            AccessTools.Field(
                typeof(DealDamageOnCollision),
                "DamageDealt");

        private readonly List<GroupMember> members =
            new List<GroupMember>();

        private readonly Dictionary<GameObject, LaserState> lasers =
            new Dictionary<GameObject, LaserState>();

        private float minimumX;
        private float maximumX;
        private float minimumY;
        private float maximumY;
        private float grayUntil;
        private float nextLaserRefresh;
        private float nextBoundaryLog;
        private float nextPositionLog;
        private bool damageSuppressed;
        private bool initialized;
        private Material laserLineMaterial;
        private Material sparkMaterial;
        private Texture2D sparkTexture;
        private Transform roomRootTransform;
        private int wallLayerMask;

        internal bool IsLaserDamageSuppressed =>
            damageSuppressed;

        internal void Initialize(
            Bounds roomBounds,
            Transform containingRoomRoot = null)
        {
            if (initialized)
            {
                return;
            }

            minimumX = roomBounds.min.x + SafeEdgePadding;
            maximumX = roomBounds.max.x - SafeEdgePadding;
            minimumY = roomBounds.min.y + SafeEdgePadding;
            maximumY = roomBounds.max.y - SafeEdgePadding;
            var testRoomRoot = TestRoomController.TestRoomRootObject;
            roomRootTransform = containingRoomRoot != null
                ? containingRoomRoot
                : testRoomRoot != null
                    ? testRoomRoot.transform
                    : null;
            wallLayerMask =
                (1 << 0) |
                (1 << 8) |
                (1 << 23);
            if (minimumX >= maximumX || minimumY >= maximumY)
            {
                minimumX = roomBounds.min.x;
                maximumX = roomBounds.max.x;
                minimumY = roomBounds.min.y;
                maximumY = roomBounds.max.y;
            }

            var eyes = GetComponentsInChildren<BarrierEnemy>(true)
                .Where(
                    eye =>
                        eye != null &&
                        eye.gameObject.name.StartsWith(
                            "Enemy Barrier Eye",
                            StringComparison.Ordinal))
                .ToArray();
            if (eyes.Length != 3)
            {
                var message =
                    $"[3B39.2] DVD barrier group expected 3 eyes, " +
                    $"found {eyes.Length}; movement remains disabled.";
                Plugin.Log?.LogError(message);
                Debug.LogError($"[DEBUG-3b392] {message}");
                return;
            }

            var directionOffset =
                UnityEngine.Random.Range(0, DiagonalAngles.Length);
            for (var index = 0; index < eyes.Length; index++)
            {
                var barrier = eyes[index];
                var unit = barrier.GetComponent<UnitObject>();
                var health = barrier.GetComponent<Health>();
                var body = barrier.GetComponent<Rigidbody2D>();
                if (unit == null || health == null || body == null)
                {
                    var message =
                        $"[3B39.2] Could not configure {barrier.name}: " +
                        $"unit={unit != null}, health={health != null}, " +
                        $"body={body != null}.";
                    Plugin.Log?.LogError(message);
                    Debug.LogError($"[DEBUG-3b392] {message}");
                    return;
                }

                var enemyBat = unit as EnemyBat;
                ConfigureInertEnemy(enemyBat, unit, body);
                var angle =
                    DiagonalAngles[
                        (directionOffset + index) %
                        DiagonalAngles.Length] +
                    UnityEngine.Random.Range(
                        -DirectionJitter,
                        DirectionJitter);
                var radians = angle * Mathf.Deg2Rad;
                var position = ClampPosition(
                    body.position);
                body.position = position;
                body.transform.position = new Vector3(
                    position.x,
                    position.y,
                    body.transform.position.z);

                var member = new GroupMember(
                    barrier,
                    unit,
                    health,
                    body,
                    new Vector2(
                        Mathf.Cos(radians),
                        Mathf.Sin(radians)) * MovementSpeed,
                    CreateLaserVisuals(barrier.name),
                    CreateDamageBeam(barrier.name),
                    CreateLaserSparks(barrier.name));
                members.Add(member);
                unit.vx = member.Velocity.x;
                unit.vy = member.Velocity.y;
            }

            initialized = true;
            Plugin.DebugLog(
                $"[3B39.2] DVD barrier group armed: eyes={members.Count}, " +
                $"speed={MovementSpeed:F1}, grayDuration={GrayDuration:F1}s, " +
                $"bounds=({minimumX:F2},{minimumY:F2})-" +
                $"({maximumX:F2},{maximumY:F2}).");
            Plugin.DebugLog(
                $"[DEBUG-3b392] Armed DVD group. " +
                $"eyes={members.Count}, " +
                $"bounds=({minimumX:F2},{minimumY:F2})-" +
                $"({maximumX:F2},{maximumY:F2}), " +
                $"speed={MovementSpeed:F1}, gray={GrayDuration:F1}s.");
        }

        internal void NotifyPlayerLaserHit()
        {
            if (!initialized ||
                damageSuppressed ||
                !isActiveAndEnabled)
            {
                return;
            }

            damageSuppressed = true;
            grayUntil = Time.time + GrayDuration;
            nextLaserRefresh = 0f;
            RefreshLaserBindings();
            SetLaserDamageEnabled(false);
            UpdateLaserLines();
            Plugin.DebugLog(
                $"[3B39.2] Player laser hit; group gray for " +
                $"{GrayDuration:F1}s, lasers={lasers.Count}.");
            Plugin.DebugLog(
                $"[DEBUG-3b392] Laser hit accepted. " +
                $"lasers={lasers.Count}, grayUntil={grayUntil:F2}.");
        }

        private void FixedUpdate()
        {
            if (!initialized)
            {
                return;
            }

            for (var index = members.Count - 1; index >= 0; index--)
            {
                var member = members[index];
                if (member == null ||
                    member.Barrier == null ||
                    member.Health == null ||
                    member.Health.HP <= 0f)
                {
                    if (member != null)
                    {
                        member.SetLinesEnabled(false);
                        member.SetSparksActive(false);
                    }
                    members.RemoveAt(index);
                    continue;
                }

                member.Unit.DisableForces = true;
                member.Unit.vx = 0f;
                member.Unit.vy = 0f;

                var position = member.Body.position;
                var velocity = member.Velocity;
                var next = MoveAgainstRoomWalls(
                    member,
                    position,
                    ref velocity);
                if (next.x <= minimumX && velocity.x < 0f)
                {
                    velocity.x = Mathf.Abs(velocity.x);
                }
                else if (next.x >= maximumX && velocity.x > 0f)
                {
                    velocity.x = -Mathf.Abs(velocity.x);
                }

                if (next.y <= minimumY && velocity.y < 0f)
                {
                    velocity.y = Mathf.Abs(velocity.y);
                }
                else if (next.y >= maximumY && velocity.y > 0f)
                {
                    velocity.y = -Mathf.Abs(velocity.y);
                }

                var clamped = ClampPosition(
                    next);
                if (clamped != next &&
                    Time.unscaledTime >= nextBoundaryLog)
                {
                    nextBoundaryLog = Time.unscaledTime + 0.5f;
                    Plugin.DebugLog(
                        $"[DEBUG-3b392] Rectangle fallback clamped " +
                        $"eye={member.Barrier.name}, from={next}, " +
                        $"to={clamped}.");
                }
                member.Body.position = clamped;
                member.Body.transform.position = new Vector3(
                    clamped.x,
                    clamped.y,
                    member.Body.transform.position.z);

                member.Velocity = velocity;
                member.Unit.state.facingAngle =
                    Mathf.Atan2(velocity.y, velocity.x) * Mathf.Rad2Deg;
            }

            if (Time.unscaledTime >= nextPositionLog)
            {
                nextPositionLog = Time.unscaledTime + 1f;
                Plugin.DebugLog(
                    "[DEBUG-3b392] DVD positions: " +
                    string.Join(
                        ", ",
                        members.Select(
                            member =>
                                $"{member.Barrier.name}=" +
                                $"{member.Body.position}")));
            }
        }

        private Vector2 MoveAgainstRoomWalls(
            GroupMember member,
            Vector2 position,
            ref Vector2 velocity)
        {
            var delta = velocity * Time.fixedDeltaTime;
            if (delta.sqrMagnitude <= 0.000001f)
            {
                return position;
            }

            var collider = member.Body.GetComponent<CircleCollider2D>();
            var probeRadius = collider != null
                ? collider.radius *
                    Mathf.Max(
                        Mathf.Abs(member.Body.transform.lossyScale.x),
                        Mathf.Abs(member.Body.transform.lossyScale.y))
                : 0.5f;
            var hits = Physics2D.CircleCastAll(
                position,
                probeRadius,
                delta.normalized,
                delta.magnitude,
                wallLayerMask);
            foreach (var hit in hits)
            {
                var wall = hit.collider;
                if (wall == null ||
                    wall.isTrigger ||
                    !wall.gameObject.activeInHierarchy ||
                    wall.GetComponentInParent<DvdBarrierEyeGroup>() != null ||
                    (roomRootTransform != null &&
                     !wall.transform.IsChildOf(roomRootTransform)))
                {
                    continue;
                }

                var normal = hit.normal;
                if (normal.sqrMagnitude <= 0.001f)
                {
                    continue;
                }

                velocity = Vector2.Reflect(velocity, normal);
                var safePosition =
                    hit.point +
                    normal * (probeRadius + WallProbeRadiusPadding);
                if (Time.unscaledTime >= nextBoundaryLog)
                {
                    nextBoundaryLog = Time.unscaledTime + 0.5f;
                    Plugin.DebugLog(
                        $"[DEBUG-3b392] Bounce from wall: " +
                        $"eye={member.Barrier.name}, " +
                        $"wall={wall.name}, layer={wall.gameObject.layer}, " +
                        $"normal={normal}, point={safePosition}.");
                }
                return safePosition;
            }

            return position + delta;
        }

        private void Update()
        {
            if (Time.unscaledTime >= nextLaserRefresh)
            {
                nextLaserRefresh =
                    Time.unscaledTime + LaserRefreshInterval;
                RefreshLaserBindings();
                if (damageSuppressed)
                {
                    SetLaserDamageEnabled(false);
                }
            }

            UpdateLaserLines();
            if (damageSuppressed && Time.time >= grayUntil)
            {
                EndGrayState();
            }
        }

        private void EndGrayState()
        {
            damageSuppressed = false;
            RefreshLaserBindings();
            SetLaserDamageEnabled(true);
            foreach (var member in members)
            {
                member.SetLinesEnabled(true);
            }
            UpdateLaserLines();
            Plugin.DebugLog(
                $"[3B39.2] Laser damage re-enabled; " +
                $"lasers={lasers.Count}.");
            Plugin.DebugLog(
                $"[DEBUG-3b392] Laser damage re-enabled. " +
                $"lasers={lasers.Count}.");
        }

        private void ConfigureInertEnemy(
            EnemyBat enemy,
            UnitObject unit,
            Rigidbody2D body)
        {
            unit.StopAllCoroutines();
            unit.ClearPaths();
            unit.UsePathing = false;
            unit.SeperateObject = false;
            unit.SeparateObjectFromPlayer = false;
            unit.emitDustClouds = false;
            unit.LockToGround = false;
            unit.DisableForces = true;
            unit.maxSpeed = 0f;
            unit.speed = 0f;
            unit.vx = 0f;
            unit.vy = 0f;
            unit.moveVX = 0f;
            unit.moveVY = 0f;
            unit.knockBackVX = 0f;
            unit.knockBackVY = 0f;
            unit.seperatorVX = 0f;
            unit.seperatorVY = 0f;
            unit.state.CURRENT_STATE = StateMachine.State.Idle;

            if (enemy != null)
            {
                enemy.IdleSpeed = 0f;
                enemy.ChaseSpeed = 0f;
                enemy.noticePlayerDistance = -1f;
                enemy.attackPlayerDistance = -1f;
                enemy.ChasingPlayer = false;
                enemy.canBeStunned = false;
                enemy.KnockbackForceModifier = 0f;
                if (enemy.damageColliderEvents != null)
                {
                    enemy.damageColliderEvents.SetActive(false);
                }
            }

            body.bodyType = RigidbodyType2D.Kinematic;
            body.simulated = true;
            body.gravityScale = 0f;
            body.velocity = Vector2.zero;
            body.angularVelocity = 0f;
            body.interpolation = RigidbodyInterpolation2D.Interpolate;
            body.constraints |= RigidbodyConstraints2D.FreezeRotation;
        }

        private void RefreshLaserBindings()
        {
            var destroyed = lasers.Keys
                .Where(laser => laser == null)
                .ToArray();
            foreach (var laser in destroyed)
            {
                lasers.Remove(laser);
            }

            foreach (var member in members)
            {
                var root = member.Barrier != null
                    ? member.Barrier.barrierGameObject
                    : null;
                if (root == null || lasers.ContainsKey(root))
                {
                    continue;
                }

                var damageComponents =
                    root.GetComponentsInChildren<DealDamageOnCollision>(true);
                if (damageComponents.Length == 0)
                {
                    continue;
                }

                foreach (var damage in damageComponents)
                {
                    if (damage != null)
                    {
                        damage.enabled = false;
                    }
                }
                var renderers =
                    root.GetComponentsInChildren<Renderer>(true);
                foreach (var renderer in renderers)
                {
                    if (renderer != null)
                    {
                        renderer.enabled = false;
                    }
                }
                var state = new LaserState(root);
                lasers[root] = state;
            }
        }

        private void UpdateLaserLines()
        {
            var glow = damageSuppressed
                ? new Color(0.32f, 0.32f, 0.32f, 0.30f)
                : new Color(0.35f, 0.005f, 0.012f, 0.34f);
            var beam = damageSuppressed
                ? new Color(0.54f, 0.54f, 0.54f, 0.72f)
                : new Color(0.92f, 0.015f, 0.035f, 0.92f);
            var core = damageSuppressed
                ? new Color(0.82f, 0.82f, 0.82f, 0.90f)
                : new Color(1f, 0.42f, 0.45f, 0.98f);
            var pulse =
                0.92f +
                0.08f *
                Mathf.Sin(Time.time * 11f);

            foreach (var member in members)
            {
                var partner = member.Barrier != null
                    ? member.Barrier.barrierPartner
                    : null;
                var health = partner != null
                    ? partner.GetComponent<Health>()
                    : null;
                if (partner == null ||
                    health == null ||
                    health.HP <= 0f)
                {
                    member.SetLinesEnabled(false);
                    member.SetDamageBeamEnabled(false);
                    continue;
                }

                BuildLaserPoints(
                    member,
                    member.Barrier.transform.position,
                    partner.transform.position);
                UpdateDamageBeam(
                    member,
                    member.Barrier.transform.position,
                    partner.transform.position);
                UpdateLaserSparks(
                    member,
                    member.Barrier.transform.position,
                    partner.transform.position,
                    !damageSuppressed);
                member.SetDamageBeamEnabled(!damageSuppressed);
                member.SetLinesEnabled(true);
                member.GlowLine.startColor = glow;
                member.GlowLine.endColor = glow;
                member.BeamLine.startColor = beam;
                member.BeamLine.endColor = beam;
                member.CoreLine.startColor = core;
                member.CoreLine.endColor = core;
                member.GlowLine.widthMultiplier = pulse;
                member.BeamLine.widthMultiplier =
                    damageSuppressed ? 1f : 0.95f + pulse * 0.08f;
                member.CoreLine.widthMultiplier =
                    damageSuppressed ? 1f : 1f + (pulse - 0.92f) * 1.6f;
            }
        }

        private static void BuildLaserPoints(
            GroupMember member,
            Vector3 start,
            Vector3 end)
        {
            var direction = end - start;
            if (direction.sqrMagnitude <= 0.000001f)
            {
                return;
            }

            var perpendicular = new Vector3(
                -direction.y,
                direction.x,
                0f).normalized;
            var seed = member.JitterSeed;
            for (var index = 0; index < LaserSegments; index++)
            {
                var progress =
                    index / (float)(LaserSegments - 1);
                var point = Vector3.LerpUnclamped(
                    start,
                    end,
                    progress);
                var corePoint = point;
                if (index > 0 && index < LaserSegments - 1)
                {
                    var noise =
                        Mathf.PerlinNoise(
                            seed + progress * 3.7f,
                            Time.time * 6.5f + seed) -
                        0.5f;
                    point += perpendicular * (noise * LaserJitter);
                    var coreNoise =
                        Mathf.PerlinNoise(
                            seed * 1.7f + progress * 8.3f,
                            Time.time * 10.5f) -
                        0.5f;
                    corePoint =
                        point +
                        perpendicular *
                        (coreNoise * LaserJitter * 0.35f);
                }

                member.GlowLine.SetPosition(index, point);
                member.BeamLine.SetPosition(index, point);
                member.CoreLine.SetPosition(index, corePoint);
            }
        }

        private static void UpdateDamageBeam(
            GroupMember member,
            Vector3 start,
            Vector3 end)
        {
            var direction = end - start;
            var length = direction.magnitude;
            var beam = member.DamageBeam;
            if (beam == null || length <= 0.001f)
            {
                return;
            }

            var transform = beam.Transform;
            transform.position = (start + end) * 0.5f;
            transform.rotation = Quaternion.Euler(
                0f,
                0f,
                Mathf.Atan2(direction.y, direction.x) *
                    Mathf.Rad2Deg);
            beam.Collider.size = new Vector2(
                length,
                DamageBeamWidth);
        }

        private DamageBeamState CreateDamageBeam(string eyeName)
        {
            var beamObject =
                new GameObject(eyeName + " DVD Damage Beam");
            beamObject.layer =
                LayerMask.NameToLayer("Only Collider With Player");
            beamObject.transform.SetParent(transform, false);

            var collider = beamObject.AddComponent<BoxCollider2D>();
            collider.isTrigger = true;
            collider.size = new Vector2(1f, DamageBeamWidth);
            collider.enabled = false;

            var damage = beamObject.AddComponent<DealDamageOnCollision>();
            damage.Damage = 2;
            damage.NoDamageWhileDodging = true;
            damage.IncludeStayingInCollider = true;
            damage.enabled = false;
            beamObject.SetActive(false);
            return new DamageBeamState(
                beamObject.transform,
                collider,
                damage);
        }

        private void UpdateLaserSparks(
            GroupMember member,
            Vector3 start,
            Vector3 end,
            bool active)
        {
            var sparks = member.Sparks;
            if (sparks == null ||
                sparks.System == null ||
                sparks.Renderer == null)
            {
                return;
            }

            var direction = end - start;
            var length = direction.magnitude;
            if (length <= 0.001f)
            {
                active = false;
            }

            sparks.Transform.position = (start + end) * 0.5f;
            sparks.Transform.rotation = Quaternion.Euler(
                0f,
                0f,
                Mathf.Atan2(direction.y, direction.x) *
                    Mathf.Rad2Deg);
            var shape = sparks.System.shape;
            shape.scale = new Vector3(
                Mathf.Max(0.01f, length),
                0.12f,
                0.1f);

            if (active)
            {
                sparks.Renderer.enabled = true;
                if (!sparks.System.isPlaying)
                {
                    sparks.System.Play();
                }
            }
            else
            {
                if (sparks.System.isPlaying)
                {
                    sparks.System.Stop(
                        true,
                        ParticleSystemStopBehavior.StopEmittingAndClear);
                }
                sparks.Renderer.enabled = false;
            }
        }

        private LaserSparkState CreateLaserSparks(string eyeName)
        {
            var sparkObject =
                new GameObject(eyeName + " DVD Laser Sparks");
            sparkObject.transform.SetParent(transform, false);
            var system = sparkObject.AddComponent<ParticleSystem>();
            var main = system.main;
            main.loop = true;
            main.playOnAwake = false;
            main.startLifetime =
                new ParticleSystem.MinMaxCurve(0.22f, 0.58f);
            main.startSpeed =
                new ParticleSystem.MinMaxCurve(0.08f, 0.55f);
            main.startSize =
                new ParticleSystem.MinMaxCurve(0.07f, 0.18f);
            main.startColor =
                new ParticleSystem.MinMaxGradient(
                    new Color(0.72f, 0.005f, 0.015f, 0.72f),
                    new Color(1f, 0.22f, 0.25f, 0.92f));
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.maxParticles = 180;

            var emission = system.emission;
            emission.enabled = true;
            emission.rateOverTime = SparkEmissionRate;
            var shape = system.shape;
            shape.enabled = true;
            shape.shapeType = ParticleSystemShapeType.Box;
            shape.scale = new Vector3(1f, 0.16f, 0.1f);
            shape.randomDirectionAmount = 0.32f;

            var colorOverLifetime = system.colorOverLifetime;
            colorOverLifetime.enabled = true;
            var colorGradient = new Gradient();
            colorGradient.SetKeys(
                new[]
                {
                    new GradientColorKey(
                        new Color(1f, 0.20f, 0.22f),
                        0f),
                    new GradientColorKey(
                        new Color(0.55f, 0.002f, 0.008f),
                        1f)
                },
                new[]
                {
                    new GradientAlphaKey(0.92f, 0f),
                    new GradientAlphaKey(0f, 1f)
                });
            colorOverLifetime.color =
                new ParticleSystem.MinMaxGradient(colorGradient);

            var trails = system.trails;
            trails.enabled = true;
            trails.ratio = 0.45f;
            trails.lifetime = 0.18f;
            trails.minVertexDistance = 0.025f;

            var noise = system.noise;
            noise.enabled = true;
            noise.strength = 0.18f;
            noise.frequency = 0.45f;
            noise.scrollSpeed = 0.6f;
            noise.quality = ParticleSystemNoiseQuality.Low;

            var renderer =
                sparkObject.GetComponent<ParticleSystemRenderer>();
            var material = GetSparkMaterial();
            renderer.sharedMaterial = material;
            renderer.trailMaterial = material;
            renderer.renderMode = ParticleSystemRenderMode.Billboard;
            renderer.sortingLayerName = "Default";
            renderer.sortingOrder = 100;
            renderer.enabled = false;
            system.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            Plugin.DebugLog(
                $"[DEBUG-3b392] DVD spark material: " +
                $"shader={(material != null && material.shader != null ? material.shader.name : "null")}, " +
                $"particle={(renderer.sharedMaterial != null ? renderer.sharedMaterial.name : "null")}, " +
                $"trail={(renderer.trailMaterial != null ? renderer.trailMaterial.name : "null")}.");
            return new LaserSparkState(
                sparkObject.transform,
                system,
                renderer);
        }

        private Material GetSparkMaterial()
        {
            if (sparkMaterial != null)
            {
                return sparkMaterial;
            }

            const int size = 24;
            sparkTexture =
                new Texture2D(size, size, TextureFormat.RGBA32, false)
                {
                    name = "3B39.2 Laser Spark",
                    filterMode = FilterMode.Bilinear,
                    wrapMode = TextureWrapMode.Clamp
                };
            var pixels = new Color32[size * size];
            var center = (size - 1) * 0.5f;
            for (var y = 0; y < size; y++)
            {
                for (var x = 0; x < size; x++)
                {
                    var dx = (x - center) / center;
                    var dy = (y - center) / center;
                    var alpha = Mathf.Clamp01(
                        1f - Mathf.Sqrt(dx * dx + dy * dy));
                    pixels[y * size + x] = new Color32(
                        255,
                        255,
                        255,
                        (byte)(alpha * alpha * 255f));
                }
            }
            sparkTexture.SetPixels32(pixels);
            sparkTexture.Apply(false, false);

            var shader = Shader.Find("Particles/Additive") ??
                Shader.Find("Sprites/Default");
            if (shader == null)
            {
                Debug.LogError(
                    "[DEBUG-3b392] Could not find a spark particle shader.");
                return null;
            }
            sparkMaterial = new Material(shader)
            {
                name = "3B39.2 Laser Spark"
            };
            sparkMaterial.mainTexture = sparkTexture;
            sparkMaterial.color = Color.white;
            return sparkMaterial;
        }

        private LaserLineState CreateLaserVisuals(string eyeName)
        {
            return new LaserLineState(
                CreateLaserLine(
                    eyeName + " DVD Laser Glow",
                    LaserGlowWidth,
                    97),
                CreateLaserLine(
                    eyeName + " DVD Laser Beam",
                    LaserBeamWidth,
                    98),
                CreateLaserLine(
                    eyeName + " DVD Laser Core",
                    LaserCoreWidth,
                    99));
        }

        private LineRenderer CreateLaserLine(
            string objectName,
            float width,
            int sortingOrder)
        {
            var lineObject = new GameObject(objectName);
            lineObject.transform.SetParent(transform, false);
            var line = lineObject.AddComponent<LineRenderer>();
            line.useWorldSpace = true;
            line.positionCount = LaserSegments;
            line.startWidth = width;
            line.endWidth = width;
            line.numCapVertices = 3;
            line.numCornerVertices = 2;
            line.textureMode = LineTextureMode.Stretch;
            line.alignment = LineAlignment.View;
            line.sortingLayerName = "Default";
            line.sortingOrder = sortingOrder;
            line.material = GetLaserLineMaterial();
            line.enabled = false;
            return line;
        }

        private Material GetLaserLineMaterial()
        {
            if (laserLineMaterial != null)
            {
                return laserLineMaterial;
            }

            var shader = Shader.Find("Sprites/Default") ??
                Shader.Find("Unlit/Color");
            if (shader == null)
            {
                Debug.LogError(
                    "[DEBUG-3b392] Could not find a laser-line shader.");
                return null;
            }

            laserLineMaterial = new Material(shader)
            {
                name = "3B39.2 DVD Laser"
            };
            laserLineMaterial.color = Color.white;
            return laserLineMaterial;
        }

        private void SetLaserDamageEnabled(bool enabled)
        {
            foreach (var member in members)
            {
                member.SetDamageBeamEnabled(enabled);
            }
        }

        private Vector2 ClampPosition(Vector2 position)
        {
            return new Vector2(
                Mathf.Clamp(position.x, minimumX, maximumX),
                Mathf.Clamp(position.y, minimumY, maximumY));
        }

        private void OnDestroy()
        {
            if (laserLineMaterial != null)
            {
                Destroy(laserLineMaterial);
                laserLineMaterial = null;
            }
            if (sparkMaterial != null)
            {
                Destroy(sparkMaterial);
                sparkMaterial = null;
            }
            if (sparkTexture != null)
            {
                Destroy(sparkTexture);
                sparkTexture = null;
            }
            lasers.Clear();
            members.Clear();
        }

        private sealed class GroupMember
        {
            internal GroupMember(
                BarrierEnemy barrier,
                UnitObject unit,
                Health health,
                Rigidbody2D body,
                Vector2 velocity,
                LaserLineState lines,
                DamageBeamState damageBeam,
                LaserSparkState sparks)
            {
                Barrier = barrier;
                Unit = unit;
                Health = health;
                Body = body;
                Velocity = velocity;
                GlowLine = lines.Glow;
                BeamLine = lines.Beam;
                CoreLine = lines.Core;
                DamageBeam = damageBeam;
                Sparks = sparks;
                JitterSeed =
                    Mathf.Abs(barrier.GetInstanceID() % 1000) * 0.013f;
            }

            internal BarrierEnemy Barrier { get; }
            internal UnitObject Unit { get; }
            internal Health Health { get; }
            internal Rigidbody2D Body { get; }
            internal Vector2 Velocity { get; set; }
            internal LineRenderer GlowLine { get; }
            internal LineRenderer BeamLine { get; }
            internal LineRenderer CoreLine { get; }
            internal DamageBeamState DamageBeam { get; }
            internal LaserSparkState Sparks { get; }
            internal float JitterSeed { get; }

            internal void SetSparksActive(bool active)
            {
                if (Sparks == null || Sparks.Renderer == null)
                {
                    return;
                }

                Sparks.Renderer.enabled = active;
                if (Sparks.System != null)
                {
                    if (active)
                    {
                        if (!Sparks.System.isPlaying)
                        {
                            Sparks.System.Play();
                        }
                    }
                    else if (Sparks.System.isPlaying)
                    {
                        Sparks.System.Stop(
                            true,
                            ParticleSystemStopBehavior.StopEmittingAndClear);
                    }
                }
            }

            internal void SetLinesEnabled(bool enabled)
            {
                if (GlowLine != null)
                {
                    GlowLine.enabled = enabled;
                }
                if (BeamLine != null)
                {
                    BeamLine.enabled = enabled;
                }
                if (CoreLine != null)
                {
                    CoreLine.enabled = enabled;
                }
            }

            internal void SetDamageBeamEnabled(bool enabled)
            {
                if (DamageBeam == null ||
                    DamageBeam.Damage == null ||
                    DamageBeam.Collider == null)
                {
                    return;
                }

                var wasEnabled =
                    DamageBeam.GameObject.activeSelf &&
                    DamageBeam.Damage.enabled;
                if (enabled && !wasEnabled &&
                    DamageDealtField != null)
                {
                    DamageDealtField.SetValue(
                        DamageBeam.Damage,
                        false);
                }
                DamageBeam.GameObject.SetActive(enabled);
                DamageBeam.Collider.enabled = enabled;
                DamageBeam.Damage.enabled = enabled;
            }
        }

        private sealed class LaserState
        {
            internal LaserState(GameObject root)
            {
                Root = root;
            }

            internal GameObject Root { get; }
        }

        private sealed class DamageBeamState
        {
            internal DamageBeamState(
                Transform transform,
                BoxCollider2D collider,
                DealDamageOnCollision damage)
            {
                Transform = transform;
                Collider = collider;
                Damage = damage;
            }

            internal GameObject GameObject => Transform.gameObject;
            internal Transform Transform { get; }
            internal BoxCollider2D Collider { get; }
            internal DealDamageOnCollision Damage { get; }
        }

        private sealed class LaserSparkState
        {
            internal LaserSparkState(
                Transform transform,
                ParticleSystem system,
                ParticleSystemRenderer renderer)
            {
                Transform = transform;
                System = system;
                Renderer = renderer;
            }

            internal Transform Transform { get; }
            internal ParticleSystem System { get; }
            internal ParticleSystemRenderer Renderer { get; }
        }

        private sealed class LaserLineState
        {
            internal LaserLineState(
                LineRenderer glow,
                LineRenderer beam,
                LineRenderer core)
            {
                Glow = glow;
                Beam = beam;
                Core = core;
            }

            internal LineRenderer Glow { get; }
            internal LineRenderer Beam { get; }
            internal LineRenderer Core { get; }
        }
    }
}
