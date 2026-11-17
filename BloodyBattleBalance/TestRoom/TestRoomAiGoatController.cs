#if false
// 3BAI2.1 legacy combat AI. Disabled while the new evasion stack is built.
using System.Collections;
using System.Diagnostics;
using HarmonyLib;
using UnityEngine;

namespace BloodyBattleBalance.TestRoom
{
    internal sealed class TestRoomAiGoatController : MonoBehaviour
    {
        private const float SpawnOffsetInTiles = 2f;
        private const float SpawnTimeoutSeconds = 8f;
        private const float AiMaxHealth = 9999f;

        private static TestRoomAiGoatController instance;

        private PlayerFarming leader;
        private PlayerFarming goat;
        private PlayerWeapon goatWeapon;
        private TestRoomAiGoatBehaviorTree behaviorTree;
        private Vector2 movementInput;
        private Vector2 dodgeDirection;
        private Coroutine spawnRoutine;
        private bool spawning;
        private bool removing;
        private bool shuttingDown;
        private bool coopStateCaptured;
        private bool originalTemporaryDisableRemoval;
        private bool originalPreventRecycleInCurrentRoom;
        private bool originalDisableCoopSpawnWhileButtonHeld;
        private bool originalGoatForceWeapons;
        private bool goatWeaponStateCaptured;
        private int attackRequestFrame = -1;
        private bool dodgeRequestActive;
        private bool loggedAttackRequest;
        private bool loggedDodgeRequest;
        private bool comboCancelArmed;
        private bool comboRollPending;
        private bool comboFollowupArmed;
        private float comboRollRequestedAt;
        private float comboFollowupAt;
        private int comboRollSide = 1;
        private int normalAttackRequests;
        private int comboFollowupRequests;
        private int hazardDodgeRequests;
        private int comboRollRequests;
        private int dodgeStarts;
        private int comboDodgeStarts;
        private int comboStateRescues;
        private int damageEvents;
        private int loggedDamageEvents;
        private int damageInterceptEntries;
        private int loggedDamageInterceptEntries;
        private int hpDamageEvents;
        private int loggedHpDamageEvents;
        private int projectileDamagePassThroughEvents;
        private int loggedProjectileDamagePassThroughs;
        private int imminentEvasionEvents;
        private int loggedImminentEvasions;
        private float nextWeaponMaintenanceAt;
        private float hpDamageTaken;
        private float lastObservedHp;
        private string lastDamageSource = "<none>";
        private long frameSamples;
        private double frameTimeTotalMs;
        private double maxFrameMs;
        private int framesOver25Ms;
        private int framesOver50Ms;
        private double aiTickTotalMs;
        private double maxAiTickMs;

        internal PlayerFarming Leader => leader;

        internal PlayerFarming Goat => goat;

        internal bool IsDodgePending => dodgeRequestActive;

        internal string DecisionLabel =>
            behaviorTree != null
                ? behaviorTree.CurrentAction
                : "待机";

        internal bool IsActive =>
            goat != null &&
            goat.gameObject != null &&
            goat.gameObject.activeInHierarchy;

        internal bool IsBusy => spawning || removing;

        internal bool IsAvailable =>
            leader != null &&
            TestRoomController.IsInTestRoom &&
            (IsActive || PlayerFarming.playersCount == 1);

        internal void Initialize(PlayerFarming owner)
        {
            instance = this;
            leader = owner;
            CaptureCoopState();
        }

        internal void Tick()
        {
            if (!TestRoomController.IsInTestRoom ||
                leader == null ||
                !IsActive ||
                Time.timeScale <= 0f ||
                goat.IsKnockedOut)
            {
                Halt();
                return;
            }

            UpdateDodgeRequestState();
            UpdateComboFollowupState();
            UpdateComboRollWatchdog();
            MaintainAiHealthPolicy();
            MaintainAiAxe();
            TrackFrameTiming();
            var tickStartedAt = Stopwatch.GetTimestamp();
            behaviorTree?.Tick();
            var tickElapsedMs = ElapsedMilliseconds(tickStartedAt);
            aiTickTotalMs += tickElapsedMs;
            if (tickElapsedMs > maxAiTickMs)
            {
                maxAiTickMs = tickElapsedMs;
            }
        }

        internal void Halt()
        {
            movementInput = Vector2.zero;
            attackRequestFrame = -1;
            dodgeRequestActive = false;
            comboCancelArmed = false;
            comboRollPending = false;
            comboFollowupArmed = false;
        }

        internal void SetMovement(Vector2 movement)
        {
            movementInput = movement;
        }

        internal void StopMovement()
        {
            movementInput = Vector2.zero;
        }

        internal void SetDodgeDirection(Vector2 direction)
        {
            dodgeDirection =
                direction.sqrMagnitude > 0.001f
                    ? direction.normalized
                    : Vector2.zero;
        }

        internal void RequestAttack()
        {
            normalAttackRequests++;
            if (comboFollowupArmed)
            {
                comboFollowupRequests++;
            }

            attackRequestFrame = Time.frameCount + 1;
            comboCancelArmed = true;
            comboFollowupArmed = false;
            if (!loggedAttackRequest)
            {
                loggedAttackRequest = true;
                Plugin.Log?.LogInfo(
                    "[3BAI2.0] First AI attack request queued.");
            }
        }

        internal void RequestDodge(bool comboRoll = false)
        {
            if (!dodgeRequestActive)
            {
                if (comboRoll)
                {
                    comboRollRequests++;
                }
                else
                {
                    hazardDodgeRequests++;
                }
            }

            dodgeRequestActive = true;
            movementInput = dodgeDirection;
            if (goat != null && goat.playerController != null)
            {
                goat.playerController.xDir = dodgeDirection.x;
                goat.playerController.yDir = dodgeDirection.y;
                goat.playerController.forceDir = Utils.GetAngle(
                    Vector3.zero,
                    dodgeDirection);
                goat.state.facingAngle =
                    goat.playerController.forceDir;
                goat.state.LookAngle =
                    goat.playerController.forceDir;
            }
            if (!loggedDodgeRequest)
            {
                loggedDodgeRequest = true;
                Plugin.Log?.LogInfo(
                    "[3BAI2.0] First AI dodge request queued: " +
                    $"direction={dodgeDirection}.");
            }
        }

        internal bool TryResolveIncomingDamage(
            GameObject attacker,
            Vector3 attackLocation,
            Health.AttackTypes attackType,
            Health.AttackFlags attackFlags)
        {
            if (!IsActive ||
                !TestRoomController.IsInTestRoom ||
                goat.health == null ||
                attackFlags.HasFlag(Health.AttackFlags.ForceKill))
            {
                return false;
            }

            var attackerHealth = attacker != null
                ? attacker.GetComponentInParent<Health>()
                : null;
            if (attackerHealth != null &&
                attackerHealth.team == Health.Team.PlayerTeam)
            {
                return false;
            }

            if (IsProjectileDamageSource(attacker, attackType))
            {
                projectileDamagePassThroughEvents++;
                if (loggedProjectileDamagePassThroughs < 12)
                {
                    loggedProjectileDamagePassThroughs++;
                    Plugin.Log?.LogInfo(
                        "[3BAI2.0] Projectile damage not intercepted: " +
                        $"source={(attacker != null ? attacker.name : "<none>")}, " +
                        $"type={attackType}, flags={attackFlags}, " +
                        $"state={goat.state.CURRENT_STATE}.");
                }

                return false;
            }

            if (IsDirectEnemyContact(attacker, attackType))
            {
                return false;
            }

            var goatPosition =
                (Vector2)goat.transform.position;
            var harmOrigin = attacker != null
                ? (Vector2)attacker.transform.position
                : (Vector2)attackLocation;
            damageInterceptEntries++;
            if (loggedDamageInterceptEntries < 12)
            {
                loggedDamageInterceptEntries++;
                Plugin.Log?.LogInfo(
                    "[3BAI2.0] Incoming damage intercepted: " +
                    $"source={(attacker != null ? attacker.name : "<none>")}, " +
                    $"type={attackType}, flags={attackFlags}, " +
                    $"state={goat.state.CURRENT_STATE}.");
            }

            imminentEvasionEvents++;
            var direction = goatPosition - harmOrigin;
            if (direction.sqrMagnitude < 0.01f)
            {
                direction =
                    goatPosition - (Vector2)attackLocation;
            }

            if (direction.sqrMagnitude < 0.01f)
            {
                direction =
                    (Vector2)Utils.DegreeToVector2(
                        goat.state.facingAngle);
            }

            SetDodgeDirection(direction);
            RequestDodge();
            if (loggedImminentEvasions < 12)
            {
                loggedImminentEvasions++;
                Plugin.Log?.LogInfo(
                    "[3BAI2.0] Imminent damage evaded: " +
                    $"source={(attacker != null ? attacker.name : "<none>")}, " +
                    $"type={attackType}, flags={attackFlags}, " +
                    $"direction={dodgeDirection}.");
            }

            return true;
        }

        private static bool IsProjectileDamageSource(
            GameObject attacker,
            Health.AttackTypes attackType)
        {
            if (attackType == Health.AttackTypes.Projectile ||
                attackType == Health.AttackTypes.Bullet)
            {
                return true;
            }

            return
                attacker != null &&
                (attacker.GetComponentInParent<Projectile>() != null ||
                 attacker.GetComponentInParent<TennisBall>() != null);
        }

        private static bool IsDirectEnemyContact(
            GameObject attacker,
            Health.AttackTypes attackType)
        {
            if (attacker == null ||
                attackType == Health.AttackTypes.Projectile ||
                attackType == Health.AttackTypes.Bullet ||
                attackType == Health.AttackTypes.Poison ||
                attackType == Health.AttackTypes.Ice ||
                attackType == Health.AttackTypes.Charm ||
                attackType == Health.AttackTypes.Electrified ||
                attackType == Health.AttackTypes.Burn)
            {
                return false;
            }

            return
                attacker.GetComponentInParent<UnitObject>() != null;
        }

