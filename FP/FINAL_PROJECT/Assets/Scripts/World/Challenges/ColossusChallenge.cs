using UnityEngine;
using SkyGate.Core;

namespace SkyGate.World.Challenges
{
    /// <summary>
    /// Upgraded COLOSSUS ARENA (14s Armor-Break Burst Window + Regenerating Shield):
    /// Activating 2 Rune Anchors [E] shatters Golem armor for 14 seconds of full burst damage.
    /// If the Golem survives the window, armor regenerates & Rune Anchors reset!
    /// </summary>
    public class ColossusChallenge : MonoBehaviour, IRoomChallenge
    {
        private const float ArmorBreakDuration = 14.0f;

        private IslandNode island;
        private bool completed;
        private bool armorShattered;
        private float armorBreakTimer;
        private int lastActivatedAnchors = -1;
        private int lastAliveEnemies = -1;
        private int lastTimerSec = -1;

        public string ObjectiveDescription => "AKTIFKAN 2 RUNE ANCHOR [E] UNTUK PECAHKAN ARMOR GOLEM (14 DETIK)!";
        public bool IsCompleted => completed;

        public void InitializeChallenge(IslandNode node, RoomController controller)
        {
            island = node;
            completed = false;
            armorShattered = false;
            armorBreakTimer = 0f;
            lastActivatedAnchors = -1;
            lastAliveEnemies = -1;
            lastTimerSec = -1;
        }

        public void TickChallenge()
        {
            if (completed || island == null) return;

            int totalAnchors = island.RuneAnchors.Count;
            int activeAnchors = 0;
            for (int i = 0; i < totalAnchors; i++)
            {
                if (island.RuneAnchors[i] != null && island.RuneAnchors[i].IsActivated)
                    activeAnchors++;
            }

            if (!armorShattered && totalAnchors > 0 && activeAnchors >= totalAnchors)
            {
                armorShattered = true;
                armorBreakTimer = ArmorBreakDuration;
                for (int i = 0; i < island.SpawnedEnemies.Count; i++)
                {
                    if (island.SpawnedEnemies[i] != null)
                        island.SpawnedEnemies[i].SetArmorActive(false);
                }
                GameEvents.RaiseCameraShake(0.18f, 0.25f);
            }
            else if (armorShattered)
            {
                armorBreakTimer -= Time.deltaTime;
                if (armorBreakTimer <= 0f)
                {
                    // Armor regenerates -> players must re-activate Rune Anchors for next burst window!
                    armorShattered = false;
                    armorBreakTimer = 0f;
                    for (int i = 0; i < totalAnchors; i++)
                    {
                        if (island.RuneAnchors[i] != null)
                            island.RuneAnchors[i].ResetAnchor();
                    }
                    for (int i = 0; i < island.SpawnedEnemies.Count; i++)
                    {
                        if (island.SpawnedEnemies[i] != null && island.SpawnedEnemies[i].Health != null && island.SpawnedEnemies[i].Health.IsAlive)
                            island.SpawnedEnemies[i].SetArmorActive(true);
                    }
                    activeAnchors = 0;
                    GameEvents.RaiseCameraShake(0.14f, 0.20f);
                }
            }

            int totalEnemies = Mathf.Max(1, island.SpawnedEnemies.Count);
            int alive = island.GetAliveEnemyCount();
            int defeated = Mathf.Clamp(totalEnemies - alive, 0, totalEnemies);
            int timerSec = armorShattered ? Mathf.CeilToInt(armorBreakTimer) : 0;

            if (activeAnchors != lastActivatedAnchors || alive != lastAliveEnemies || timerSec != lastTimerSec)
            {
                lastActivatedAnchors = activeAnchors;
                lastAliveEnemies = alive;
                lastTimerSec = timerSec;

                string armorTag = armorShattered
                    ? $"ARMOR PECAH! SERANG ({timerSec}s)"
                    : $"AKTIFKAN RUNE [E] ({activeAnchors}/{totalAnchors})";

                GameEvents.RaiseObjectiveProgressUpdated(
                    $"{armorTag}  •  PENJAGA ({defeated}/{totalEnemies})",
                    defeated,
                    totalEnemies
                );
            }

            if (alive == 0)
            {
                completed = true;
            }
        }

        public void ResetChallenge()
        {
            completed = false;
            armorShattered = false;
            armorBreakTimer = 0f;
            lastActivatedAnchors = -1;
            lastAliveEnemies = -1;
            lastTimerSec = -1;

            if (island != null)
            {
                for (int i = 0; i < island.RuneAnchors.Count; i++)
                {
                    if (island.RuneAnchors[i] != null)
                        island.RuneAnchors[i].ResetAnchor();
                }
                for (int i = 0; i < island.SpawnedEnemies.Count; i++)
                {
                    if (island.SpawnedEnemies[i] != null)
                        island.SpawnedEnemies[i].SetArmorActive(true);
                }
            }
        }
    }
}
