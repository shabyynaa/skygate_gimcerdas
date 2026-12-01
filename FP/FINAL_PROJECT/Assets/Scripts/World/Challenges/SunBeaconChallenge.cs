using UnityEngine;
using SkyGate.Core;

namespace SkyGate.World.Challenges
{
    /// <summary>
    /// Upgraded SUN BEACON RITUAL (12s Linked Timer):
    /// Lighting Beacon #1 starts a 12-second countdown! All beacons must be lit before time runs out
    /// or every beacon extinguishes and the ritual must be repeated!
    /// </summary>
    public class SunBeaconChallenge : MonoBehaviour, IRoomChallenge
    {
        private const float LinkedRitualDuration = 12.0f;

        private IslandNode island;
        private bool completed;
        private bool ritualLocked;
        private float linkedTimer;
        private int lastLitCount = -1;
        private int lastAliveCount = -1;
        private int lastTimerTenths = -1;

        public string ObjectiveDescription => "NYALAKAN SEMUA SUN BEACON [E] DALAM 12 DETIK & KALAHKAN MUSUH!";
        public bool IsCompleted => completed;

        public void InitializeChallenge(IslandNode node, RoomController controller)
        {
            island = node;
            completed = false;
            ritualLocked = false;
            linkedTimer = 0f;
            lastLitCount = -1;
            lastAliveCount = -1;
            lastTimerTenths = -1;
        }

        public void TickChallenge()
        {
            if (completed || island == null) return;

            int totalBeacons = island.SunBeacons.Count;
            int litBeacons = 0;
            for (int i = 0; i < totalBeacons; i++)
            {
                if (island.SunBeacons[i] != null && island.SunBeacons[i].IsLit)
                    litBeacons++;
            }

            if (!ritualLocked && totalBeacons > 1)
            {
                if (litBeacons > 0 && litBeacons < totalBeacons)
                {
                    if (linkedTimer <= 0f)
                        linkedTimer = LinkedRitualDuration;

                    linkedTimer -= Time.deltaTime;
                    if (linkedTimer <= 0f)
                    {
                        // Ritual timed out -> extinguish beacons!
                        for (int i = 0; i < totalBeacons; i++)
                        {
                            if (island.SunBeacons[i] != null)
                                island.SunBeacons[i].ResetBeacon();
                        }
                        litBeacons = 0;
                        linkedTimer = 0f;
                        GameEvents.RaiseCameraShake(0.16f, 0.25f);
                        GameEvents.RaiseObjectiveProgressUpdated(
                            "WAKTU HABIS! BEACON PADAM — NYALAKAN ULANG [E]!",
                            0,
                            totalBeacons + Mathf.Max(1, island.SpawnedEnemies.Count)
                        );
                        lastLitCount = 0;
                        lastTimerTenths = -1;
                        return;
                    }
                }
                else if (litBeacons >= totalBeacons)
                {
                    ritualLocked = true;
                    linkedTimer = 0f;
                    GameEvents.RaiseCameraShake(0.12f, 0.18f);
                }
                else
                {
                    linkedTimer = 0f;
                }
            }
            else if (litBeacons >= totalBeacons)
            {
                ritualLocked = true;
            }

            int totalEnemies = Mathf.Max(1, island.SpawnedEnemies.Count);
            int aliveEnemies = island.GetAliveEnemyCount();
            int defeated = Mathf.Clamp(totalEnemies - aliveEnemies, 0, totalEnemies);
            int timerTenths = Mathf.CeilToInt(linkedTimer * 5f); // update ~5x/sec while ticking

            if (litBeacons != lastLitCount || aliveEnemies != lastAliveCount || timerTenths != lastTimerTenths)
            {
                lastLitCount = litBeacons;
                lastAliveCount = aliveEnemies;
                lastTimerTenths = timerTenths;

                string text;
                if (ritualLocked)
                {
                    text = $"BEACON TERKUNCI ({litBeacons}/{totalBeacons})! KALAHKAN MUSUH ({defeated}/{totalEnemies})";
                }
                else if (linkedTimer > 0.01f)
                {
                    text = $"BEACON [E] ({litBeacons}/{totalBeacons})  •  SISA WAKTU: {linkedTimer:F1}s  •  MUSUH: {aliveEnemies}";
                }
                else
                {
                    text = $"NYALAKAN BEACON [E] ({litBeacons}/{totalBeacons})  •  MUSUH ({defeated}/{totalEnemies})";
                }

                GameEvents.RaiseObjectiveProgressUpdated(
                    text,
                    litBeacons + defeated,
                    totalBeacons + totalEnemies
                );
            }

            if (litBeacons >= totalBeacons && aliveEnemies == 0)
            {
                completed = true;
            }
        }

        public void ResetChallenge()
        {
            completed = false;
            ritualLocked = false;
            linkedTimer = 0f;
            lastLitCount = -1;
            lastAliveCount = -1;
            lastTimerTenths = -1;
            if (island != null)
            {
                for (int i = 0; i < island.SunBeacons.Count; i++)
                {
                    if (island.SunBeacons[i] != null)
                        island.SunBeacons[i].ResetBeacon();
                }
            }
        }
    }
}