        internal bool CanRequestAttack()
        {
            if (goat == null || attackRequestFrame >= Time.frameCount)
            {
                return false;
            }

            var currentState = goat.state.CURRENT_STATE;
            if (comboFollowupArmed &&
                currentState == StateMachine.State.Dodging &&
                Time.time >= comboFollowupAt)
            {
                return true;
            }

            return
                currentState == StateMachine.State.Idle ||
                currentState == StateMachine.State.Moving;
        }

        internal bool ShouldCancelNormalAttackRecovery
        {
            get
            {
                if (!comboCancelArmed ||
                    goat == null ||
                    goat.playerWeapon == null)
                {
                    return false;
                }

                var currentState = goat.state.CURRENT_STATE;
                return
                    currentState == StateMachine.State.RecoverFromAttack ||
                    (currentState == StateMachine.State.Attacking &&
                     goat.playerWeapon.CurrentAttackState ==
                     PlayerWeapon.AttackState.CanBreak);
            }
        }

        internal void StartComboCancelRoll()
        {
            if (goat == null)
            {
                return;
            }

            comboCancelArmed = false;
            comboRollPending = true;
            comboFollowupArmed = false;
            comboRollRequestedAt = Time.time;

            var sideAngle =
                goat.state.facingAngle + 90f * comboRollSide;
            comboRollSide = -comboRollSide;
            SetDodgeDirection(
                (Vector2)Utils.DegreeToVector2(sideAngle));
            StopMovement();
            RequestDodge(true);
        }

        internal bool CanRequestDodge()
        {
            if (goat == null)
            {
                return false;
            }

            var currentState = goat.state.CURRENT_STATE;
            return
                currentState == StateMachine.State.Idle ||
                currentState == StateMachine.State.Moving ||
                currentState == StateMachine.State.Attacking ||
                currentState == StateMachine.State.SignPostAttack ||
                currentState == StateMachine.State.RecoverFromAttack ||
                currentState == StateMachine.State.ChargingHeavyAttack;
        }

        private void UpdateDodgeRequestState()
        {
            if (!dodgeRequestActive || goat == null)
            {
                return;
            }

            if (goat.state.CURRENT_STATE != StateMachine.State.Dodging)
            {
                return;
            }

            dodgeRequestActive = false;
            dodgeStarts++;
            movementInput = Vector2.zero;
            if (!comboRollPending)
            {
                return;
            }

            comboRollPending = false;
            comboDodgeStarts++;
            comboFollowupArmed = true;
            comboFollowupAt = Time.time + 0.04f;
        }

        private void UpdateComboRollWatchdog()
        {
            if (!comboRollPending ||
                goat == null ||
                goat.playerWeapon == null ||
                Time.time < comboRollRequestedAt + 0.75f)
            {
                return;
            }

            var currentState = goat.state.CURRENT_STATE;
            if (currentState != StateMachine.State.Attacking &&
                currentState != StateMachine.State.RecoverFromAttack)
            {
                comboRollPending = false;
                return;
            }

            comboRollPending = false;
            comboCancelArmed = false;
            comboStateRescues++;
            goat.playerWeapon.StopAttackRoutine();
            if (currentState == StateMachine.State.Attacking)
            {
                var sideAngle =
                    goat.state.facingAngle + 90f * comboRollSide;
                SetMovement(
                    (Vector2)Utils.DegreeToVector2(sideAngle));
            }

            if (comboStateRescues == 1)
            {
                Plugin.Log?.LogWarning(
                    "[3BAI2.0] Combo roll watchdog released a stuck attack: " +
                    $"state={currentState}, " +
                    $"attackState={goat.playerWeapon.CurrentAttackState}.");
            }
        }

        private void UpdateComboFollowupState()
        {
            if (!comboFollowupArmed ||
                goat == null ||
                goat.state.CURRENT_STATE ==
                StateMachine.State.Dodging)
            {
                return;
            }

            comboFollowupArmed = false;
        }

        internal void Face(float angle)
        {
            if (goat == null)
            {
                return;
            }

            goat.state.facingAngle = angle;
            goat.state.LookAngle = angle;
        }

        internal void Toggle()
        {
            if (IsBusy || shuttingDown)
            {
                return;
            }

            if (IsActive)
            {
                RemoveAiGoat("toggle");
                return;
            }

            if (!CanSpawn())
            {
                return;
            }

            spawnRoutine = StartCoroutine(SpawnAiGoat());
        }

        internal void Shutdown()
        {
            if (shuttingDown)
            {
                return;
            }

            shuttingDown = true;
            movementInput = Vector2.zero;

            if (spawnRoutine != null)
            {
                StopCoroutine(spawnRoutine);
                spawnRoutine = null;
            }

            spawning = false;
            if (goat != null || PlayerFarming.playersCount > 1)
            {
                RemoveAiGoat("shutdown");
            }
            else
            {
                RestoreCoopState();
            }

            leader = null;
            TestRoomAiGoatDangerCache.Clear();
            if (instance == this)
            {
                instance = null;
            }
        }

        private bool CanSpawn()
        {
            if (!TestRoomController.IsInTestRoom ||
                leader == null ||
                CoopManager.Instance == null)
            {
                Plugin.Log?.LogWarning(
                    "[3BAI2.0] AI Goat cannot spawn: test-room or CoopManager is unavailable.");
                return false;
            }

            if (PlayerFarming.playersCount != 1)
            {
                Plugin.Log?.LogWarning(
                    "[3BAI2.0] AI Goat requires a single-player test-room session: " +
                    $"players={PlayerFarming.playersCount}.");
                return false;
            }

            return true;
        }

        private IEnumerator SpawnAiGoat()
        {
            spawning = true;
            CaptureCoopState();
            CoopManager.Instance.temporaryDisableRemoval = true;

            Plugin.Log?.LogInfo(
                "[3BAI2.0] Spawning AI Goat in the test room.");
            CoopManager.Instance.SpawnCoopPlayer(1, false, -1f);

            var deadline =
                Time.realtimeSinceStartup + SpawnTimeoutSeconds;
            while (PlayerFarming.playersCount < 2 &&
                   Time.realtimeSinceStartup < deadline &&
                   !shuttingDown)
            {
                yield return null;
            }

            if (shuttingDown ||
                PlayerFarming.playersCount < 2 ||
                PlayerFarming.players.Count < 2 ||
                PlayerFarming.players[1] == null)
            {
                Plugin.Log?.LogError(
                    "[3BAI2.0] AI Goat spawn timed out or was interrupted: " +
                    $"players={PlayerFarming.playersCount}, " +
                    $"shuttingDown={shuttingDown}.");
                spawning = false;
                spawnRoutine = null;
                RestoreCoopState();
                yield break;
            }

            while (Time.realtimeSinceStartup < deadline &&
                   !shuttingDown)
            {
                goat = FindSpawnedGoat(existingPlayers);
                if (goat != null)
                {
                    break;
                }

                yield return null;
            }

            if (goat == null)
            {
                goat = PlayerFarming.players[1];
                Plugin.Log?.LogWarning(
                    "[3BAI2.3] Coop goat identity was not ready; " +
                    $"falling back to players[1]={goat.name}, " +
                    $"isGoat={goat.IsGoat}.");
            }
            if (!goat.IsGoat)
            {
                goat.IsGoat = true;
                Plugin.Log?.LogWarning(
                    "[3BAI2.3] Coop goat identity normalized after late " +
                    "initialization.");
                goat.SetSkin();
            }
            goat.EnableCoopFeatures = true;
            ConfigureAiHealth();
            EquipPrototypeWeapon();
            LogWeaponConfiguration();
            PositionGoatForSpawn();
            ResetRuntimeMetrics();
            if (goat.health != null)
            {
                ((Health)goat.health).OnDamaged +=
                    HandleGoatDamaged;
                goat.health.OnHPUpdated +=
                    HandleGoatHpUpdated;
            }
            TestRoomAiGoatDangerCache.RebuildActive();
            behaviorTree = new TestRoomAiGoatBehaviorTree(this);
            loggedAttackRequest = false;
            loggedDodgeRequest = false;
            spawning = false;
            spawnRoutine = null;

            Plugin.Log?.LogInfo(
                "[3BAI2.0] AI Goat active: " +
                $"player={goat.name}, isGoat={goat.IsGoat}, " +
                $"weapon={goat.currentWeapon}, " +
                $"independentCombat=true.");
        }

        private void EquipPrototypeWeapon()
        {
            goatWeapon = goat != null ? goat.playerWeapon : null;
            if (goatWeapon == null)
            {
                Plugin.Log?.LogError(
                    "[3BAI2.0] AI Goat has no PlayerWeapon.");
                return;
            }

            originalGoatForceWeapons = goatWeapon.ForceWeapons;
            goatWeaponStateCaptured = true;
            goatWeapon.ForceWeapons = true;
            goatWeapon.SetWeapon(EquipmentType.Axe, 1);
        }

        private void LogWeaponConfiguration()
        {
            Plugin.Log?.LogInfo(
                "[3BAI2.0] AI weapon configured: " +
                $"weapon={(goat != null ? goat.currentWeapon.ToString() : "<none>")}, " +
                "policy=precontact-dodge.");
        }

        private void PositionGoatForSpawn()
        {
            if (goat == null || leader == null)
            {
                return;
            }

            var facing =
                (Vector2)Utils.DegreeToVector2(leader.state.facingAngle);
            var position =
                leader.transform.position -
                (Vector3)(facing * SpawnOffset());
            position.z = leader.transform.position.z;

            goat.transform.position = position;
            goat.state.facingAngle = leader.state.facingAngle;
            var body = goat.GetComponent<Rigidbody2D>();
            if (body != null)
            {
                body.position = position;
                body.velocity = Vector2.zero;
                body.angularVelocity = 0f;
            }

            Physics2D.SyncTransforms();
            movementInput = Vector2.zero;
        }

