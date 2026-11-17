using UnityEngine;

namespace BloodyBattleBalance.TestRoom
{
    internal sealed class TestRoomSpawnPlacementGuard : MonoBehaviour
    {
        private const float ActiveGuardSeconds = 0.15f;
        private const float PositionTolerance = 0.25f;

        private Vector3 spawnPosition;
        private Rigidbody2D body;
        private float activeGuardRemaining;
        private bool initialized;

        internal void Initialize(Vector3 requestedPosition)
        {
            spawnPosition = requestedPosition;
            body = GetComponent<Rigidbody2D>();
            activeGuardRemaining = ActiveGuardSeconds;
            initialized = true;
            SnapToSpawnPosition("initialized");
        }

        private void LateUpdate()
        {
            if (!initialized)
            {
                return;
            }

            if (Time.timeScale <= 0f)
            {
                SnapToSpawnPosition("console paused");
                return;
            }

            activeGuardRemaining -= Time.unscaledDeltaTime;
            if (activeGuardRemaining > 0f)
            {
                SnapToSpawnPosition("initial active frame");
                return;
            }

            Destroy(this);
        }

        private void SnapToSpawnPosition(string reason)
        {
            var currentPosition = transform.position;
            var transformMoved =
                (currentPosition - spawnPosition).sqrMagnitude >
                PositionTolerance * PositionTolerance;
            var bodyMoved = false;
            if (body != null)
            {
                bodyMoved =
                    (body.position -
                        new Vector2(
                            spawnPosition.x,
                            spawnPosition.y)).sqrMagnitude >
                    PositionTolerance * PositionTolerance;
            }

            if (!transformMoved && !bodyMoved)
            {
                return;
            }

            transform.position = spawnPosition;
            if (body != null)
            {
                body.position = new Vector2(
                    spawnPosition.x,
                    spawnPosition.y);
                body.velocity = Vector2.zero;
                body.angularVelocity = 0f;
            }
            Physics2D.SyncTransforms();

            Plugin.DebugLog(
                "[TESTROOM-SPAWN] Restored generated object position: " +
                $"object={name}, reason={reason}, " +
                $"from={currentPosition}, to={spawnPosition}.");
        }
    }
}
