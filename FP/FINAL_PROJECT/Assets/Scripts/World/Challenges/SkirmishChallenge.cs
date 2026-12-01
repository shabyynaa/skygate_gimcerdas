using UnityEngine;
using SkyGate.Core;

namespace SkyGate.World.Challenges
{
    /// <summary>
    /// Upgraded SKIRMISH (2-Wave Escalation):
    /// When Wave 1 drops to <= 1 enemy alive, Wave 2 Sky Raiders ambush from opposite flanks!
    /// </summary>
    public class SkirmishChallenge : MonoBehaviour, IRoomChallenge
    {
        private IslandNode island;
        private int totalEnemies;
        private int lastAliveCount = -1;
        private bool wave2Spawned;
        private bool completed;

        public string ObjectiveDescription => "WAVE 1 / 2 — KALAHKAN SEMUA MUSUH LANGIT!";
        public bool IsCompleted => completed;

        public void InitializeChallenge(IslandNode node, RoomController controller)
        {
            island = node;
            totalEnemies = island != null ? Mathf.Max(1, island.SpawnedEnemies.Count) : 1;
            lastAliveCount = -1;
            wave2Spawned = false;
            completed = false;
        }

        public void TickChallenge()
        {
            if (completed || island == null) return;

            int alive = island.GetAliveEnemyCount();

            // Escalate into Wave 2 when Wave 1 is almost defeated!
            if (!wave2Spawned && alive <= 1)
            {
                wave2Spawned = true;
                SpawnWave2();
                alive = island.GetAliveEnemyCount();
                lastAliveCount = -1;
            }

            totalEnemies = Mathf.Max(totalEnemies, island.SpawnedEnemies.Count);

            if (alive != lastAliveCount)
            {
                lastAliveCount = alive;
                int defeated = Mathf.Clamp(totalEnemies - alive, 0, totalEnemies);
                string waveTag = wave2Spawned ? "WAVE 2 / 2" : "WAVE 1 / 2";
                GameEvents.RaiseObjectiveProgressUpdated(
                    $"{waveTag} — KALAHKAN MUSUH ({defeated}/{totalEnemies})",
                    defeated,
                    totalEnemies
                );
            }

            if (wave2Spawned && alive == 0)
            {
                completed = true;
            }
        }

        private void SpawnWave2()
        {
            var cfg = island.ActivePCGConfig;
            if (cfg == null) return;

            GameEvents.RaiseCameraShake(0.14f, 0.22f);
            Vector3 c = island.transform.position;
            island.SpawnReinforcementEnemy(cfg.skySpritePrefab, cfg.skySpriteArchetype, c + new Vector3(-9.0f, 0f, 7.0f));
            island.SpawnReinforcementEnemy(cfg.duskWispPrefab, cfg.duskWispArchetype, c + new Vector3(9.0f, 0f, 7.0f));
            if (island.Depth >= 1)
            {
                island.SpawnReinforcementEnemy(cfg.breezeImpPrefab, cfg.breezeImpArchetype, c + new Vector3(0f, 0f, 9.5f));
            }
        }

        public void ResetChallenge()
        {
            completed = false;
            wave2Spawned = false;
            lastAliveCount = -1;
        }
    }
}