        private void RemoveAiGoat(string reason)
        {
            if (removing)
            {
                return;
            }

            removing = true;
            Halt();
            behaviorTree = null;

            var current = goat;
            if (current != null && current.health != null)
            {
                ((Health)current.health).OnDamaged -=
                    HandleGoatDamaged;
                current.health.OnHPUpdated -=
                    HandleGoatHpUpdated;
            }
            goat = null;
            if (current != null &&
                CoopManager.Instance != null &&
                PlayerFarming.players.Contains(current))
            {
                CoopManager.Instance.RemoveCoopPlayer(
                    current,
                    true,
                    false,
                    false);
            }

            if (CoopManager.Instance != null)
            {
                CoopManager.Instance.disableCoopSpawnWhileButtonHeld = false;
                CoopManager.CoopActive = false;
                CoopManager.EnableCoopBlockers(false, true);
            }

            if (leader != null)
            {
                PlayerFarming.SetMainPlayer(leader);
            }
            RestoreGoatWeaponState();
            DifficultyManager.LoadCurrentDifficulty();
            RestoreCoopState();
            LogRuntimeSummary(reason);
            removing = false;

            Plugin.Log?.LogInfo(
                "[3BAI2.0] AI Goat closed: " +
                $"reason={reason}, players={PlayerFarming.playersCount}.");
        }

        private void ResetRuntimeMetrics()
        {
            normalAttackRequests = 0;
            comboFollowupRequests = 0;
            hazardDodgeRequests = 0;
            comboRollRequests = 0;
            dodgeStarts = 0;
            comboDodgeStarts = 0;
            comboStateRescues = 0;
            damageEvents = 0;
            loggedDamageEvents = 0;
            damageInterceptEntries = 0;
            loggedDamageInterceptEntries = 0;
            hpDamageEvents = 0;
            loggedHpDamageEvents = 0;
            projectileDamagePassThroughEvents = 0;
            loggedProjectileDamagePassThroughs = 0;
            imminentEvasionEvents = 0;
            loggedImminentEvasions = 0;
            hpDamageTaken = 0f;
            lastDamageSource = "<none>";
            frameSamples = 0;
            frameTimeTotalMs = 0d;
            maxFrameMs = 0d;
            framesOver25Ms = 0;
            framesOver50Ms = 0;
            aiTickTotalMs = 0d;
            maxAiTickMs = 0d;
        }

        private void TrackFrameTiming()
        {
            var frameMs = Time.unscaledDeltaTime * 1000d;
            frameSamples++;
            frameTimeTotalMs += frameMs;
            if (frameMs > maxFrameMs)
            {
                maxFrameMs = frameMs;
            }

            if (frameMs > 25d)
            {
                framesOver25Ms++;
            }

            if (frameMs > 50d)
            {
                framesOver50Ms++;
            }
        }

        private void LogRuntimeSummary(string reason)
        {
            if (frameSamples <= 0)
            {
                return;
            }

            var averageFrameMs =
                frameTimeTotalMs / frameSamples;
            var averageAiTickMs =
                aiTickTotalMs / frameSamples;
            Plugin.Log?.LogInfo(
                "[3BAI2.0] Runtime summary: " +
                $"reason={reason}, frames={frameSamples}, " +
                $"avgFrameMs={averageFrameMs:F2}, " +
                $"maxFrameMs={maxFrameMs:F2}, " +
                $"framesOver25Ms={framesOver25Ms}, " +
                $"framesOver50Ms={framesOver50Ms}, " +
                $"avgAiTickMs={averageAiTickMs:F4}, " +
                $"maxAiTickMs={maxAiTickMs:F4}, " +
                $"normalAttacks={normalAttackRequests}, " +
                $"comboFollowups={comboFollowupRequests}, " +
                $"hazardDodges={hazardDodgeRequests}, " +
                $"comboRolls={comboRollRequests}, " +
                $"dodgeStarts={dodgeStarts}, " +
                $"comboDodgeStarts={comboDodgeStarts}, " +
                $"comboRescues={comboStateRescues}, " +
                $"damageIntercepts={damageInterceptEntries}, " +
                $"projectilePassThroughs={projectileDamagePassThroughEvents}, " +
                $"hitEvents={damageEvents}, " +
                $"hpDamageEvents={hpDamageEvents}, " +
                $"hpDamageTaken={hpDamageTaken:F1}, " +
                $"imminentEvasions={imminentEvasionEvents}.");
        }

        private void HandleGoatDamaged(
            GameObject attacker,
            Vector3 attackLocation,
            float damage,
            Health.AttackTypes attackType,
            Health.AttackFlags attackFlags)
        {
            damageEvents++;
            lastDamageSource =
                attacker != null ? attacker.name : "<none>";
            if (loggedDamageEvents >= 12)
            {
                return;
            }

            loggedDamageEvents++;
            Plugin.Log?.LogInfo(
                "[3BAI2.0] AI hit event: " +
                $"source={lastDamageSource}, rawDamage={damage:F1}, " +
                $"type={attackType}, flags={attackFlags}, " +
                $"state={(goat != null ? goat.state.CURRENT_STATE.ToString() : "<gone>")}, " +
                $"hp={(goat != null && goat.health != null ? goat.health.HP : 0f):F1}, " +
                $"godMode={(goat != null && goat.health != null ? goat.health.GodMode.ToString() : "<gone>")}, " +
                $"invincible={(goat != null && goat.health != null && goat.health.invincible)}, " +
                $"untouchable={(goat != null && goat.health != null && goat.health.untouchable)}, " +
                $"dodgePending={dodgeRequestActive}, " +
                $"comboPending={comboRollPending}.");
        }

        private void HandleGoatHpUpdated(HealthPlayer health)
        {
            if (health == null)
            {
                return;
            }

            var currentHp = health.HP;
            var delta = lastObservedHp - currentHp;
            lastObservedHp = currentHp;
            if (delta <= 0.0001f)
            {
                return;
            }

            hpDamageEvents++;
            hpDamageTaken += delta;
            if (loggedHpDamageEvents >= 12)
            {
                return;
            }

            loggedHpDamageEvents++;
            Plugin.Log?.LogInfo(
                "[3BAI2.0] AI HP loss: " +
                $"source={lastDamageSource}, amount={delta:F1}, " +
                $"hp={currentHp:F1}/{health.totalHP:F1}, " +
                $"state={(goat != null ? goat.state.CURRENT_STATE.ToString() : "<gone>")}.");
        }

        private void ConfigureAiHealth()
        {
            if (goat == null || goat.health == null)
            {
                return;
            }

            var health = goat.health;
            health.IgnoreLocationHPBuff = true;
            health.DamageModifier = 1f;
            health.GodMode = Health.CheatMode.None;
            health.invincible = false;
            health.untouchable = false;
            health.totalHP = AiMaxHealth;
            health.HP = AiMaxHealth;
            lastObservedHp = health.HP;
            Plugin.Log?.LogInfo(
                "[3BAI2.0] AI health configured: " +
                $"hp={health.HP:F0}/{health.totalHP:F0}, " +
                $"godMode={health.GodMode}, invincible={health.invincible}, " +
                $"untouchable={health.untouchable}.");
        }

        private void MaintainAiHealthPolicy()
        {
            if (goat == null || goat.health == null)
            {
                return;
            }

            var health = goat.health;
            health.DamageModifier = 1f;
            health.GodMode = Health.CheatMode.None;
            health.invincible = false;
        }

        private void MaintainAiAxe()
        {
            if (goat == null ||
                goatWeapon == null ||
                Time.unscaledTime < nextWeaponMaintenanceAt)
            {
                return;
            }

            nextWeaponMaintenanceAt = Time.unscaledTime + 0.5f;
            if (goat.currentWeapon == EquipmentType.Axe)
            {
                return;
            }

            goatWeapon.SetWeapon(EquipmentType.Axe, 1);
            Plugin.Log?.LogWarning(
                "[3BAI2.0] AI axe restored after external weapon change: " +
                $"weapon={goat.currentWeapon}.");
        }

        private static double ElapsedMilliseconds(long startedAt)
        {
            return
                (Stopwatch.GetTimestamp() - startedAt) *
                1000d /
                Stopwatch.Frequency;
        }

        private void CaptureCoopState()
        {
            if (coopStateCaptured || CoopManager.Instance == null)
            {
                return;
            }

            originalTemporaryDisableRemoval =
                CoopManager.Instance.temporaryDisableRemoval;
            originalPreventRecycleInCurrentRoom =
                CoopManager.PreventRecycleInCurrentRoom;
            originalDisableCoopSpawnWhileButtonHeld =
                CoopManager.Instance.disableCoopSpawnWhileButtonHeld;
            coopStateCaptured = true;
        }

        private void RestoreCoopState()
        {
            if (!coopStateCaptured || CoopManager.Instance == null)
            {
                return;
            }

            CoopManager.Instance.temporaryDisableRemoval =
                originalTemporaryDisableRemoval;
            CoopManager.PreventRecycleInCurrentRoom =
                originalPreventRecycleInCurrentRoom;
            CoopManager.Instance.disableCoopSpawnWhileButtonHeld =
                originalDisableCoopSpawnWhileButtonHeld;
            coopStateCaptured = false;
        }

        private void RestoreGoatWeaponState()
        {
            if (!goatWeaponStateCaptured || goatWeapon == null)
            {
                return;
            }

            goatWeapon.ForceWeapons = originalGoatForceWeapons;
            goatWeaponStateCaptured = false;
            goatWeapon = null;
        }

        private static float SpawnOffset()
        {
            return
                TestRoomController.FloorTileSize *
                SpawnOffsetInTiles;
        }

        private void OnDisable()
        {
            Halt();
        }

        private void OnDestroy()
        {
            Shutdown();
        }

        internal static bool TryGetMovement(
            PlayerFarming player,
            out Vector2 movement)
        {
            var controller = instance;
            if (controller == null ||
                player == null ||
                player != controller.goat ||
                !controller.IsActive ||
                !TestRoomController.IsInTestRoom ||
                Time.timeScale <= 0f)
            {
                movement = Vector2.zero;
                return false;
            }

            movement = controller.movementInput;
            return true;
        }

