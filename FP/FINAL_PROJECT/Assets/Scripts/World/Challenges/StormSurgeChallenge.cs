using UnityEngine;
using SkyGate.Core;

namespace SkyGate.World.Challenges
{
    /// <summary>
    /// Upgraded STORM SURGE TOWER (Summoner Crystals + AoE Lightning):
    /// While any Storm Crystal remains intact, it drops red-telegraph lightning strikes AND
    /// summons reinforcement enemies every 10.5 seconds (up to 4 extra) until shattered!
    /// </summary>
    public class StormSurgeChallenge : MonoBehaviour, IRoomChallenge
    {
        private const float SummonInterval = 10.5f;
        private const int MaxReinforcements = 4;

        private IslandNode island;
        private RoomController controller;
        private bool completed;
        private bool activatedCrystals;
        private float summonTimer;
        private int reinforcementsSpawned;
        private int lastDestroyedCrystals = -1;
        private int lastAliveEnemies = -1;
        private int lastSummonSec = -1;

        public string ObjectiveDescription => "HANCURKAN STORM CRYSTAL SEBELUM MEMANGGIL MUSUH BARU!";
        public bool IsCompleted => completed;

        public void InitializeChallenge(IslandNode node, RoomController roomController)
        {
            island = node;
            controller = roomController;
            completed = false;
            activatedCrystals = false;
            summonTimer = SummonInterval;
            reinforcementsSpawned = 0;
            lastDestroyedCrystals = -1;
            lastAliveEnemies = -1;
            lastSummonSec = -1;
        }

        public void TickChallenge()
        {
            if (completed || island == null) return;

            if (!activatedCrystals)
            {
                activatedCrystals = true;
                Transform player = controller != null ? controller.CachedPlayer : null;
                for (int i = 0; i < island.StormCrystals.Count; i++)
                {
                    if (island.StormCrystals[i] != null)
                        island.StormCrystals[i].SetRoomActive(true, player);
                }
            }

            int totalCrystals = island.StormCrystals.Count;
            int destroyedCrystals = 0;
            Transform aliveCrystalTr = null;
            for (int i = 0; i < totalCrystals; i++)
            {
                if (island.StormCrystals[i] == null || island.StormCrystals[i].IsDestroyed)
                    destroyedCrystals++;
                else if (aliveCrystalTr == null)
                    aliveCrystalTr = island.StormCrystals[i].transform;
            }

            // Summoner mechanic: intact crystals call reinforcements periodically!
            if (destroyedCrystals < totalCrystals && reinforcementsSpawned < MaxReinforcements && aliveCrystalTr != null)
            {
                summonTimer -= Time.deltaTime;
                if (summonTimer <= 0f)
                {
                    summonTimer = SummonInterval;
                    reinforcementsSpawned++;
                    SpawnCrystalReinforcement(aliveCrystalTr.position);
                }
            }

            int totalEnemies = Mathf.Max(1, island.SpawnedEnemies.Count);
            int aliveEnemies = island.GetAliveEnemyCount();
            int defeated = Mathf.Clamp(totalEnemies - aliveEnemies, 0, totalEnemies);
            int summonSec = destroyedCrystals < totalCrystals && reinforcementsSpawned < MaxReinforcements
                ? Mathf.CeilToInt(summonTimer)
                : 0;

            if (destroyedCrystals != lastDestroyedCrystals || aliveEnemies != lastAliveEnemies || summonSec != lastSummonSec)
            {
                lastDestroyedCrystals = destroyedCrystals;
                lastAliveEnemies = aliveEnemies;
                lastSummonSec = summonSec;

                string summonInfo = summonSec > 0 ? $" [SUMMON: {summonSec}s]" : "";
                string text = destroyedCrystals < totalCrystals
                    ? $"HANCURKAN KRISTAL ({destroyedCrystals}/{totalCrystals}){summonInfo}  •  MUSUH: {aliveEnemies}"
                    : $"KRISTAL HANCUR! KALAHKAN SISA MUSUH ({defeated}/{totalEnemies})";

                GameEvents.RaiseObjectiveProgressUpdated(
                    text,
                    destroyedCrystals + defeated,
                    totalCrystals + totalEnemies
                );
            }

            if (destroyedCrystals >= totalCrystals && aliveEnemies == 0)
            {
                completed = true;
                for (int i = 0; i < totalCrystals; i++)
                {
                    if (island.StormCrystals[i] != null)
                        island.StormCrystals[i].SetRoomActive(false, null);
                }
            }
        }

        private void SpawnCrystalReinforcement(Vector3 nearCrystalPos)
        {
            var cfg = island.ActivePCGConfig;
            if (cfg == null) return;

            GameEvents.RaiseCameraShake(0.11f, 0.16f);
            bool spawnBird = (reinforcementsSpawned % 2 == 0);
            Vector3 offset = new Vector3(Random.Range(-2.5f, 2.5f), 0f, Random.Range(-2.5f, 2.5f));
            island.SpawnReinforcementEnemy(
                spawnBird ? cfg.skySpritePrefab : cfg.breezeImpPrefab,
                spawnBird ? cfg.skySpriteArchetype : cfg.breezeImpArchetype,
                nearCrystalPos + offset
            );
        }

        public void ResetChallenge()
        {
            completed = false;
            activatedCrystals = false;
            summonTimer = SummonInterval;
            reinforcementsSpawned = 0;
            lastDestroyedCrystals = -1;
            lastAliveEnemies = -1;
            lastSummonSec = -1;

            if (island != null)
            {
                for (int i = 0; i < island.StormCrystals.Count; i++)
                {
                    if (island.StormCrystals[i] != null)
                    {
                        island.StormCrystals[i].SetRoomActive(false, null);
                        island.StormCrystals[i].ResetCrystal();
                    }
                }
            }
        }
    }
}
