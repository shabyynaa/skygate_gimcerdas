using System.Collections.Generic;
using UnityEngine;
using SkyGate.EnemyAI;
using SkyGate.MathGate;
using SkyGate.World.Interactables;

namespace SkyGate.World
{
    public enum IslandEncounterType
    {
        StartingSkirmish = 0,
        Skirmish = 1,
        SunBeaconSanctuary = 2,
        ColossusArena = 3,
        StormSurgeTower = 4,
        BossSanctum = 5,
        WindSanctuary = 6
    }

    public class IslandNode : MonoBehaviour
    {
        [Header("Island Identity")]
        [SerializeField] private int islandId;
        [SerializeField] private int depth;
        [SerializeField] private IslandEncounterType encounterType;
        [SerializeField] private Vector2 arenaSize = new Vector2(22f, 22f);

        [Header("Anchors & Zones")]
        [SerializeField] private Transform entranceSpawnPoint;
        [SerializeField] private List<int> nextIslandIds = new List<int>();
        [SerializeField] private List<Transform> exitBridgeAnchors = new List<Transform>();
        [SerializeField] private List<GameObject> lockdownBarriers = new List<GameObject>();
        [SerializeField] private List<MathGateDoor> mathGateDoors = new List<MathGateDoor>();

        [Header("Spawned Content")]
        [SerializeField] private Transform dynamicContentRoot;
        [SerializeField] private List<EnemyBrain> spawnedEnemies = new List<EnemyBrain>();
        [SerializeField] private List<SunBeacon> sunBeacons = new List<SunBeacon>();
        [SerializeField] private List<RuneAnchor> runeAnchors = new List<RuneAnchor>();
        [SerializeField] private List<StormCrystal> stormCrystals = new List<StormCrystal>();
        [SerializeField] private List<HealOrb> healOrbs = new List<HealOrb>();
        [SerializeField] private VictoryChest victoryChest;

        public int IslandId => islandId;
        public int Depth => depth;
        public IslandEncounterType EncounterType => encounterType;
        public Vector2 ArenaSize => arenaSize;
        public List<int> NextIslandIds => nextIslandIds;

        public Bounds RoomBounds => new Bounds(
            transform.position + new Vector3(0f, 2f, 0f),
            new Vector3(arenaSize.x, 8f, arenaSize.y)
        );

        public Transform EntranceSpawnPoint => entranceSpawnPoint != null ? entranceSpawnPoint : transform;
        public List<Transform> ExitBridgeAnchors => exitBridgeAnchors;
        public List<GameObject> LockdownBarriers => lockdownBarriers;
        public List<MathGateDoor> MathGateDoors => mathGateDoors;

        public List<EnemyBrain> SpawnedEnemies => spawnedEnemies;
        public List<SunBeacon> SunBeacons => sunBeacons;
        public List<RuneAnchor> RuneAnchors => runeAnchors;
        public List<StormCrystal> StormCrystals => stormCrystals;
        public List<HealOrb> HealOrbs => healOrbs;
        public VictoryChest VictoryChest => victoryChest;

        // Runtime references set by IslandContentSpawner so challenges can spawn dynamic waves/reinforcements cleanly
        public SkyGate.PCG.PCGConfigSO ActivePCGConfig { get; set; }
        public SkyGate.Core.DifficultyContext ActiveDDAContext { get; set; } = SkyGate.Core.DifficultyContext.Default;

        public EnemyBrain SpawnReinforcementEnemy(GameObject prefab, EnemyArchetypeSO archetype, Vector3 worldPos)
        {
            if (prefab == null) return null;
            Transform parent = GetOrCreateDynamicContentRoot();
            Vector3 clamped = worldPos;
            float halfW = arenaSize.x * 0.40f;
            float halfL = arenaSize.y * 0.40f;
            clamped.x = Mathf.Clamp(clamped.x, transform.position.x - halfW, transform.position.x + halfW);
            clamped.z = Mathf.Clamp(clamped.z, transform.position.z - halfL, transform.position.z + halfL);
            clamped.y = transform.position.y + 0.1f;

            GameObject obj = Instantiate(prefab, clamped, Quaternion.Euler(0f, Random.Range(0f, 360f), 0f), parent);
            EnemyBrain brain = obj.GetComponent<EnemyBrain>();
            if (brain != null)
            {
                if (archetype != null)
                    brain.SetupEnemy(archetype, this, ActiveDDAContext);
                RegisterSpawnedEnemy(brain);
            }
            return brain;
        }

        private void Start()
        {
            if (FindAnyObjectByType<SkyGate.PCG.BranchingIslandGenerator>() == null)
            {
                IslandPerimeterBorder border = GetComponent<IslandPerimeterBorder>();
                if (border == null)
                    border = gameObject.AddComponent<IslandPerimeterBorder>();
                border.BuildPerimeterIfNeeded(this);
            }
        }

        public void ConfigureIsland(int id, int islandDepth, IslandEncounterType type, Vector2 size, Transform entrance)
        {
            islandId = id;
            depth = islandDepth;
            encounterType = type;
            arenaSize = size;
            entranceSpawnPoint = entrance;
        }

        public void SetEncounterType(IslandEncounterType type)
        {
            encounterType = type;
        }