        internal static bool TryGetAttackButton(
            PlayerFarming player,
            out bool down)
        {
            var controller = instance;
            if (!IsAiPlayer(controller, player))
            {
                down = false;
                return false;
            }

            down = controller.attackRequestFrame == Time.frameCount;
            return true;
        }

        internal static bool TryGetDodgeButton(
            PlayerFarming player,
            out bool down)
        {
            var controller = instance;
            if (!IsAiPlayer(controller, player))
            {
                down = false;
                return false;
            }

            down = controller.dodgeRequestActive;
            return true;
        }

        internal static bool SuppressButton(
            PlayerFarming player,
            out bool result)
        {
            result = false;
            return IsAiPlayer(instance, player);
        }

        private static bool IsAiPlayer(
            TestRoomAiGoatController controller,
            PlayerFarming player)
        {
            return
                controller != null &&
                player != null &&
                player == controller.goat &&
                controller.IsActive &&
                TestRoomController.IsInTestRoom &&
                Time.timeScale > 0f;
        }

        [HarmonyPatch(
            typeof(RewiredGameplayInputSource),
            nameof(RewiredGameplayInputSource.GetHorizontalAxis))]
        private static class HorizontalAxisPatch
        {
            [HarmonyPrefix]
            private static bool Prefix(
                PlayerFarming playerFarming,
                ref float __result)
            {
                Vector2 movement;
                if (!TryGetMovement(playerFarming, out movement))
                {
                    return true;
                }

                __result = movement.x;
                return false;
            }
        }

        [HarmonyPatch(
            typeof(RewiredGameplayInputSource),
            nameof(RewiredGameplayInputSource.GetVerticalAxis))]
        private static class VerticalAxisPatch
        {
            [HarmonyPrefix]
            private static bool Prefix(
                PlayerFarming playerFarming,
                ref float __result)
            {
                Vector2 movement;
                if (!TryGetMovement(playerFarming, out movement))
                {
                    return true;
                }

                __result = movement.y;
                return false;
            }
        }

        [HarmonyPatch(
            typeof(RewiredGameplayInputSource),
            nameof(RewiredGameplayInputSource.GetAttackButtonDown))]
        private static class AttackButtonDownPatch
        {
            [HarmonyPrefix]
            private static bool Prefix(
                PlayerFarming playerFarming,
                ref bool __result)
            {
                bool down;
                if (!TryGetAttackButton(playerFarming, out down))
                {
                    return true;
                }

                __result = down;
                return false;
            }
        }

        [HarmonyPatch(
            typeof(RewiredGameplayInputSource),
            nameof(RewiredGameplayInputSource.GetAttackButtonHeld))]
        private static class AttackButtonHeldPatch
        {
            [HarmonyPrefix]
            private static bool Prefix(
                PlayerFarming playerFarming,
                ref bool __result)
            {
                return !SuppressButton(playerFarming, out __result);
            }
        }

        [HarmonyPatch(
            typeof(RewiredGameplayInputSource),
            nameof(RewiredGameplayInputSource.GetAttackButtonUp))]
        private static class AttackButtonUpPatch
        {
            [HarmonyPrefix]
            private static bool Prefix(
                PlayerFarming playerFarming,
                ref bool __result)
            {
                return !SuppressButton(playerFarming, out __result);
            }
        }

        [HarmonyPatch(
            typeof(RewiredGameplayInputSource),
            nameof(RewiredGameplayInputSource.GetHeavyAttackButtonDown))]
        private static class HeavyAttackButtonDownPatch
        {
            [HarmonyPrefix]
            private static bool Prefix(
                PlayerFarming playerFarming,
                ref bool __result)
            {
                return !SuppressButton(playerFarming, out __result);
            }
        }

        [HarmonyPatch(
            typeof(RewiredGameplayInputSource),
            nameof(RewiredGameplayInputSource.GetHeavyAttackButtonHeld))]
        private static class HeavyAttackButtonHeldPatch
        {
            [HarmonyPrefix]
            private static bool Prefix(
                PlayerFarming playerFarming,
                ref bool __result)
            {
                return !SuppressButton(playerFarming, out __result);
            }
        }

        [HarmonyPatch(
            typeof(RewiredGameplayInputSource),
            nameof(RewiredGameplayInputSource.GetDodgeButtonDown))]
        private static class DodgeButtonDownPatch
        {
            [HarmonyPrefix]
            private static bool Prefix(
                PlayerFarming playerFarming,
                ref bool __result)
            {
                bool down;
                if (!TryGetDodgeButton(playerFarming, out down))
                {
                    return true;
                }

                __result = down;
                return false;
            }
        }

        [HarmonyPatch(
            typeof(RewiredGameplayInputSource),
            nameof(RewiredGameplayInputSource.GetDodgeButtonHeld))]
        private static class DodgeButtonHeldPatch
        {
            [HarmonyPrefix]
            private static bool Prefix(
                PlayerFarming playerFarming,
                ref bool __result)
            {
                return !SuppressButton(playerFarming, out __result);
            }
        }

        [HarmonyPatch(typeof(Health), nameof(Health.DealDamage))]
        private static class ImminentDamageEvasionPatch
        {
            [HarmonyPrefix]
            [HarmonyPriority(Priority.First)]
            private static bool Prefix(
                Health __instance,
                GameObject Attacker,
                Vector3 AttackLocation,
                Health.AttackTypes AttackType,
                Health.AttackFlags AttackFlags,
                ref bool __result)
            {
                var controller = instance;
                if (controller == null ||
                    controller.goat == null ||
                    controller.goat.health != __instance ||
                    !controller.TryResolveIncomingDamage(
                        Attacker,
                        AttackLocation,
                        AttackType,
                        AttackFlags))
                {
                    return true;
                }

                __result = false;
                return false;
            }
        }

        [HarmonyPatch(
            typeof(HealthPlayer),
            nameof(HealthPlayer.DealDamage))]
        private static class ImminentPlayerDamageEvasionPatch
        {
            [HarmonyPrefix]
            [HarmonyPriority(Priority.First)]
            private static bool Prefix(
                HealthPlayer __instance,
                GameObject Attacker,
                Vector3 AttackLocation,
                Health.AttackTypes AttackType,
                Health.AttackFlags AttackFlags,
                ref bool __result)
            {
                var controller = instance;
                if (controller == null ||
                    controller.goat == null ||
                    controller.goat.health != __instance ||
                    !controller.TryResolveIncomingDamage(
                        Attacker,
                        AttackLocation,
                        AttackType,
                        AttackFlags))
                {
                    return true;
                }

                __result = false;
                return false;
            }
        }

    }
}
#endif

#if true
// 3BAI2.3 movement-first projectile evasion. No target selection, attacks,
// weapons, melee/AOE avoidance, damage interception, or combat diagnostics.
using System.Collections;
using System.Collections.Generic;
using System.Diagnostics;
using System.Reflection;
using HarmonyLib;
using UnityEngine;

namespace BloodyBattleBalance.TestRoom
{
    internal sealed class TestRoomAiGoatController : MonoBehaviour
    {
        private const float SpawnOffsetInTiles = 2f;
        private const float SpawnTimeoutSeconds = 8f;
        private const float AiMaxHealth = 9999f;
        private const float PlanningInterval = 0.03f;
        private const float EvasionHorizon = 0.75f;
        private const float MoveCommitSeconds = 0.18f;

        private static readonly AccessTools.FieldRef<Projectile, float>
            ProjectileRadiusAccessor =
                AccessTools.FieldRefAccess<Projectile, float>("radius");

        private static readonly AccessTools.FieldRef<TennisBall, float>
            TennisSpeedAccessor =
                AccessTools.FieldRefAccess<TennisBall, float>("speed");

        private static readonly AccessTools.FieldRef<TennisBall, float>
            TennisTurnSpeedAccessor =
                AccessTools.FieldRefAccess<TennisBall, float>("turnSpeed");

        private static readonly AccessTools.FieldRef<TennisBall, float>
            TennisLifetimeAccessor =
                AccessTools.FieldRefAccess<TennisBall, float>("lifetime");

        private static readonly string[] SuppressedButtonMethods =
        {
            nameof(RewiredGameplayInputSource.GetPauseButtonDown),
            nameof(RewiredGameplayInputSource.GetMenuButtonDown),
            nameof(RewiredGameplayInputSource.GetMenuButtonHeld),
            nameof(RewiredGameplayInputSource.GetAttackButtonDown),
            nameof(RewiredGameplayInputSource.GetAttackButtonHeld),
            nameof(RewiredGameplayInputSource.GetAttackButtonUp),
            nameof(RewiredGameplayInputSource.GetHeavyAttackButtonDown),
            nameof(RewiredGameplayInputSource.GetHeavyAttackButtonHeld),
            nameof(RewiredGameplayInputSource.GetDodgeRollButtonDown),
            nameof(RewiredGameplayInputSource.GetCurseButtonDown),
            nameof(RewiredGameplayInputSource.GetCurseButtonHeld),
            nameof(RewiredGameplayInputSource.GetCurseButtonUp),
            nameof(RewiredGameplayInputSource.GetInteractButtonDown),
            nameof(RewiredGameplayInputSource.GetInteractButtonHeld),
            nameof(RewiredGameplayInputSource.GetInteractButtonUp),
            nameof(RewiredGameplayInputSource.GetInteract2ButtonDown),
            nameof(RewiredGameplayInputSource.GetInteract2ButtonHeld),
            nameof(RewiredGameplayInputSource.GetInteract3ButtonDown),
            nameof(RewiredGameplayInputSource.GetInteract3ButtonHeld),
            nameof(RewiredGameplayInputSource.GetInteract4ButtonDown),
            nameof(RewiredGameplayInputSource.GetPlaceMoveUpgradeButtonDown),
            nameof(RewiredGameplayInputSource.GetPlaceMoveUpgradeButtonHeld),
            nameof(RewiredGameplayInputSource.GetRemoveFlipButtonDown),
            nameof(RewiredGameplayInputSource.GetRemoveFlipButtonHeld),
            nameof(RewiredGameplayInputSource.GetTrackQuestButtonDown),
            nameof(RewiredGameplayInputSource.GetTrackQuestButtonHeld),
            nameof(RewiredGameplayInputSource.GetReturnToBaseButtonHeld),
            nameof(RewiredGameplayInputSource.GetAbilityButtonHeld),
            nameof(RewiredGameplayInputSource.GetMeditateButtonDown),
            nameof(RewiredGameplayInputSource.GetMeditateButtonHeld),
            nameof(RewiredGameplayInputSource.GetAdvanceDialogueButtonDown),
            nameof(RewiredGameplayInputSource.GetBleatButtonDown),
            nameof(RewiredGameplayInputSource.GetBleatButtonHeld),
            nameof(RewiredGameplayInputSource.GetBleatButtonUp),
            nameof(RewiredGameplayInputSource.GetRelicButtonDown),
            nameof(RewiredGameplayInputSource.GetRelicButtonHeld),
            nameof(RewiredGameplayInputSource.GetCancelFishingButtonDown),
            nameof(RewiredGameplayInputSource.GetFleeceAbilityButtonDown),
            nameof(RewiredGameplayInputSource.GetFleeceAbilityButtonHeld),
            nameof(RewiredGameplayInputSource.GetAnyButtonDownExcludingMouse)
        };

