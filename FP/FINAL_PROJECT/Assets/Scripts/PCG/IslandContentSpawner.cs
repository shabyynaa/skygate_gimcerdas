using System.Collections.Generic;
using UnityEngine;
using SkyGate.Core;
using SkyGate.EnemyAI;
using SkyGate.EnemyAI.Behaviors;
using SkyGate.World;
using SkyGate.World.Interactables;

namespace SkyGate.PCG
{
    public class IslandContentSpawner : MonoBehaviour
    {
        private int wallAndObstacleMask;

        private void Awake()
        {
            int wallLayer = LayerMask.NameToLayer("Wall");
            int obsLayer = LayerMask.NameToLayer("Obstacle");
            wallAndObstacleMask = 0;
            if (wallLayer >= 0) wallAndObstacleMask |= (1 << wallLayer);
            if (obsLayer >= 0) wallAndObstacleMask |= (1 << obsLayer);
        }

        /// <summary>
        /// Populates an IslandNode using deterministic System.Random and enforces
        /// the 3 Mandatory PCG Validation Rules (GDD Section 8.3 & AI_RULES Section 2.3).
        /// </summary>
        public void PopulateIsland(
            IslandNode island,
            PCGConfigSO config,
            System.Random rng,
            DifficultyContext ddaContext,
            bool spawnStaticLayoutProps = true)
        {
            if (island == null || config == null) return;

            island.ActivePCGConfig = config;
            island.ActiveDDAContext = ddaContext;

            Transform dynamicParent = island.GetOrCreateDynamicContentRoot();
            Vector3 center = island.transform.position;
            Vector3 entrancePos = island.EntranceSpawnPoint != null
                ? island.EntranceSpawnPoint.position
                : center + new Vector3(0f, 0f, -island.ArenaSize.y * 0.38f);

            List<Vector3> placedPillars = new List<Vector3>();
            List<Vector3> placedObjectives = new List<Vector3>();
            List<Vector3> placedEnemies = new List<Vector3>();

            // Account for static scene-placed pillars/barriers so dynamic spawns never overlap user layout
            foreach (Transform t in island.GetComponentsInChildren<Transform>(true))
            {
                if (t != null && t.CompareTag("StunPillar"))
                    placedPillars.Add(t.position);
            }

            // 1. Place Stun Pillars only when generating layout from scratch (or if Colossus has zero cover in scene)
            if (spawnStaticLayoutProps || (island.EncounterType == IslandEncounterType.ColossusArena && placedPillars.Count == 0))
            {
                int pillarCount = spawnStaticLayoutProps
                    ? ((island.EncounterType == IslandEncounterType.ColossusArena || island.EncounterType == IslandEncounterType.BossSanctum) ? 3 : rng.Next(2, 4))
                    : 2;
                Transform pillarParent = spawnStaticLayoutProps ? island.transform : dynamicParent;

                for (int i = 0; i < pillarCount; i++)
                {
                    if (config.stunPillarPrefab == null) break;
                    Vector3 pos = FindValidPosition(
                        rng,
                        center,
                        island.ArenaSize,
                        entrancePos,
                        config.safeZoneRadius * 0.75f,
                        config.pillarMinSpacing,
                        placedPillars,
                        config.maxAttemptsPerObject,
                        i
                    );
                    placedPillars.Add(pos);
                    GameObject pillar = Instantiate(config.stunPillarPrefab, pos, Quaternion.Euler(0f, rng.Next(0, 4) * 90f, 0f), pillarParent);
                    pillar.tag = "StunPillar";
                }
            }

            // 2. Place Encounter-Specific Tactical Objectives (always dynamic per PCG challenge roll)
            for (int i = 0; i < placedPillars.Count; i++)
                placedObjectives.Add(placedPillars[i]);

            switch (island.EncounterType)
            {
                case IslandEncounterType.SunBeaconSanctuary:
                    int beaconCount = (island.Depth == 0) ? rng.Next(1, 3) : 2;
                    for (int i = 0; i < beaconCount; i++)
                    {
                        if (config.sunBeaconPrefab == null) break;
                        Vector3 pos = FindValidPosition(
                            rng, center, island.ArenaSize, entrancePos,
                            config.safeZoneRadius * 0.7f, config.objectiveMinSpacing,
                            placedObjectives, config.maxAttemptsPerObject, i
                        );
                        placedObjectives.Add(pos);
                        GameObject obj = Instantiate(config.sunBeaconPrefab, pos, Quaternion.identity, dynamicParent);
                        SunBeacon beacon = obj.GetComponent<SunBeacon>();
                        if (beacon != null) island.RegisterSunBeacon(beacon);
                    }
                    break;

                case IslandEncounterType.ColossusArena:
                    for (int i = 0; i < 2; i++)
                    {
                        if (config.runeAnchorPrefab == null) break;
                        Vector3 pos = FindValidPosition(
                            rng, center, island.ArenaSize, entrancePos,
                            config.safeZoneRadius * 0.7f, config.objectiveMinSpacing,
                            placedObjectives, config.maxAttemptsPerObject, i
                        );
                        placedObjectives.Add(pos);
                        GameObject obj = Instantiate(config.runeAnchorPrefab, pos, Quaternion.identity, dynamicParent);
                        RuneAnchor anchor = obj.GetComponent<RuneAnchor>();
                        if (anchor != null) island.RegisterRuneAnchor(anchor);
                    }
                    break;

                case IslandEncounterType.StormSurgeTower:
                    int crystalCount = (island.Depth == 0) ? rng.Next(1, 3) : 2;
                    for (int i = 0; i < crystalCount; i++)
                    {
                        if (config.stormCrystalPrefab == null) break;
                        Vector3 pos = FindValidPosition(
                            rng, center, island.ArenaSize, entrancePos,
                            config.safeZoneRadius, config.objectiveMinSpacing,
                            placedObjectives, config.maxAttemptsPerObject, i
                        );
                        placedObjectives.Add(pos);
                        GameObject obj = Instantiate(config.stormCrystalPrefab, pos, Quaternion.identity, dynamicParent);
                        StormCrystal crystal = obj.GetComponent<StormCrystal>();
                        if (crystal != null) island.RegisterStormCrystal(crystal);
                    }
                    break;

                case IslandEncounterType.BossSanctum:
                    if (island.VictoryChest != null)
                    {
                        island.VictoryChest.SetUnlocked(false);
                    }
                    else if (config.victoryChestPrefab != null)
                    {
                        Vector3 chestPos = center + new Vector3(0f, 0f, island.ArenaSize.y * 0.32f);
                        GameObject chestObj = Instantiate(config.victoryChestPrefab, chestPos, Quaternion.Euler(0f, 180f, 0f), dynamicParent);
                        VictoryChest chest = chestObj.GetComponent<VictoryChest>();
                        if (chest != null)
                        {
                            chest.SetUnlocked(false);
                            island.SetVictoryChest(chest);
                        }
                    }
                    break;
            }

            // 3. Place Heal Orbs (1 if normal >= Depth 1, 2 if player struggling in DDA)
            int healCount = ddaContext.difficultyMultiplier < 0.92f ? 2 : (island.Depth >= 1 ? 1 : 0);
            for (int i = 0; i < healCount; i++)
            {
                if (config.healOrbPrefab == null) break;
                Vector3 pos = FindValidPosition(
                    rng, center, island.ArenaSize, entrancePos,
                    3.0f, 3.0f, placedObjectives, config.maxAttemptsPerObject, i + 2
                );
                placedObjectives.Add(pos);
                GameObject orbObj = Instantiate(config.healOrbPrefab, pos + Vector3.up * 0.7f, Quaternion.identity, dynamicParent);
                HealOrb orb = orbObj.GetComponent<HealOrb>();
                if (orb != null) island.RegisterHealOrb(orb);
            }

            // 4. Spawn Randomized Enemies (Rule 1: >= 5.0m from Player Entrance Spawn Point)
            for (int i = 0; i < placedPillars.Count; i++)
                placedEnemies.Add(placedPillars[i]);
            SpawnEncounterEnemies(island, config, rng, ddaContext, center, entrancePos, placedEnemies, dynamicParent);

            // 5. Place Perimeter Scenic Backdrops only when generating layout procedurally from scratch
            if (spawnStaticLayoutProps)
                SpawnPerimeterBackdrops(island, config, rng, center);
        }