        public void SetNextIslandIds(IEnumerable<int> ids)
        {
            nextIslandIds.Clear();
            if (ids == null) return;
            foreach (int id in ids)
            {
                if (!nextIslandIds.Contains(id))
                    nextIslandIds.Add(id);
            }
        }

        public Transform GetOrCreateDynamicContentRoot()
        {
            if (dynamicContentRoot == null)
            {
                Transform existing = transform.Find("_PCG_DynamicContent");
                if (existing != null)
                {
                    dynamicContentRoot = existing;
                }
                else
                {
                    GameObject root = new GameObject("_PCG_DynamicContent");
                    root.transform.SetParent(transform, false);
                    dynamicContentRoot = root.transform;
                }
            }
            return dynamicContentRoot;
        }

        /// <summary>
        /// Clears only runtime PCG-generated enemies/objectives/heal-orbs between runs
        /// while preserving the editable scene layout (platform, pillars, bridges, gates, backdrops).
        /// </summary>
        public void ClearDynamicContent()
        {
            for (int i = 0; i < spawnedEnemies.Count; i++)
                DeactivateAndDestroy(spawnedEnemies[i] != null ? spawnedEnemies[i].gameObject : null);
            spawnedEnemies.Clear();

            for (int i = 0; i < sunBeacons.Count; i++)
                DeactivateAndDestroy(sunBeacons[i] != null ? sunBeacons[i].gameObject : null);
            sunBeacons.Clear();

            for (int i = 0; i < runeAnchors.Count; i++)
                DeactivateAndDestroy(runeAnchors[i] != null ? runeAnchors[i].gameObject : null);
            runeAnchors.Clear();

            for (int i = 0; i < stormCrystals.Count; i++)
                DeactivateAndDestroy(stormCrystals[i] != null ? stormCrystals[i].gameObject : null);
            stormCrystals.Clear();

            for (int i = 0; i < healOrbs.Count; i++)
                DeactivateAndDestroy(healOrbs[i] != null ? healOrbs[i].gameObject : null);
            healOrbs.Clear();

            if (dynamicContentRoot != null)
            {
                for (int i = dynamicContentRoot.childCount - 1; i >= 0; i--)
                {
                    GameObject child = dynamicContentRoot.GetChild(i).gameObject;
                    if (victoryChest != null && child == victoryChest.gameObject)
                    {
                        // VictoryChest spawned by PCG gets cleared with dynamic root
                        victoryChest = null;
                    }
                    DeactivateAndDestroy(child);
                }
            }

            if (victoryChest != null)
            {
                victoryChest.SetUnlocked(false);
            }

            SetLockdownBarriersActive(false);
            SetExitGatesUnlocked(false);
        }

        private static void DeactivateAndDestroy(GameObject go)
        {
            if (go == null) return;
            go.SetActive(false);
            if (Application.isPlaying)
                Destroy(go);
            else
                DestroyImmediate(go);
        }

        public void RegisterSpawnedEnemy(EnemyBrain enemy)
        {
            if (enemy != null && !spawnedEnemies.Contains(enemy))
                spawnedEnemies.Add(enemy);
        }

        public void RegisterSunBeacon(SunBeacon beacon)
        {
            if (beacon != null && !sunBeacons.Contains(beacon))
                sunBeacons.Add(beacon);
        }

        public void RegisterRuneAnchor(RuneAnchor anchor)
        {
            if (anchor != null && !runeAnchors.Contains(anchor))
                runeAnchors.Add(anchor);
        }

        public void RegisterStormCrystal(StormCrystal crystal)
        {
            if (crystal != null && !stormCrystals.Contains(crystal))
                stormCrystals.Add(crystal);
        }

        public void RegisterHealOrb(HealOrb orb)
        {
            if (orb != null && !healOrbs.Contains(orb))
                healOrbs.Add(orb);
        }

        public void RegisterLockdownBarrier(GameObject barrier)
        {
            if (barrier != null && !lockdownBarriers.Contains(barrier))
                lockdownBarriers.Add(barrier);
        }

        public void RegisterMathGateDoor(MathGateDoor door)
        {
            if (door != null && !mathGateDoors.Contains(door))
                mathGateDoors.Add(door);
        }

        public void SetVictoryChest(VictoryChest chest)
        {
            victoryChest = chest;
        }

        public void SetLockdownBarriersActive(bool active)
        {
            for (int i = 0; i < lockdownBarriers.Count; i++)
            {
                if (lockdownBarriers[i] != null)
                    lockdownBarriers[i].SetActive(active);
            }
        }

        public void SetExitGatesUnlocked(bool unlocked)
        {
            for (int i = 0; i < mathGateDoors.Count; i++)
            {
                if (mathGateDoors[i] != null)
                    mathGateDoors[i].SetUnlocked(unlocked);
            }
        }

        public int GetAliveEnemyCount()
        {
            int count = 0;
            for (int i = 0; i < spawnedEnemies.Count; i++)
            {
                EnemyBrain b = spawnedEnemies[i];
                if (b != null && b.Health != null && b.Health.IsAlive && b.CurrentState != EnemyState.Dead)
                {
                    count++;
                }
            }
            return count;
        }
    }
}