        private static TestRoomAiGoatController instance;

        private PlayerFarming leader;
        private PlayerFarming goat;
        private readonly TestRoomAiGoatEvasionPlanner evasionPlanner =
            new TestRoomAiGoatEvasionPlanner();
        private readonly List<AiEvasionThreat> threats =
            new List<AiEvasionThreat>();
        private Vector2 movementInput;
        private Vector2 dodgeDirection;
        private Coroutine spawnRoutine;
        private float nextPlanningAt;
        private float lastDodgeRequestedAt;
        private float dodgeReleaseAt;
        private float requestedDodgeDuration;
        private bool dodgeRequestActive;
        private bool dodgeStartCounted;
        private AiEvasionAction currentAction;
        private string currentActionLabel = "移动待机";
        private AiEvasionDecision lastDecision;
        private float lastDecisionAt;
        private bool spawning;
        private bool removing;
        private bool shuttingDown;
        private bool coopStateCaptured;
        private bool originalTemporaryDisableRemoval;
        private bool originalPreventRecycleInCurrentRoom;
        private bool originalDisableCoopSpawnWhileButtonHeld;
        private int damageEvents;
        private int loggedDamageEvents;
        private int hpDamageEvents;
        private int loggedHpDamageEvents;
        private int planningPasses;
        private int threatSnapshotsSeen;
        private int moveDecisions;
        private int rollDecisions;
        private int noSafeDecisions;
        private int dodgeStarts;
        private int loggedDecisionChanges;
        private int loggedRollDecisions;
        private double maxDodgeEntryLatencyMs;
        private float hpDamageTaken;
        private float lastObservedHp;
        private string lastDamageSource = "<none>";
        private long frameSamples;
        private double frameTimeTotalMs;
        private double maxFrameMs;
        private int framesOver25Ms;
        private int framesOver50Ms;
        private double aiTickTotalMs;
        private double maxAiTickMs;

        internal PlayerFarming Leader => leader;

        internal PlayerFarming Goat => goat;

        internal bool IsDodgePending => dodgeRequestActive;

        internal string DecisionLabel =>
            IsActive ? currentActionLabel : "待机";

        internal bool IsActive =>
            goat != null &&
            goat.gameObject != null &&
            goat.gameObject.activeInHierarchy;

        internal bool IsBusy => spawning || removing;

        internal bool IsAvailable =>
            leader != null &&
            TestRoomController.IsInTestRoom &&
            (IsActive || PlayerFarming.playersCount == 1);

        internal void Initialize(PlayerFarming owner)
        {
            instance = this;
            leader = owner;
            CaptureCoopState();
        }

        internal void Tick()
        {
            if (!TestRoomController.IsInTestRoom ||
                leader == null ||
                !IsActive ||
                Time.timeScale <= 0f ||
                goat.IsKnockedOut)
            {
                Halt();
                return;
            }

            UpdateDodgeRequestState();
            MaintainAiHealthPolicy();
            TrackFrameTiming();
            var tickStartedAt = Stopwatch.GetTimestamp();
            UpdateProjectileEvasion();
            var tickElapsedMs = ElapsedMilliseconds(tickStartedAt);
            aiTickTotalMs += tickElapsedMs;
            if (tickElapsedMs > maxAiTickMs)
            {
                maxAiTickMs = tickElapsedMs;
            }
        }

        internal void Halt()
        {
            movementInput = Vector2.zero;
            dodgeRequestActive = false;
            dodgeStartCounted = false;
            dodgeReleaseAt = 0f;
            requestedDodgeDuration = 0f;
            currentAction = AiEvasionAction.None;
            currentActionLabel = "移动待机";
            evasionPlanner.Reset();
            threats.Clear();
        }

        internal void SetMovement(Vector2 movement)
        {
            movementInput = movement;
        }

        internal void StopMovement()
        {
            movementInput = Vector2.zero;
        }

        private void RequestDodge(Vector2 direction, float duration)
        {
            dodgeDirection =
                direction.sqrMagnitude > 0.001f
                    ? direction.normalized
                    : Vector2.zero;
            if (!dodgeRequestActive)
            {
                lastDodgeRequestedAt = Time.unscaledTime;
                dodgeStartCounted = false;
            }
            dodgeRequestActive = true;
            requestedDodgeDuration = Mathf.Max(
                Time.fixedDeltaTime,
                duration);
            movementInput = Vector2.zero;
            if (goat == null || goat.playerController == null)
            {
                return;
            }

            goat.playerController.xDir = dodgeDirection.x;
            goat.playerController.yDir = dodgeDirection.y;
            goat.playerController.forceDir = Utils.GetAngle(
                Vector3.zero,
                dodgeDirection);
            goat.state.facingAngle = goat.playerController.forceDir;
            goat.state.LookAngle = goat.playerController.forceDir;
        }

        private void CancelDodgeRequest()
        {
            dodgeRequestActive = false;
            dodgeStartCounted = false;
        }

        private void UpdateDodgeRequestState()
        {
            if (!dodgeRequestActive ||
                goat == null ||
                goat.state == null)
            {
                return;
            }

            if (goat.state.CURRENT_STATE != StateMachine.State.Dodging)
            {
                return;
            }

            if (!dodgeStartCounted)
            {
                dodgeStartCounted = true;
                dodgeStarts++;
                dodgeReleaseAt =
                    Time.unscaledTime +
                    requestedDodgeDuration;
                var entryLatencyMs =
                    (Time.unscaledTime - lastDodgeRequestedAt) * 1000d;
                maxDodgeEntryLatencyMs = System.Math.Max(
                    maxDodgeEntryLatencyMs,
                    entryLatencyMs);
                Plugin.Log?.LogInfo(
                    "[3BAI2.3] AI dodge started: " +
                    $"direction={dodgeDirection}, starts={dodgeStarts}, " +
                    $"holdDuration={requestedDodgeDuration:F3}, " +
                    $"entryLatencyMs={entryLatencyMs:F1}, " +
                    $"time={Time.unscaledTime:F3}.");
            }

            if (Time.unscaledTime < dodgeReleaseAt)
            {
                movementInput = Vector2.zero;
                currentAction = AiEvasionAction.Roll;
                currentActionLabel = "避弹翻滚中";
                return;
            }

            dodgeRequestActive = false;
            dodgeStartCounted = false;
            movementInput = Vector2.zero;
        }

        private void UpdateProjectileEvasion()
        {
            if (goat == null ||
                goat.state == null ||
                goat.playerController == null)
            {
                return;
            }

            if (goat.state.CURRENT_STATE == StateMachine.State.Dodging)
            {
                movementInput = Vector2.zero;
                currentAction = AiEvasionAction.Roll;
                currentActionLabel = "避弹翻滚中";
                return;
            }

            if (Time.unscaledTime < nextPlanningAt)
            {
                return;
            }

            nextPlanningAt = Time.unscaledTime + PlanningInterval;
            planningPasses++;
            threats.Clear();
            CollectProjectileThreats();
            threatSnapshotsSeen += threats.Count;
            if (threats.Count == 0)
            {
                CancelDodgeRequest();
                StopMovement();
                SetEvasionAction(
                    AiEvasionAction.None,
                    "移动待机",
                    default(AiEvasionDecision));
                return;
            }

            Bounds bounds;
            var hasBounds = TestRoomController.TryGetWalkableBounds(
                out bounds);
            var controller = goat.playerController;
            var timeStep = Mathf.Max(0.01f, Time.fixedDeltaTime);
            var moveDelay = Mathf.Max(
                0.03f,
                Time.unscaledDeltaTime * 2f);
            var dodgeDelay = Mathf.Max(
                0.05f,
                Time.unscaledDeltaTime * 3f);
            var dodgeDuration = Mathf.Max(
                timeStep,
                controller.DodgeDuration);
            var dodgeMultiplier =
                DataManager.Instance != null
                    ? Mathf.Max(0.01f, DataManager.Instance
                        .DodgeDistanceMultiplier)
                    : 1f;
            var dodgeStartSpeed =
                controller.DodgeSpeed *
                1.2f *
                dodgeMultiplier *
                TrinketManager.GetDodgeDistanceMultiplier(goat);
            var currentState = goat.state.CURRENT_STATE;
            var canMove =
                currentState == StateMachine.State.Idle ||
                currentState == StateMachine.State.Moving;
            var canRoll =
                canMove ||
                currentState == StateMachine.State.HitRecover ||
                (currentState == StateMachine.State.HitThrown &&
                 controller.HitTimer > 0.35f);
            var context = new AiEvasionContext
            {
                AgentPosition = goat.transform.position,
                AgentVelocity =
                    Direction(controller.forceDir) *
                    Mathf.Max(0f, controller.speed),
                AgentRadius = ResolveAgentRadius(goat),
                InitialSpeed = Mathf.Max(0f, controller.speed),
                MaxMoveSpeed = Mathf.Max(
                    0.1f,
                    controller.GetPlayerMaxSpeed()),
                DodgeStartSpeed = dodgeStartSpeed,
                DodgeCruiseSpeed = controller.DodgeSpeed,
                DodgeMaxDuration = controller.DodgeMaxDuration,
                MoveEntryDelay = moveDelay,
                DodgeEntryDelay = Mathf.Max(
                    dodgeDelay,
                    goat.DodgeDelay),
                DodgeDuration = dodgeDuration,
                Horizon = Mathf.Max(
                    EvasionHorizon,
                    dodgeDelay + dodgeDuration + timeStep * 2f),
                TimeStep = timeStep,
                CurrentTime = Time.time,
                MoveCommitSeconds = MoveCommitSeconds,
                WalkableBounds = bounds,
                HasWalkableBounds = hasBounds,
                CanMove = canMove,
                CanRoll = canRoll,
                PreviousDirection =
                    movementInput.sqrMagnitude > 0.0001f
                        ? movementInput.normalized
                        : Vector2.zero
            };

            var decision = evasionPlanner.Decide(threats, context);
            ApplyEvasionDecision(decision);
        }