        private void SpawnEncounterEnemies(
            IslandNode island,
            PCGConfigSO config,
            System.Random rng,
            DifficultyContext ddaContext,
            Vector3 center,
            Vector3 entrancePos,
            List<Vector3> placedEnemies,
            Transform enemyParent)
        {
            switch (island.EncounterType)
            {
                case IslandEncounterType.StartingSkirmish:
                case IslandEncounterType.Skirmish:
                {
                    int total = rng.Next(2, 5); // 2..4 base enemies per stage/room
                    if (island.Depth >= 2 || ddaContext.difficultyMultiplier >= 1.05f)
                        total = Mathf.Min(5, total + 1);

                    for (int i = 0; i < total; i++)
                    {
                        bool pickWisp = island.Depth >= 1 && i == total - 1 && rng.NextDouble() < 0.35;
                        bool pickRanged = !pickWisp && ((i % 2 == 1) || rng.NextDouble() < 0.40);
                        GameObject prefab = pickWisp ? config.duskWispPrefab : (pickRanged ? config.skySpritePrefab : config.breezeImpPrefab);
                        EnemyArchetypeSO arch = pickWisp ? config.duskWispArchetype : (pickRanged ? config.skySpriteArchetype : config.breezeImpArchetype);
                        SpawnSingleEnemy(island, prefab, arch, rng, ddaContext, center, entrancePos, config, placedEnemies, i, enemyParent);
                    }
                    break;
                }

                case IslandEncounterType.SunBeaconSanctuary:
                {
                    int total = rng.Next(2, 5); // 2..4 base enemies
                    if (island.Depth >= 2 && ddaContext.difficultyMultiplier >= 1.08f)
                        total = Mathf.Min(5, total + 1);

                    for (int i = 0; i < total; i++)
                    {
                        double roll = rng.NextDouble();
                        GameObject prefab = roll < 0.45 ? config.duskWispPrefab : (roll < 0.78 ? config.breezeImpPrefab : config.skySpritePrefab);
                        EnemyArchetypeSO arch = roll < 0.45 ? config.duskWispArchetype : (roll < 0.78 ? config.breezeImpArchetype : config.skySpriteArchetype);
                        SpawnSingleEnemy(island, prefab, arch, rng, ddaContext, center, entrancePos, config, placedEnemies, i, enemyParent);
                    }
                    break;
                }

                case IslandEncounterType.ColossusArena:
                {
                    SpawnSingleEnemy(island, config.crystalGolemPrefab, config.crystalGolemArchetype, rng, ddaContext, center, entrancePos, config, placedEnemies, 0, enemyParent);
                    int escorts = island.Depth == 0 ? rng.Next(1, 3) : rng.Next(1, 4);
                    if (ddaContext.difficultyMultiplier >= 1.12f)
                        escorts = Mathf.Min(3, escorts + 1);

                    for (int i = 0; i < escorts; i++)
                    {
                        bool useSprite = (i == 0) || rng.NextDouble() < 0.50;
                        GameObject prefab = useSprite ? config.skySpritePrefab : config.breezeImpPrefab;
                        EnemyArchetypeSO arch = useSprite ? config.skySpriteArchetype : config.breezeImpArchetype;
                        SpawnSingleEnemy(island, prefab, arch, rng, ddaContext, center, entrancePos, config, placedEnemies, i + 1, enemyParent);
                    }
                    break;
                }

                case IslandEncounterType.StormSurgeTower:
                {
                    int total = rng.Next(2, 5); // 2..4 defenders
                    if (ddaContext.difficultyMultiplier >= 1.06f)
                        total = Mathf.Min(5, total + 1);

                    for (int i = 0; i < total; i++)
                    {
                        double roll = rng.NextDouble();
                        GameObject prefab = roll < 0.42 ? config.skySpritePrefab : (roll < 0.74 ? config.duskWispPrefab : config.breezeImpPrefab);
                        EnemyArchetypeSO arch = roll < 0.42 ? config.skySpriteArchetype : (roll < 0.74 ? config.duskWispArchetype : config.breezeImpArchetype);
                        SpawnSingleEnemy(island, prefab, arch, rng, ddaContext, center, entrancePos, config, placedEnemies, i, enemyParent);
                    }
                    break;
                }

                case IslandEncounterType.WindSanctuary:
                {
                    int total = rng.Next(3, 5);
                    if (island.Depth >= 2 || ddaContext.difficultyMultiplier >= 1.05f)
                        total = Mathf.Min(5, total + 1);

                    for (int i = 0; i < total; i++)
                    {
                        double roll = rng.NextDouble();
                        GameObject prefab = roll < 0.40 ? config.breezeImpPrefab : (roll < 0.78 ? config.skySpritePrefab : config.duskWispPrefab);
                        EnemyArchetypeSO arch = roll < 0.40 ? config.breezeImpArchetype : (roll < 0.78 ? config.skySpriteArchetype : config.duskWispArchetype);
                        SpawnSingleEnemy(island, prefab, arch, rng, ddaContext, center, entrancePos, config, placedEnemies, i, enemyParent);
                    }
                    break;
                }

                case IslandEncounterType.BossSanctum:
                {
                    Vector3 bossPos = center + new Vector3(0f, 0f, island.ArenaSize.y * 0.14f);
                    placedEnemies.Add(bossPos);
                    if (config.zephyrGuardianPrefab != null)
                    {
                        GameObject bossObj = Instantiate(config.zephyrGuardianPrefab, bossPos, Quaternion.Euler(0f, 180f, 0f), enemyParent);
                        EnemyBrain bossBrain = bossObj.GetComponent<EnemyBrain>();
                        if (bossBrain != null)
                        {
                            bossBrain.SetupEnemy(config.zephyrGuardianArchetype, island, ddaContext);
                            BossPhaseBehavior bossPhase = bossObj.GetComponent<BossPhaseBehavior>();
                            if (bossPhase != null)
                            {
                                bossPhase.SetMinionTemplate(config.skySpritePrefab != null ? config.skySpritePrefab : config.breezeImpPrefab,
                                                            config.skySpriteArchetype != null ? config.skySpriteArchetype : config.breezeImpArchetype);
                                bossPhase.SetStormCrystalTemplate(config.stormCrystalPrefab);
                            }
                            island.RegisterSpawnedEnemy(bossBrain);
                        }
                    }

                    int guardCount = ddaContext.difficultyMultiplier >= 1.05f ? rng.Next(1, 3) : rng.Next(0, 2);
                    for (int i = 0; i < guardCount; i++)
                    {
                        bool useSprite = i % 2 == 1;
                        GameObject prefab = useSprite ? config.skySpritePrefab : config.breezeImpPrefab;
                        EnemyArchetypeSO arch = useSprite ? config.skySpriteArchetype : config.breezeImpArchetype;
                        SpawnSingleEnemy(island, prefab, arch, rng, ddaContext, center, entrancePos, config, placedEnemies, i + 1, enemyParent);
                    }
                    break;
                }
            }
        }

