using UnityEngine;
using SkyGate.Core;
using SkyGate.EnemyAI.Behaviors;

namespace SkyGate.World.Challenges
{
    /// <summary>
    /// Upgraded BOSS SANCTUM (2-Phase Celestial Zephyr):
    /// Phase 1 (100%-50% HP): Wind Guardian aerial combat.
    /// Phase 2 (< 50% HP - TEMPEST AWAKENING): Summons Gale Birds + 2 active Storm Crystals!
    /// </summary>
    public class BossChallenge : MonoBehaviour, IRoomChallenge
    {
        private IslandNode island;
        private bool completed;
        private int lastAliveCount = -1;
        private int lastPhase = -1;

        public string ObjectiveDescription => "BOSS FASE 1 — KALAHKAN CELESTIAL ZEPHYR!";
        public bool IsCompleted => completed;

        public void InitializeChallenge(IslandNode node, RoomController controller)
        {
            island = node;
            completed = false;
            lastAliveCount = -1;
            lastPhase = -1;
        }

        public void TickChallenge()
        {
            if (completed || island == null) return;

            int alive = island.GetAliveEnemyCount();
            int phase = 1;
            for (int i = 0; i < island.SpawnedEnemies.Count; i++)
            {
                var eb = island.SpawnedEnemies[i];
                if (eb == null) continue;
                var bp = eb.GetComponent<BossPhaseBehavior>();
                if (bp != null)
                {
                    phase = bp.CurrentPhase;
                    break;
                }
            }

            if (alive != lastAliveCount || phase != lastPhase)
            {
                lastAliveCount = alive;
                lastPhase = phase;

                string text;
                if (alive == 0)
                    text = "BOSS KALAH! BUKA PETI KEMENANGAN [E]!";
                else if (phase >= 2)
                    text = $"FASE 2 BADAI! HANCURKAN KRISTAL & CELESTIAL ZEPHYR ({alive} MUSUH)";
                else
                    text = "FASE 1 — KALAHKAN CELESTIAL ZEPHYR DI PAVILIUN MATAHARI!";

                GameEvents.RaiseObjectiveProgressUpdated(
                    text,
                    alive == 0 ? 1 : (phase >= 2 ? 1 : 0),
                    2
                );
            }

            if (alive == 0)
            {
                completed = true;
                for (int i = 0; i < island.StormCrystals.Count; i++)
                {
                    if (island.StormCrystals[i] != null)
                        island.StormCrystals[i].SetRoomActive(false, null);
                }

                if (island.VictoryChest == null)
                {
                    GameEvents.RaiseRunEnded(true);
                }
            }
        }

        public void ResetChallenge()
        {
            completed = false;
            lastAliveCount = -1;
            lastPhase = -1;
        }
    }
}