        private void ApplyEvasionDecision(AiEvasionDecision decision)
        {
            lastDecision = decision;
            lastDecisionAt = Time.unscaledTime;
            switch (decision.Action)
            {
                case AiEvasionAction.Move:
                    CancelDodgeRequest();
                    SetMovement(decision.Direction * decision.SpeedScale);
                    Face(Utils.GetAngle(
                        Vector3.zero,
                        decision.Direction));
                    moveDecisions++;
                    SetEvasionAction(
                        AiEvasionAction.Move,
                        decision.SpeedScale < 0.99f
                            ? "减速避弹"
                            : "避弹移动",
                        decision);
                    break;
                case AiEvasionAction.Roll:
                    rollDecisions++;
                    SetEvasionAction(
                        AiEvasionAction.Roll,
                        "避弹翻滚",
                        decision);
                    if (!dodgeRequestActive)
                    {
                        RequestDodge(
                            decision.Direction,
                            decision.RollDuration);
                    }
                    break;
                case AiEvasionAction.NoSafeSolution:
                    noSafeDecisions++;
                    SetMovement(decision.Direction * decision.SpeedScale);
                    Face(Utils.GetAngle(
                        Vector3.zero,
                        decision.Direction));
                    SetEvasionAction(
                        AiEvasionAction.NoSafeSolution,
                        "无安全解",
                        decision);
                    break;
                default:
                    CancelDodgeRequest();
                    StopMovement();
                    SetEvasionAction(
                        AiEvasionAction.None,
                        "移动待机",
                        decision);
                    break;
            }
        }

        private void SetEvasionAction(
            AiEvasionAction action,
            string label,
            AiEvasionDecision decision)
        {
            if (currentAction == action &&
                string.Equals(
                    currentActionLabel,
                    label,
                    System.StringComparison.Ordinal))
            {
                return;
            }

            currentAction = action;
            currentActionLabel = label;
            var mayLog =
                loggedDecisionChanges < 20 ||
                (action == AiEvasionAction.Roll &&
                 loggedRollDecisions < 20);
            if (!mayLog)
            {
                return;
            }

            loggedDecisionChanges++;
            if (action == AiEvasionAction.Roll)
            {
                loggedRollDecisions++;
            }
            Plugin.Log?.LogInfo(
                "[3BAI2.3] Evasion decision changed: " +
                $"time={Time.unscaledTime:F3}, " +
                $"action={action}, label={label}, " +
                $"reason={decision.Reason}, " +
                $"direction={decision.Direction}, " +
                $"rawThreats={decision.RawThreatCount}, " +
                $"activeThreats={decision.ThreatCount}, " +
                $"moveSafe={decision.SafeMoveCount}, " +
                $"rollSafe={decision.SafeRollCount}, " +
                $"rollDuration={decision.RollDuration:F3}, " +
                $"timeToContact=" +
                (decision.FirstContactTime >= float.MaxValue
                    ? "none"
                    : decision.FirstContactTime.ToString("F3")) +
                ", " +
                $"minClearance={decision.MinimumClearance:F3}, " +
                $"wallClearance={decision.WallClearance:F3}, " +
                $"position={goat.transform.position}, " +
                $"threatId={decision.ThreatId}, " +
                $"dodgeDelay={goat.DodgeDelay:F3}, " +
                $"state={goat.state.CURRENT_STATE}.");
        }

        private void CollectProjectileThreats()
        {
            foreach (var projectile in Projectile.Projectiles)
            {
                if (projectile == null ||
                    !projectile.gameObject.activeInHierarchy ||
                    projectile.team == Health.Team.PlayerTeam ||
                    (goat.health != null &&
                     projectile.Owner == goat.health))
                {
                    continue;
                }

                var radius =
                    ProjectileRadiusAccessor != null
                        ? ProjectileRadiusAccessor(projectile)
                        : 0.5f;
                var target = projectile.GetTarget();
                var isSteering =
                    projectile.homeInOnTarget ||
                    projectile.temporaryHomeInOnTarget ||
                    Mathf.Abs(projectile.AngleIncrement) > 0.0001f ||
                    Mathf.Abs(projectile.Acceleration) > 0.0001f ||
                    Mathf.Abs(projectile.Deceleration) > 0.0001f ||
                    projectile.angleNoiseAmplitude > 0.0001f;
                var spine = projectile.Spine;
                threats.Add(new AiEvasionThreat
                {
                    Id = projectile.GetInstanceID(),
                    MotionKind = isSteering
                        ? AiEvasionMotionKind.SteeringProjectile
                        : AiEvasionMotionKind.LinearProjectile,
                    Position = projectile.transform.position,
                    Radius = Mathf.Clamp(
                        Mathf.Abs(radius),
                        0.05f,
                        2f),
                    Angle = projectile.Angle,
                    Speed = projectile.Speed,
                    SpeedMultiplier = projectile.SpeedMultiplier,
                    Acceleration = projectile.Acceleration,
                    Deceleration = projectile.Deceleration,
                    AngleIncrement = projectile.AngleIncrement,
                    NoiseAmplitude =
                        projectile.angleNoiseAmplitude,
                    NoiseFrequency =
                        projectile.angleNoiseFrequency,
                    TurnSpeed = projectile.turningSpeed,
                    TurnSpeedMultiplier =
                        projectile.turningSpeedMultiplier,
                    SpineTimeScale = spine != null
                        ? Mathf.Max(0.0001f, spine.timeScale)
                        : 1f,
                    UncertaintyRadius = isSteering
                        ? 0.12f +
                          Mathf.Min(
                              0.25f,
                              projectile.angleNoiseAmplitude *
                              0.01f)
                        : 0.03f,
                    HomesOnTarget =
                        projectile.homeInOnTarget ||
                        projectile.temporaryHomeInOnTarget,
                    TargetTracksAgent =
                        target == null ||
                        target == goat.health,
                    TargetPosition = target != null
                        ? (Vector2)target.transform.position
                        : (Vector2)goat.transform.position
                });
            }

            foreach (var ball in TennisBall.TennisBalls)
            {
                if (ball == null ||
                    !ball.gameObject.activeInHierarchy ||
                    ball.ownerUnit == null ||
                    ball.ownerUnit.team == Health.Team.PlayerTeam)
                {
                    continue;
                }

                var heading = ball.nav != null
                    ? (Vector2)ball.nav.forward
                    : Vector2.right;
                if (heading.sqrMagnitude <= 0.0001f)
                {
                    heading = Vector2.right;
                }
                heading.Normalize();
                threats.Add(new AiEvasionThreat
                {
                    Id = ball.GetInstanceID(),
                    MotionKind = AiEvasionMotionKind.TennisBall,
                    Position = ball.transform.position,
                    Radius = ResolveColliderRadius(ball, 0.25f),
                    Angle = Utils.GetAngle(Vector3.zero, heading),
                    Speed = TennisSpeedAccessor != null
                        ? TennisSpeedAccessor(ball)
                        : ball.speedBase,
                    SpeedMultiplier = 1f,
                    SpineTimeScale = 1f,
                    UncertaintyRadius = 0.12f,
                    HomesOnTarget = true,
                    TargetTracksAgent =
                        ball.targetUnit == null ||
                        ball.targetUnit == goat.health,
                    TargetPosition = ball.targetUnit != null
                        ? (Vector2)ball.targetUnit.transform.position
                        : (Vector2)goat.transform.position,
                    TurnSpeed = TennisTurnSpeedAccessor != null
                        ? TennisTurnSpeedAccessor(ball)
                        : ball.turnSpeedBase,
                    TennisBurstCurve = ball.volleyBurst,
                    TennisBurstMultiplier =
                        ball.volleyBurstMultiplier,
                    TennisLifetime =
                        TennisLifetimeAccessor != null
                            ? TennisLifetimeAccessor(ball)
                            : 0f
                });
            }
        }

        private static float ResolveAgentRadius(PlayerFarming player)
        {
            return ResolveColliderRadius(player, 0.4f);
        }

        private static float ResolveColliderRadius(
            Component component,
            float fallback)
        {
            if (component == null)
            {
                return fallback;
            }

            var collider = component.GetComponent<Collider2D>();
            if (collider == null)
            {
                collider =
                    component.GetComponentInChildren<Collider2D>(true);
            }

            if (collider == null)
            {
                return fallback;
            }

            var extents = collider.bounds.extents;
            var radius = Mathf.Max(extents.x, extents.y);
            return radius > 0.01f ? radius : fallback;
        }

        private static Vector2 Direction(float angle)
        {
            return (Vector2)Utils.DegreeToVector2(angle);
        }

        internal void Face(float angle)
        {
            if (goat == null)
            {
                return;
            }

            goat.state.facingAngle = angle;
            goat.state.LookAngle = angle;
        }