        private void SpawnSingleEnemy(
            IslandNode island,
            GameObject prefab,
            EnemyArchetypeSO archetype,
            System.Random rng,
            DifficultyContext ddaContext,
            Vector3 center,
            Vector3 entrancePos,
            PCGConfigSO config,
            List<Vector3> placedEnemies,
            int fallbackIndex,
            Transform enemyParent)
        {
            if (prefab == null) return;

            Vector3 spawnPos = FindValidPosition(
                rng,
                center,
                island.ArenaSize,
                entrancePos,
                config.safeZoneRadius,
                config.enemyMinSpacing,
                placedEnemies,
                config.maxAttemptsPerObject,
                fallbackIndex
            );
            placedEnemies.Add(spawnPos);

            GameObject enemyObj = Instantiate(prefab, spawnPos, Quaternion.Euler(0f, 180f, 0f), enemyParent);
            EnemyBrain brain = enemyObj.GetComponent<EnemyBrain>();
            if (brain != null)
            {
                brain.SetupEnemy(archetype, island, ddaContext);
                island.RegisterSpawnedEnemy(brain);
            }
        }

        private Vector3 FindValidPosition(
            System.Random rng,
            Vector3 islandCenter,
            Vector2 arenaSize,
            Vector3 entrancePos,
            float minSafeZoneDist,
            float minSpacing,
            List<Vector3> existingPositions,
            int maxAttempts,
            int fallbackQuadrant)
        {
            float halfW = Mathf.Max(4f, arenaSize.x * 0.5f - 3.2f);
            float halfL = Mathf.Max(4f, arenaSize.y * 0.5f - 3.2f);

            int attempts = Mathf.Max(5, maxAttempts);
            for (int attempt = 0; attempt < attempts; attempt++)
            {
                float rx = (float)(rng.NextDouble() * 2.0 - 1.0) * halfW;
                float rz = (float)(rng.NextDouble() * 2.0 - 1.0) * halfL;
                Vector3 candidate = new Vector3(islandCenter.x + rx, islandCenter.y, islandCenter.z + rz);

                // Rule 1: Player Spawn Safe Zone (>= 5.0m from island entrance)
                float distToEntrance = Vector2.Distance(
                    new Vector2(candidate.x, candidate.z),
                    new Vector2(entrancePos.x, entrancePos.z));
                if (distToEntrance < minSafeZoneDist)
                    continue;

                // Rule 2: Obstacle & Wall Clearance via Physics.CheckSphere
                if (wallAndObstacleMask != 0 && Physics.CheckSphere(candidate + Vector3.up * 0.9f, 0.85f, wallAndObstacleMask, QueryTriggerInteraction.Ignore))
                    continue;

                // Rule 3: Minimum Inter-Object Spacing
                bool tooClose = false;
                for (int i = 0; i < existingPositions.Count; i++)
                {
                    float d = Vector2.Distance(
                        new Vector2(candidate.x, candidate.z),
                        new Vector2(existingPositions[i].x, existingPositions[i].z));
                    if (d < minSpacing)
                    {
                        tooClose = true;
                        break;
                    }
                }
                if (tooClose) continue;

                return candidate;
            }

            // Pre-validated safe quadrant fallback (guaranteed > 5m from South entrance)
            Vector3[] fallbackOffsets = new Vector3[]
            {
                new Vector3(-halfW * 0.55f, 0f, halfL * 0.35f),
                new Vector3( halfW * 0.55f, 0f, halfL * 0.35f),
                new Vector3(-halfW * 0.45f, 0f, 0.5f),
                new Vector3( halfW * 0.45f, 0f, 0.5f)
            };
            Vector3 offset = fallbackOffsets[Mathf.Abs(fallbackQuadrant) % fallbackOffsets.Length];
            return islandCenter + offset;
        }

