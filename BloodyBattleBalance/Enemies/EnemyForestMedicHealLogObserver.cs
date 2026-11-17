using System.Collections.Generic;
using UnityEngine;

namespace BloodyBattleBalance.Enemies
{
    internal sealed class EnemyForestMedicHealLogObserver :
        MonoBehaviour
    {
        private const float ObservationDuration = 5f;

        private readonly Dictionary<Health, float> previousHp =
            new Dictionary<Health, float>();

        private EnemySummoner source;
        private float expiresAt;

        internal void Observe(EnemySummoner enemy)
        {
            source = enemy;
            expiresAt = Time.time + ObservationDuration;
            previousHp.Clear();
            SnapshotCurrentHealth();
            Plugin.DebugLog(
                "[3B48.0] Native heal observation started: " +
                $"medic={(source != null ? source.name : "<none>")}, " +
                $"time={Time.time:F3}, duration={ObservationDuration:F1}s.");
        }

        private void Update()
        {
            if (Time.time >= expiresAt)
            {
                Destroy(this);
                return;
            }

            for (var index = 0;
                 index < Health.team2.Count;
                 index++)
            {
                var health = Health.team2[index];
                if (health == null)
                {
                    continue;
                }

                var currentHp = health.CurrentHP;
                float priorHp;
                if (previousHp.TryGetValue(health, out priorHp) &&
                    currentHp > priorHp + 0.001f)
                {
                    Plugin.DebugLog(
                        "[3B48.0] Native heal observed: " +
                        $"medic={(source != null ? source.name : "<none>")}, " +
                        $"target={health.name}, " +
                        $"hp={priorHp:F2}->{currentHp:F2}/" +
                        $"{health.totalHP:F2}, " +
                        $"delta={currentHp - priorHp:F2}, " +
                        $"time={Time.time:F3}.");
                }
                previousHp[health] = currentHp;
            }
        }

        private void SnapshotCurrentHealth()
        {
            for (var index = 0;
                 index < Health.team2.Count;
                 index++)
            {
                var health = Health.team2[index];
                if (health != null)
                {
                    previousHp[health] = health.CurrentHP;
                }
            }
        }

        private void OnDestroy()
        {
            previousHp.Clear();
            source = null;
        }
    }
}