        internal void Toggle()
        {
            if (IsBusy || shuttingDown)
            {
                return;
            }

            if (IsActive)
            {
                RemoveAiGoat("toggle");
                return;
            }

            if (!CanSpawn())
            {
                return;
            }

            spawnRoutine = StartCoroutine(SpawnAiGoat());
        }

        internal void Shutdown()
        {
            if (shuttingDown)
            {
                return;
            }

            shuttingDown = true;
            movementInput = Vector2.zero;

            if (spawnRoutine != null)
            {
                StopCoroutine(spawnRoutine);
                spawnRoutine = null;
            }

            spawning = false;
            if (goat != null || PlayerFarming.playersCount > 1)
            {
                RemoveAiGoat("shutdown");
            }
            else
            {
                RestoreCoopState();
            }

            leader = null;
            if (instance == this)
            {
                instance = null;
            }
        }

        private bool CanSpawn()
        {
            if (!TestRoomController.IsInTestRoom ||
                leader == null ||
                CoopManager.Instance == null)
            {
                Plugin.Log?.LogWarning(
                    "[3BAI2.3] AI Goat cannot spawn: test-room or " +
                    "CoopManager is unavailable.");
                return false;
            }

            if (PlayerFarming.playersCount != 1)
            {
                Plugin.Log?.LogWarning(
                    "[3BAI2.3] AI Goat requires a single-player test-room " +
                    $"session: players={PlayerFarming.playersCount}.");
                return false;
            }

            return true;
        }

        private IEnumerator SpawnAiGoat()
        {
            spawning = true;
            CaptureCoopState();
            CoopManager.Instance.temporaryDisableRemoval = true;
            var existingPlayers =
                new List<PlayerFarming>(PlayerFarming.players);

            Plugin.Log?.LogInfo(
                "[3BAI2.3] Spawning AI Goat projectile-evasion prototype.");
            CoopManager.Instance.SpawnCoopPlayer(1, false, -1f);

            var deadline =
                Time.realtimeSinceStartup + SpawnTimeoutSeconds;
            while (PlayerFarming.playersCount < 2 &&
                   Time.realtimeSinceStartup < deadline &&
                   !shuttingDown)
            {
                yield return null;
            }

            if (shuttingDown ||
                PlayerFarming.playersCount < 2 ||
                PlayerFarming.players.Count < 2 ||
                PlayerFarming.players[1] == null)
            {
                Plugin.Log?.LogError(
                    "[3BAI2.3] AI Goat spawn timed out or was interrupted: " +
                    $"players={PlayerFarming.playersCount}, " +
                    $"shuttingDown={shuttingDown}.");
                spawning = false;
                spawnRoutine = null;
                RestoreCoopState();
                yield break;
            }

            while (Time.realtimeSinceStartup < deadline &&
                   !shuttingDown)
            {
                goat = FindSpawnedGoat(existingPlayers);
                if (goat != null)
                {
                    break;
                }

                yield return null;
            }

            if (goat == null)
            {
                goat = PlayerFarming.players[1];
                Plugin.Log?.LogWarning(
                    "[3BAI2.3] Coop goat identity was not ready; " +
                    $"falling back to players[1]={goat.name}, " +
                    $"isGoat={goat.IsGoat}.");
            }
            if (!goat.IsGoat)
            {
                goat.IsGoat = true;
                goat.SetSkin();
                Plugin.Log?.LogWarning(
                    "[3BAI2.3] Coop goat identity normalized after " +
                    "late initialization.");
            }
            goat.EnableCoopFeatures = true;
            ConfigureAiHealth();
            PositionGoatForSpawn();
            ResetRuntimeMetrics();
            if (goat.health != null)
            {
                ((Health)goat.health).OnDamaged += HandleGoatDamaged;
                goat.health.OnHPUpdated += HandleGoatHpUpdated;
            }

            spawning = false;
            spawnRoutine = null;

            Plugin.Log?.LogInfo(
                "[3BAI2.3] AI Goat active: " +
                $"player={goat.name}, isGoat={goat.IsGoat}, " +
                "movementPrimary=true, projectileEvasion=true, " +
                "combat=false, meleeEvasion=false, aoeEvasion=false.");
        }

        private static PlayerFarming FindSpawnedGoat(
            IList<PlayerFarming> existingPlayers)
        {
            foreach (var player in PlayerFarming.players)
            {
                if (player == null ||
                    !player.IsGoat ||
                    (existingPlayers != null &&
                     existingPlayers.Contains(player)))
                {
                    continue;
                }

                return player;
            }

            return null;
        }

        private void PositionGoatForSpawn()
        {
            if (goat == null || leader == null)
            {
                return;
            }

            var facing =
                (Vector2)Utils.DegreeToVector2(leader.state.facingAngle);
            var position =
                leader.transform.position -
                (Vector3)(facing * SpawnOffset());
            position.z = leader.transform.position.z;

            goat.transform.position = position;
            goat.state.facingAngle = leader.state.facingAngle;
            var body = goat.GetComponent<Rigidbody2D>();
            if (body != null)
            {
                body.position = position;
                body.velocity = Vector2.zero;
                body.angularVelocity = 0f;
            }

            Physics2D.SyncTransforms();
            movementInput = Vector2.zero;
        }

        private void RemoveAiGoat(string reason)
        {
            if (removing)
            {
                return;
            }

            removing = true;
            Halt();

            var current = goat;
            if (current != null && current.health != null)
            {
                ((Health)current.health).OnDamaged -= HandleGoatDamaged;
                current.health.OnHPUpdated -= HandleGoatHpUpdated;
            }
            goat = null;
            if (current != null &&
                CoopManager.Instance != null &&
                PlayerFarming.players.Contains(current))
            {
                CoopManager.Instance.RemoveCoopPlayer(
                    current,
                    true,
                    false,
                    false);
            }

            if (CoopManager.Instance != null)
            {
                CoopManager.Instance.disableCoopSpawnWhileButtonHeld = false;
                CoopManager.CoopActive = false;
                CoopManager.EnableCoopBlockers(false, true);
            }

            if (leader != null)
            {
                PlayerFarming.SetMainPlayer(leader);
            }
            DifficultyManager.LoadCurrentDifficulty();
            RestoreCoopState();
            LogRuntimeSummary(reason);
            removing = false;

            Plugin.Log?.LogInfo(
                "[3BAI2.3] AI Goat closed: " +
                $"reason={reason}, players={PlayerFarming.playersCount}.");
        }

        private void ResetRuntimeMetrics()
        {
            damageEvents = 0;
            loggedDamageEvents = 0;
            hpDamageEvents = 0;
            loggedHpDamageEvents = 0;
            planningPasses = 0;
            threatSnapshotsSeen = 0;
            moveDecisions = 0;
            rollDecisions = 0;
            noSafeDecisions = 0;
            dodgeStarts = 0;
            loggedDecisionChanges = 0;
            loggedRollDecisions = 0;
            lastDecision = default(AiEvasionDecision);
            lastDecisionAt = 0f;
            maxDodgeEntryLatencyMs = 0d;
            lastDodgeRequestedAt = 0f;
            dodgeReleaseAt = 0f;
            requestedDodgeDuration = 0f;
            dodgeStartCounted = false;
            nextPlanningAt = 0f;
            evasionPlanner.Reset();
            threats.Clear();
            hpDamageTaken = 0f;
            lastDamageSource = "<none>";
            frameSamples = 0;
            frameTimeTotalMs = 0d;
            maxFrameMs = 0d;
            framesOver25Ms = 0;
            framesOver50Ms = 0;
            aiTickTotalMs = 0d;
            maxAiTickMs = 0d;
        }

        private void TrackFrameTiming()
        {
            var frameMs = Time.unscaledDeltaTime * 1000d;
            frameSamples++;
            frameTimeTotalMs += frameMs;
            if (frameMs > maxFrameMs)
            {
                maxFrameMs = frameMs;
            }

            if (frameMs > 25d)
            {
                framesOver25Ms++;
            }

            if (frameMs > 50d)
            {
                framesOver50Ms++;
            }
        }

        private void LogRuntimeSummary(string reason)
        {
            if (frameSamples <= 0)
            {
                return;
            }

            var averageFrameMs = frameTimeTotalMs / frameSamples;
            var averageAiTickMs = aiTickTotalMs / frameSamples;
            Plugin.Log?.LogInfo(
                "[3BAI2.3] Runtime summary: " +
                $"reason={reason}, frames={frameSamples}, " +
                $"avgFrameMs={averageFrameMs:F2}, " +
                $"maxFrameMs={maxFrameMs:F2}, " +
                $"framesOver25Ms={framesOver25Ms}, " +
                $"framesOver50Ms={framesOver50Ms}, " +
                $"avgAiTickMs={averageAiTickMs:F4}, " +
                $"maxAiTickMs={maxAiTickMs:F4}, " +
                $"plans={planningPasses}, " +
                $"threatSnapshots={threatSnapshotsSeen}, " +
                $"moveDecisions={moveDecisions}, " +
                $"rollDecisions={rollDecisions}, " +
                $"dodgeStarts={dodgeStarts}, " +
                $"maxDodgeEntryMs={maxDodgeEntryLatencyMs:F1}, " +
                $"noSafeDecisions={noSafeDecisions}, " +
                $"hitEvents={damageEvents}, " +
                $"hpDamageEvents={hpDamageEvents}, " +
                $"hpDamageTaken={hpDamageTaken:F1}.");
        }