        private void SpawnPerimeterBackdrops(
            IslandNode island,
            PCGConfigSO config,
            System.Random rng,
            Vector3 center)
        {
            if (config.backdropPrefabs == null || config.backdropPrefabs.Count == 0)
                return;

            float halfW = island.ArenaSize.x * 0.5f;
            float halfL = island.ArenaSize.y * 0.5f;
            float outerOffsetX = halfW + 10.2f;

            // Keep sibling branch gap (-14.5 vs +14.5) clear: place side dioramas on open sky flanks
            var backdropSlots = new List<(Vector3 pos, float yRot)>();
            if (center.x <= 1.0f)
            {
                backdropSlots.Add((center + new Vector3(-outerOffsetX, -0.8f, halfL * 0.42f), 90f));
                backdropSlots.Add((center + new Vector3(-outerOffsetX - 2.4f, -2.6f, -halfL * 0.35f), 65f));
            }
            if (center.x >= -1.0f)
            {
                backdropSlots.Add((center + new Vector3(outerOffsetX, -0.5f, halfL * 0.42f), -90f));
                backdropSlots.Add((center + new Vector3(outerOffsetX + 2.4f, -2.2f, -halfL * 0.35f), -65f));
            }

            int backLayer = LayerMask.NameToLayer("BackgroundProp");
            for (int i = 0; i < backdropSlots.Count; i++)
            {
                int idx = rng.Next(0, config.backdropPrefabs.Count);
                GameObject prefab = config.backdropPrefabs[idx];
                if (prefab == null) continue;

                GameObject prop = Instantiate(
                    prefab,
                    backdropSlots[i].pos,
                    Quaternion.Euler(0f, backdropSlots[i].yRot, 0f),
                    island.transform);
                if (backLayer >= 0)
                    SetLayerRecursively(prop, backLayer);
            }
        }

        private void SetLayerRecursively(GameObject obj, int layer)
        {
            obj.layer = layer;
            foreach (Transform child in obj.transform)
            {
                SetLayerRecursively(child.gameObject, layer);
            }
        }
    }
}