        private void HandleGoatDamaged(
            GameObject attacker,
            Vector3 attackLocation,
            float damage,
            Health.AttackTypes attackType,
            Health.AttackFlags attackFlags)
        {
            damageEvents++;
            lastDamageSource =
                attacker != null ? attacker.name : "<none>";
            if (loggedDamageEvents >= 12)
            {
                return;
            }

            loggedDamageEvents++;
            var nearestId = 0;
            var nearestDistance = float.MaxValue;
            var nearestKind = AiEvasionMotionKind.LinearProjectile;
            var agentPosition = goat != null
                ? (Vector2)goat.transform.position
                : Vector2.zero;
            foreach (var threat in threats)
            {
                var distance = Vector2.Distance(
                    agentPosition,
                    threat.Position);
                if (distance >= nearestDistance)
                {
                    continue;
                }

                nearestId = threat.Id;
                nearestDistance = distance;
                nearestKind = threat.MotionKind;
            }
            Plugin.Log?.LogInfo(
                "[3BAI2.3] AI hit event: " +
                $"time={Time.unscaledTime:F3}, " +
                $"source={lastDamageSource}, rawDamage={damage:F1}, " +
                $"type={attackType}, flags={attackFlags}, " +
                $"state={(goat != null ? goat.state.CURRENT_STATE.ToString() : "<gone>")}, " +
                $"hp={(goat != null && goat.health != null ? goat.health.HP : 0f):F1}, " +
                $"godMode={(goat != null && goat.health != null ? goat.health.GodMode.ToString() : "<gone>")}, " +
                $"invincible={(goat != null && goat.health != null && goat.health.invincible)}, " +
                $"untouchable={(goat != null && goat.health != null && goat.health.untouchable)}, " +
                $"action={currentAction}, dodgePending={dodgeRequestActive}, " +
                $"dodgeDelay={(goat != null ? goat.DodgeDelay : 0f):F3}, " +
                $"hitTimer={(goat != null && goat.playerController != null ? goat.playerController.HitTimer : 0f):F3}, " +
                $"distanceToNearest={nearestDistance:F3}, " +
                $"nearestThreat={nearestId}, nearestKind={nearestKind}, " +
                $"lastReason={lastDecision.Reason}, " +
                $"lastDecisionAgeMs=" +
                $"{(Time.unscaledTime - lastDecisionAt) * 1000d:F1}, " +
                $"lastRawThreats={lastDecision.RawThreatCount}, " +
                $"lastActiveThreats={lastDecision.ThreatCount}, " +
                $"lastMoveSafe={lastDecision.SafeMoveCount}, " +
                $"lastRollSafe={lastDecision.SafeRollCount}.");
        }

        private void HandleGoatHpUpdated(HealthPlayer health)
        {
            if (health == null)
            {
                return;
            }

            var currentHp = health.HP;
            var delta = lastObservedHp - currentHp;
            lastObservedHp = currentHp;
            if (delta <= 0.0001f)
            {
                return;
            }

            hpDamageEvents++;
            hpDamageTaken += delta;
            if (loggedHpDamageEvents >= 12)
            {
                return;
            }

            loggedHpDamageEvents++;
            Plugin.Log?.LogInfo(
                "[3BAI2.3] AI HP loss: " +
                $"time={Time.unscaledTime:F3}, " +
                $"source={lastDamageSource}, amount={delta:F1}, " +
                $"hp={currentHp:F1}/{health.totalHP:F1}, " +
                $"state={(goat != null ? goat.state.CURRENT_STATE.ToString() : "<gone>")}.");
        }

        private void ConfigureAiHealth()
        {
            if (goat == null || goat.health == null)
            {
                return;
            }

            var health = goat.health;
            health.IgnoreLocationHPBuff = true;
            health.DamageModifier = 1f;
            health.GodMode = Health.CheatMode.None;
            health.invincible = false;
            health.untouchable = false;
            health.totalHP = AiMaxHealth;
            health.HP = AiMaxHealth;
            lastObservedHp = health.HP;
            Plugin.Log?.LogInfo(
                "[3BAI2.3] AI health configured: " +
                $"hp={health.HP:F0}/{health.totalHP:F0}, " +
                $"godMode={health.GodMode}, invincible={health.invincible}, " +
                $"untouchable={health.untouchable}.");
        }

        private void MaintainAiHealthPolicy()
        {
            if (goat == null || goat.health == null)
            {
                return;
            }

            var health = goat.health;
            health.DamageModifier = 1f;
            health.GodMode = Health.CheatMode.None;
            health.invincible = false;
        }

        private static double ElapsedMilliseconds(long startedAt)
        {
            return
                (Stopwatch.GetTimestamp() - startedAt) *
                1000d /
                Stopwatch.Frequency;
        }

        private void CaptureCoopState()
        {
            if (coopStateCaptured || CoopManager.Instance == null)
            {
                return;
            }

            originalTemporaryDisableRemoval =
                CoopManager.Instance.temporaryDisableRemoval;
            originalPreventRecycleInCurrentRoom =
                CoopManager.PreventRecycleInCurrentRoom;
            originalDisableCoopSpawnWhileButtonHeld =
                CoopManager.Instance.disableCoopSpawnWhileButtonHeld;
            coopStateCaptured = true;
        }

        private void RestoreCoopState()
        {
            if (!coopStateCaptured || CoopManager.Instance == null)
            {
                return;
            }

            CoopManager.Instance.temporaryDisableRemoval =
                originalTemporaryDisableRemoval;
            CoopManager.PreventRecycleInCurrentRoom =
                originalPreventRecycleInCurrentRoom;
            CoopManager.Instance.disableCoopSpawnWhileButtonHeld =
                originalDisableCoopSpawnWhileButtonHeld;
            coopStateCaptured = false;
        }

        private static float SpawnOffset()
        {
            return
                TestRoomController.FloorTileSize *
                SpawnOffsetInTiles;
        }

        private void OnDisable()
        {
            Halt();
        }

        private void OnDestroy()
        {
            Shutdown();
        }

        internal static bool TryGetMovement(
            PlayerFarming player,
            out Vector2 movement)
        {
            var controller = instance;
            if (controller == null ||
                player == null ||
                player != controller.goat ||
                !controller.IsActive ||
                !TestRoomController.IsInTestRoom ||
                Time.timeScale <= 0f)
            {
                movement = Vector2.zero;
                return false;
            }

            movement = controller.movementInput;
            return true;
        }

        internal static bool TryGetDodgeButton(
            PlayerFarming player,
            out bool down)
        {
            var controller = instance;
            if (!IsAiPlayer(controller, player))
            {
                down = false;
                return false;
            }

            down = controller.dodgeRequestActive;
            return true;
        }

        private static bool SuppressButton(
            PlayerFarming player,
            out bool result)
        {
            result = false;
            return IsAiPlayer(instance, player);
        }

        private static bool IsAiPlayer(
            TestRoomAiGoatController controller,
            PlayerFarming player)
        {
            return
                controller != null &&
                player != null &&
                player == controller.goat &&
                controller.IsActive &&
                TestRoomController.IsInTestRoom;
        }

        [HarmonyPatch(
            typeof(RewiredGameplayInputSource),
            nameof(RewiredGameplayInputSource.GetHorizontalAxis))]
        private static class HorizontalAxisPatch
        {
            [HarmonyPrefix]
            private static bool Prefix(
                PlayerFarming playerFarming,
                ref float __result)
            {
                Vector2 movement;
                if (!TryGetMovement(playerFarming, out movement))
                {
                    return true;
                }

                __result = movement.x;
                return false;
            }
        }

        [HarmonyPatch(
            typeof(RewiredGameplayInputSource),
            nameof(RewiredGameplayInputSource.GetVerticalAxis))]
        private static class VerticalAxisPatch
        {
            [HarmonyPrefix]
            private static bool Prefix(
                PlayerFarming playerFarming,
                ref float __result)
            {
                Vector2 movement;
                if (!TryGetMovement(playerFarming, out movement))
                {
                    return true;
                }

                __result = movement.y;
                return false;
            }
        }

        [HarmonyPatch(
            typeof(RewiredGameplayInputSource),
            nameof(RewiredGameplayInputSource.GetHorizontalSecondaryAxis))]
        private static class HorizontalSecondaryAxisPatch
        {
            [HarmonyPrefix]
            private static bool Prefix(
                PlayerFarming playerFarming,
                ref float __result)
            {
                if (!IsAiPlayer(instance, playerFarming))
                {
                    return true;
                }

                __result = 0f;
                return false;
            }
        }

        [HarmonyPatch(
            typeof(RewiredGameplayInputSource),
            nameof(RewiredGameplayInputSource.GetVerticalSecondaryAxis))]
        private static class VerticalSecondaryAxisPatch
        {
            [HarmonyPrefix]
            private static bool Prefix(
                PlayerFarming playerFarming,
                ref float __result)
            {
                if (!IsAiPlayer(instance, playerFarming))
                {
                    return true;
                }

                __result = 0f;
                return false;
            }
        }

        [HarmonyPatch(
            typeof(RewiredGameplayInputSource),
            nameof(RewiredGameplayInputSource.GetDodgeButtonDown))]
        private static class DodgeButtonDownPatch
        {
            [HarmonyPrefix]
            private static bool Prefix(
                PlayerFarming playerFarming,
                ref bool __result)
            {
                bool down;
                if (!TryGetDodgeButton(playerFarming, out down))
                {
                    return true;
                }

                __result = down;
                return false;
            }
        }

        [HarmonyPatch(
            typeof(RewiredGameplayInputSource),
            nameof(RewiredGameplayInputSource.GetDodgeButtonHeld))]
        private static class DodgeButtonHeldPatch
        {
            [HarmonyPrefix]
            private static bool Prefix(
                PlayerFarming playerFarming,
                ref bool __result)
            {
                bool down;
                if (!TryGetDodgeButton(playerFarming, out down))
                {
                    return true;
                }

                __result = down;
                return false;
            }
        }

        [HarmonyPatch]
        private static class NonMovementButtonPatch
        {
            private static IEnumerable<MethodBase> TargetMethods()
            {
                foreach (var methodName in SuppressedButtonMethods)
                {
                    var method = AccessTools.Method(
                        typeof(RewiredGameplayInputSource),
                        methodName,
                        new[] { typeof(PlayerFarming) });
                    if (method != null)
                    {
                        yield return method;
                        continue;
                    }

                    Plugin.Log?.LogWarning(
                        "[3BAI2.3] AI input suppression target missing: " +
                        methodName + ".");
                }
            }

            [HarmonyPrefix]
            private static bool Prefix(
                PlayerFarming playerFarming,
                ref bool __result)
            {
                return !SuppressButton(playerFarming, out __result);
            }
        }
    }
}
#endif
